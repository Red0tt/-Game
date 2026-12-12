using System.Collections.Generic;
using UnityEngine;

// Unit 02 only: finite-volume 2D fluid. Absence of this component selects legacy rules.
public sealed class PrototypeWaterLevel : MonoBehaviour
{
    internal bool fluidOnly;
    public BoxCollider gate;
    public Renderer gateVisual;
    public Vector2 switchPosition = new Vector2(5,3);
    public Vector2Int returnShore = new Vector2Int(7,6);
    [Min(.02f)] public float flowInterval=.06f;
    public bool SwitchOpen { get; private set; }
    public sealed class State
    {
        public bool Open;
        public float Clock;
        public Unit02WaterSimulation.State Fluid;
        public int[] SourceIndices;
    }
    private Unit02WaterSimulation simulation;
    private PrototypePlayer player;
    private PrototypeFanhua[] flowers;
    private readonly List<PrototypeFallingBlock> sources=new List<PrototypeFallingBlock>();
    private readonly List<Rect> pools=new List<Rect>();
    private GameObject waterView;
    private Mesh waterMesh;
    private Unit02FireTile[] sceneFire;
    private Material waterMaterial,markerMaterial,previewMaterial;
    private readonly List<LineRenderer> sourcePreviews=new List<LineRenderer>();
    private GameObject marker;
    private readonly List<GameObject> stoneViews=new List<GameObject>();
    private readonly List<GameObject> stoneProjections=new List<GameObject>();
    private Transform stonePhysicsRoot;
    private Material stoneMaterial;
    internal bool StoneCrushedPlayer { get; private set; }

    internal bool IsStoneProjection(Collider2D shape) =>
        shape != null && stoneProjections.Contains(shape.gameObject);
    private bool platformMode;
    private float clock, hintUntil;
    private string message;
    private Font hintFont;
    private GUIStyle hintStyle;
    public Unit02WaterSimulation Simulation => simulation;

    private void Start()
    {
        // Learning rooms use one green exit; hide the legacy sandbox return marker.
        if(fluidOnly || GetComponent<LearningFiveNavigation>()!=null || GetComponent<FanhuaTeachingRegion>()!=null)return;
        marker=new GameObject("Unit02 · safe return shore"); marker.transform.SetParent(transform.parent,false);
        markerMaterial=new Material(Shader.Find("Standard")); markerMaterial.color=new Color(.15f,.75f,.5f);
        var center=new Vector3(returnShore.x,.025f,returnShore.y+.5f);
        Mark(center+new Vector3(-.43f,0,0),new Vector3(.06f,.025f,1.86f));
        Mark(center+new Vector3(.43f,0,0),new Vector3(.06f,.025f,1.86f));
        Mark(center+new Vector3(0,0,-.9f),new Vector3(.86f,.025f,.06f));
        Mark(center+new Vector3(0,0,.9f),new Vector3(.86f,.025f,.06f));
    }
    private void Mark(Vector3 position,Vector3 scale)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name="Return shore border";
        obj.transform.SetParent(marker.transform,false); obj.transform.position=position; obj.transform.localScale=scale;
        obj.GetComponent<Collider>().enabled=false; Destroy(obj.GetComponent<Collider>());
        obj.GetComponent<Renderer>().sharedMaterial=markerMaterial;
    }
    internal void Initialize(Transform physicsRoot)
    {
        stonePhysicsRoot=physicsRoot;
        player=GetComponent<PrototypePlayer>();
        sceneFire=FindObjectsOfType<Unit02FireTile>();
        foreach(var fire in sceneFire) fire.CreateProjection(physicsRoot);
    }
    internal bool CanEditFlower(int index)
    {
        return true; // Frozen water does not lock the remaining paper structure.
    }
    public State Capture()
    {
        var current = CurrentSources(flowers);
        return new State { Open=SwitchOpen, Clock=clock, Fluid=simulation?.Capture(),
            SourceIndices=sources.ConvertAll(source=>current.IndexOf(source)).ToArray() };
    }
    public void Restore(State saved)
    {
        SwitchOpen=saved!=null && saved.Open; clock=saved?.Clock??0;
        if(saved?.Fluid==null) simulation=null;
        else
        {
            simulation=new Unit02WaterSimulation(player.WaterGrid,saved.Fluid.Anchors);
            simulation.Restore(saved.Fluid);
        }
        sources.Clear();
        if(simulation!=null)
        {
            var current=CurrentSources(flowers);
            if(saved.SourceIndices==null) sources.AddRange(current);
            else foreach(int index in saved.SourceIndices) sources.Add(current[index]);
        }
        ApplyGate();
        if(sceneFire!=null) foreach(var fire in sceneFire) fire.SetCooling(simulation!=null ? simulation.FireProgress(fire.Cell) : 0);
        RenderStones();
        UpdatePools();RenderPools();
        foreach(var preview in sourcePreviews) preview.gameObject.SetActive(false);
    }
    private List<PrototypeFallingBlock> CurrentSources(PrototypeFanhua[] activeFlowers)
    {
        var current=new List<PrototypeFallingBlock>();
        foreach(var block in player.WaterSceneBlocks)
            if(!block.StartsGray)current.Add(block);
        if(activeFlowers!=null)
            foreach(var flower in activeFlowers)current.AddRange(flower.BlueBlocks);
        return current;
    }

    private void Bind(PrototypeFanhua[] activeFlowers)
    {
        flowers=activeFlowers;
        var current=CurrentSources(activeFlowers);
        var anchors=current.ConvertAll(source=>Vector2Int.RoundToInt(source.CurrentState.Position)).ToArray();
        if(simulation==null)simulation=new Unit02WaterSimulation(player.WaterGrid,anchors,true);
        else simulation.UpdateSources(anchors,current.ConvertAll(source=>sources.IndexOf(source)).ToArray());
        sources.Clear();
        sources.AddRange(current);
        var links=new List<Vector2Int>();
        foreach(var flower in flowers)foreach(var pair in flower.BlueLinks)links.Add(new Vector2Int(sources.IndexOf(pair.Key),sources.IndexOf(pair.Value)));
        simulation.SetCohesiveLinks(links);
        for(int i=0;i<sources.Count;i++)
        {
            var source=sources[i];source.EnterableBlue=true;
            simulation.MoveSource(i,anchors[i]);
            if(simulation.Remaining(i)<.00001f) source.Discard();
            else if(!source.CurrentState.Lost) { source.SetWater(true); source.StopPhysics(); }
        }
    }
    internal void SynchronizePaper(PrototypeFanhua[] activeFlowers)
    {
        if(simulation==null)return;
        flowers=activeFlowers;
        var current=CurrentSources(activeFlowers);
        current.RemoveAll(source=>!sources.Contains(source));
        var anchors=current.ConvertAll(source=>Vector2Int.RoundToInt(source.CurrentState.Position)).ToArray();
        simulation.UpdateSources(anchors,current.ConvertAll(source=>sources.IndexOf(source)).ToArray());
        sources.Clear();
        sources.AddRange(current);
        for(int i=0;i<sources.Count;i++)simulation.MoveSource(i,anchors[i]);
        RebuildTerrain();
        // Terrain displacement may move an unbonded whole blue cell. Publish
        // the same position to its world object before the next Bind can move it back.
        if(simulation.CohesiveBlue)
        {
            var attached=new HashSet<PrototypeFallingBlock>();
            foreach(var flower in flowers)attached.UnionWith(flower.BondedBlue);
            for(int i=0;i<sources.Count;i++)
            {
                var source=sources[i];
                if(attached.Contains(source)||source.CurrentState.Lost)continue;
                foreach(var cell in simulation.Cells)
                    if(simulation.AmountFrom(cell,i)>.999f)
                    {
                        var state=source.CurrentState;state.Position=cell;state.Velocity=Vector2.zero;
                        source.RestoreWorldPosition(state);break;
                    }
                source.SetWaterView(platformMode);
            }
        }
        UpdatePools();RenderPools();
    }
    private void RebuildTerrain()
    {
        var bonds=new List<int>();foreach(var flower in flowers)foreach(var block in flower.BondedBlue)bonds.Add(sources.IndexOf(block));
        simulation.SetBondedSources(bonds);
        var solid=new HashSet<Vector2Int>();
        foreach(var shape in player.WaterStaticSolids)
        {
            if(shape==null || !shape.enabled) continue;
            Bounds b=shape.bounds;
            for(int x=Mathf.CeilToInt(b.min.x+.01f);x<=Mathf.FloorToInt(b.max.x-.01f);x++)
            for(int z=Mathf.CeilToInt(b.min.z+.01f);z<=Mathf.FloorToInt(b.max.z-.01f);z++) solid.Add(new Vector2Int(x,z));
        }
        // Standalone yellow blocks support the same blue/gray materials as yellow paper.
        foreach(var block in player.WaterYellowBlocks)
        {
            if(block==null)continue;var shape=block.GetComponent<BoxCollider>();if(!shape.enabled)continue;
            var b=shape.bounds;
            for(int x=Mathf.CeilToInt(b.min.x+.01f);x<=Mathf.FloorToInt(b.max.x-.01f);x++)
            for(int z=Mathf.CeilToInt(b.min.z+.01f);z<=Mathf.FloorToInt(b.max.z-.01f);z++)solid.Add(new Vector2Int(x,z));
        }
        var currentFire=new HashSet<Vector2Int>();
        foreach(var flower in flowers)
        {
            foreach(var cell in flower.FoldedCells) solid.Add(cell);
            foreach(var cell in flower.YellowCells) solid.Add(cell);
            foreach(var cell in flower.FireCells) {simulation.AddFire(cell);currentFire.Add(cell);}
        }
        simulation.SetFlowerFireCells(currentFire);
        foreach(var fire in sceneFire) {simulation.AddFire(fire.Cell);currentFire.Add(fire.Cell);}
        foreach(var old in new List<Vector2Int>(simulation.FireCells))if(!currentFire.Contains(old))simulation.RemoveFire(old);
        simulation.SetSolids(solid);
    }
    internal void Advance(float seconds,PrototypeFanhua[] activeFlowers)
    {
        Bind(activeFlowers); RebuildTerrain(); clock+=seconds;
        StoneCrushedPlayer = false;
        while (clock >= flowInterval)
        {
            simulation.Step();
            if (platformMode)
            {
                var body = player.PlatformBounds;
                foreach (var cell in simulation.FallenStoneCells)
                {
                    var swept = new Bounds(new Vector3(cell.x, cell.y + .25f, 0f),
                        new Vector3(.98f, 1.5f, 1f));
                    if (body.center.y <= cell.y && swept.Intersects(body))
                        StoneCrushedPlayer = true;
                }
            }
            clock -= flowInterval;
        }
        if(simulation.CohesiveBlue)
        {
            var attached = new HashSet<PrototypeFallingBlock>();
            foreach (var flower in activeFlowers) attached.UnionWith(flower.BondedBlue);
            for(int i=0;i<sources.Count;i++)
            {
                if (attached.Contains(sources[i])) continue;
                foreach(var cell in simulation.Cells)
                    if(simulation.AmountFrom(cell,i)>.00001f)
                    {var state=sources[i].CurrentState;state.Position=cell;state.Velocity=Vector2.zero;sources[i].RestoreWorldPosition(state);break;}
                sources[i].SetWaterView(platformMode);
            }
        }
        ApplyCooling();
        foreach(var flower in flowers){flower.ResolveUnsupportedRed(simulation);foreach(var cell in flower.BrokenFireCells)simulation.RemoveFire(cell);}
        for(int i=0;i<sources.Count;i++) if(simulation.Remaining(i)<.00001f) sources[i].Discard();
    }
    internal bool ContainsStone(Vector2Int cell)
    {
        if(simulation!=null) foreach(var at in simulation.StoneCells) if(at==cell) return true;
        return false;
    }
    internal bool TryPushStone(Vector2Int from,Vector2Int step,LayerMask layers,bool apply)
    {
        if(platformMode || simulation==null)return false;
        foreach(var view in stoneViews)
        {
            if(!view.activeSelf || Vector2Int.RoundToInt(new Vector2(view.transform.position.x,view.transform.position.z))!=from)continue;
            if(!PrototypePushBox.TryGetPushDestination(view.GetComponent<BoxCollider>(),new Vector3(step.x,0,step.y),layers,out bool supported)||!supported)return false;
            if(!apply)return true;
            if(!simulation.TryMoveStone(from,from+step))return false;
            RenderStones();return true;
        }
        return false;
    }
    private void RenderStones()
    {
        var cells=simulation==null ? new List<Vector2Int>() : new List<Vector2Int>(simulation.StoneCells);
        if (stoneMaterial == null) stoneMaterial = Resources.Load<Material>("PaperStone");
        while(stoneViews.Count<cells.Count)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name="Cooled red · falling gray solid";
            obj.transform.SetParent(transform.parent,false); obj.GetComponent<Renderer>().sharedMaterial=stoneMaterial;
            var proxy=new GameObject("Gray solid footprint"); proxy.transform.SetParent(stonePhysicsRoot,false);
            proxy.AddComponent<BoxCollider2D>().size=Vector2.one;
            stoneProjections.Add(proxy);
            stoneViews.Add(obj);
        }
        for(int i=0;i<stoneViews.Count;i++)
        {
            var obj=stoneViews[i]; var proxy=stoneProjections[i];
            bool active=i<cells.Count; obj.SetActive(active); proxy.SetActive(active && platformMode);
            if(!active) continue;
            obj.transform.position=new Vector3(cells[i].x,.5f,cells[i].y);
            obj.GetComponent<BoxCollider>().enabled=!platformMode;
            proxy.transform.position=(Vector2)cells[i];
        }
        Physics2D.SyncTransforms(); Physics.SyncTransforms();
    }
    private void ApplyCooling()
    {
        RenderStones();
        foreach(var fire in sceneFire) fire.SetCooling(simulation.FireProgress(fire.Cell));
        foreach(var flower in flowers)
            foreach(var cell in flower.FireCells) if(simulation.Cooled(cell)) flower.CoolCell(cell);
    }
    internal void Step(Rigidbody2D body,PrototypeFanhua[] activeFlowers)
    {
        if(player==null) return;
        Bind(activeFlowers); RebuildTerrain(); ApplyCooling();
        foreach(var source in sources)
            Physics2D.IgnoreCollision(body.GetComponent<Collider2D>(),source.WaterShape,true);
        pools.Clear();
        foreach(var cell in simulation.Cells)
        {
            float depth=simulation.Depth(cell);
            if(depth>.0001f) pools.Add(new Rect(cell.x-.5f,cell.y-.5f,1,Mathf.Min(1,depth)));
        }
        RenderPools();
        RenderSources();
        if(!fluidOnly && !SwitchOpen && Wet(body.position) && Vector2.Distance(body.position,switchPosition)<.45f)
        { SwitchOpen=true; ApplyGate(); }
    }
    private void ApplyGate()
    {
        if(gate!=null) gate.enabled=!SwitchOpen;
        if(gateVisual!=null) gateVisual.enabled=!SwitchOpen;
        if(player!=null) player.RefreshWaterProjections();
    }
    private void UpdatePools()
    {
        pools.Clear();if(simulation==null)return;
        foreach(var cell in simulation.Cells)
        {float depth=simulation.Depth(cell);if(depth>.0001f)pools.Add(new Rect(cell.x-.5f,cell.y-.5f,1,Mathf.Min(1,depth)));}
    }

    private void RenderPools()
    {
        if(waterMaterial==null)
        {
            waterMaterial=new Material(Shader.Find("Standard"));waterMaterial.color=new Color(.24f,.49f,.81f);

        }
        if(waterView==null)
        {
            waterView=new GameObject("Enterable falling blue paper",typeof(MeshFilter),typeof(MeshRenderer));waterView.transform.SetParent(transform.parent,false);
            waterMesh=new Mesh{name="Cohesive blue pleats"};waterView.GetComponent<MeshFilter>().sharedMesh=waterMesh;waterView.GetComponent<Renderer>().sharedMaterial=waterMaterial;
        }
        var vertices=new List<Vector3>();var triangles=new List<int>();
        if(flowers!=null)foreach(var flower in flowers)flower.AppendBluePipe(vertices,triangles);
        foreach(var pool in pools)
        {
            bool owned=false;var cell=Vector2Int.RoundToInt(pool.center);
            if(simulation!=null)for(int i=0;i<Mathf.Min(sources.Count, simulation.SourceCount);i++)if(sources[i].BelongsToFlower&&simulation.AmountFrom(cell,i)>.00001f){owned=true;break;}
            if(owned)continue;
            int n=vertices.Count;
            var piece=FanhuaPaperMesh.Ribbon(new List<Vector3>{new Vector3(pool.xMin,.5f,pool.yMin),new Vector3(pool.xMax,.5f,pool.yMin)},true);
            vertices.AddRange(piece.vertices);foreach(int index in piece.triangles)triangles.Add(n+index);Destroy(piece);

        }
        waterMesh.Clear();waterMesh.SetVertices(vertices);waterMesh.SetTriangles(triangles,0);waterMesh.RecalculateNormals();waterMesh.RecalculateBounds();
        waterView.SetActive(vertices.Count>0);
    }

    private void RenderSources()
    {
        if(previewMaterial==null) previewMaterial=new Material(Shader.Find("Sprites/Default"));
        while(sourcePreviews.Count<sources.Count)
        {
            var obj=new GameObject("Unit02 · source return preview");obj.transform.SetParent(transform.parent,false);
            var line=obj.AddComponent<LineRenderer>();line.useWorldSpace=true;line.loop=true;line.positionCount=4;
            line.startWidth=.035f;line.endWidth=.035f;line.sharedMaterial=previewMaterial;
            line.startColor=line.endColor=new Color(.15f,.4f,.9f,.85f);sourcePreviews.Add(line);
        }
        for(int i=0;i<sourcePreviews.Count;i++)
        {
            bool show=platformMode && i<sources.Count && !sources[i].CurrentState.Water && simulation.Remaining(i)>.00001f;
            sourcePreviews[i].gameObject.SetActive(show);if(!show)continue;
            var cell=simulation.Anchor(i);
            sourcePreviews[i].SetPositions(new[]{new Vector3(cell.x-.43f,.85f,cell.y-.43f),new Vector3(cell.x+.43f,.85f,cell.y-.43f),
                new Vector3(cell.x+.43f,.85f,cell.y+.43f),new Vector3(cell.x-.43f,.85f,cell.y+.43f)});
        }
    }
    internal void SetMode(bool platform)
    {
        platformMode=platform;
        if(simulation!=null && flowers!=null){RebuildTerrain();UpdatePools();}
        RenderStones();
        RenderPools();
        // RenderPools owns visibility: bonded ribbons may have mesh geometry even
        // when the pool list is empty.
        foreach(var preview in sourcePreviews) preview.gameObject.SetActive(false);
    }
    internal void SupportFloatingBox(BoxCollider2D shape, float lastCenterY, float fallGravity = 1f)
    {
        var box = shape.attachedRigidbody;
        Vector2 center = box.position;
        float halfHeight = shape.size.y * .5f;
        float bottom = center.y - halfHeight;
        float previousBottom = lastCenterY - halfHeight;
        float surface = float.NegativeInfinity;
        foreach (var pool in pools)
        {
            if (center.x < pool.xMin || center.x >= pool.xMax) continue;
            if (previousBottom >= pool.yMax - .025f && bottom <= pool.yMax + .01f)
                surface = Mathf.Max(surface, pool.yMax);
        }
        bool floating = !float.IsNegativeInfinity(surface) && box.velocity.y <= 0f;
        box.gravityScale = floating ? 0f : fallGravity;
        if (!floating) return;
        box.position = new Vector2(center.x, surface + halfHeight);
        box.velocity = Vector2.zero;
    }

    internal bool HasBlueGridCell(Vector2Int cell) => simulation != null && simulation.Depth(cell) > .0001f;

    internal bool Wet(Vector2 point)
    {
        foreach(var pool in pools)if(pool.Contains(point))return true;
        if(flowers!=null)foreach(var flower in flowers)if(flower.ContainsBondedBluePoint(point))return true;
        return false;
    }
    internal bool Swim(Rigidbody2D body,Vector2 input,bool jump)
    {
        // Catch downward motion at the upper surface before the character centre
        // reaches water. Side entry and movement already inside water stay free.
        if (!Wet(body.position) && body.velocity.y <= 0f)
        {
            var shape = body.GetComponent<Collider2D>();
            if (shape != null)
            {
                // Support the player with the lower part of the capsule submerged.
                float immersion = shape.bounds.extents.y * .45f;
                float bottom = shape.bounds.min.y + immersion;
                float nextBottom = bottom + body.velocity.y * Time.fixedDeltaTime
                    + Physics2D.gravity.y * Time.fixedDeltaTime * Time.fixedDeltaTime;
                float surface = float.NegativeInfinity;
                // Sweep in small steps so fast falls cannot tunnel through thin ribbons.
                int steps = Mathf.Max(1, Mathf.CeilToInt((bottom - nextBottom) / .01f));
                for (int i = 0; i <= steps; i++)
                {
                    float y = Mathf.Lerp(bottom, nextBottom, (float)i / steps);
                    if (!Wet(new Vector2(body.position.x, y))) continue;
                    surface = y;
                    break;
                }
                if (!float.IsNegativeInfinity(surface))
                {
                    body.gravityScale = 0f;
                    // A centre above the surface is not yet Wet. Honour deliberate
                    // diving throughout entry instead of snapping the feet back up.
                    if (input.y < -.01f && !jump)
                    {
                        body.velocity = new Vector2(input.x * 3f, input.y * 2.5f);
                        return true;
                    }
                    body.position += Vector2.up * (surface - bottom);
                    body.velocity = new Vector2(input.x * 3f, jump ? 4f : 0f);
                    return true;
                }
            }
        }
        if(!Wet(body.position)) return false;
        // The character can crawl through the blue paper, without buoyancy or automatic ascent.
        body.gravityScale=0;
        body.velocity=new Vector2(input.x*3f,input.y*2.5f);
        if(jump)body.velocity=new Vector2(input.x*3f,4f);

        return true;
    }
    internal bool IsDangerous(Bounds body)
    {
        foreach(var fire in sceneFire)
            if(!fire.Cooled && body.Intersects(new Bounds(new Vector3(fire.Cell.x,fire.Cell.y,0),new Vector3(.98f,.98f,1)))) return true;
        return false;
    }
    internal void RejectReturn(bool occupied) => Notify(occupied?"这里没有可切换的空格，请离开蓝块或墙面再试":"这里没有地板，请先回到有地板的岸边");
    internal void ReportPaperEditFailure(string text) => Notify(text);
    private void Notify(string text) { message=text; hintUntil=Time.unscaledTime+3; }
    internal bool TryMapBlocksToGrid(PrototypeFallingBlock[] sceneBlocks,PrototypeFanhua[] activeFlowers,
        LayerMask solids,RectInt grid,Vector2Int playerCell)
    {
        foreach(var flower in activeFlowers)if(flower.HasBlueCell(playerCell))return false;
        // Blue paper freezes at its current shape and position.
        var blocks=new List<PrototypeFallingBlock>(sceneBlocks);
        var attached = new HashSet<PrototypeFallingBlock>();
        foreach(var flower in activeFlowers)
        {
            blocks.AddRange(flower.BlueBlocks);
            attached.UnionWith(flower.BondedBlue);
        }
        foreach(var block in blocks) block.GetComponent<BoxCollider>().enabled=false;
        Physics.SyncTransforms(); var occupied=new HashSet<Vector2Int>();
        foreach(var block in blocks)
        {
            if (attached.Contains(block)) continue;
            var state=block.CurrentState; if(state.Lost || (state.Water&&!block.EnterableBlue)) continue;
            var cell=Vector2Int.RoundToInt(state.Position); var shape=block.GetComponent<BoxCollider>();
            var center=new Vector3(cell.x,block.transform.position.y,cell.y)+block.transform.TransformVector(shape.center);
            var half=Vector3.Scale(shape.size,block.transform.lossyScale)*.5f-Vector3.one*.01f;
            if(!grid.Contains(cell) || cell==playerCell || !occupied.Add(cell) ||
                Physics.CheckBox(center,half,Quaternion.identity,solids,QueryTriggerInteraction.Ignore)) return false;
            if (state.Gray)
            {
                state.Position = cell;
                block.RestoreWorldPosition(state);
            }
            block.SetWaterView(false);
            Physics.SyncTransforms();
        }
        return true;
    }
    private void OnGUI()
    {
        if(hintStyle==null)
        {
            hintFont=PrototypePlayer.CreateChineseHudFont(16);
            hintStyle=new GUIStyle(GUI.skin.label){font=hintFont,fontSize=16,alignment=TextAnchor.MiddleCenter};
            hintStyle.normal.textColor=PrototypePlayer.HudInk;
        }
        if(GetComponent<FanhuaTeachingRegion>()!=null)
        {
            if(Time.unscaledTime<hintUntil)GUI.Label(new Rect(0,108,Screen.width,26),message,hintStyle);
            return;
        }
        if(fluidOnly || GetComponent<LearningFiveNavigation>()!=null)
        {
            if(Time.unscaledTime<hintUntil)GUI.Label(new Rect(0,100,Screen.width,26),message,hintStyle);
            return;
        }
        string hint=gameObject.scene.name=="GrayFallPlaytest" ? "灰块实验 · 右Shift放水/暂停 · WASD移动 · Space跳跃 · Z撤回 · R重置" : platformMode?"第二单元 · W/S在蓝色翻花内钻行 · Space跃出 · 跳出蓝色翻花后可切回2.5D":"第二单元 · 先背身拉翻花 / Q换色，再切入2D放水 · 蓝格整格下落、不流动";
        if(gameObject.scene.name=="FanhuaMechanismLab")hint="专项测试：先在3D造形，再切2D测试钻入蓝色纸体；底部按钮切换组合";
        if(gameObject.scene.name.StartsWith("Connected"))hint="纸花庭院 · 展开前Q换色 · E+方向推拉截面 · 右Shift切换 · Esc返回庭院";
        GUI.Label(new Rect(0,44,Screen.width,28),hint,hintStyle);
        if(simulation!=null) GUI.Label(new Rect(0,72,Screen.width,26),$"蓝格 {simulation.TotalWater:F0}　合成消耗 {simulation.TotalSpent:F0}　掉出场景 {simulation.TotalLost:F0}",hintStyle);
        if(!platformMode && simulation!=null && Camera.main!=null)
            for(int i=0;i<sources.Count;i++)
            {
                float amount=simulation.Remaining(i);if(amount<=.00001f||amount>=.999f)continue;
                Vector3 screen=Camera.main.WorldToScreenPoint(sources[i].transform.position+Vector3.up*.7f);
                GUI.Label(new Rect(screen.x-35,Screen.height-screen.y-15,70,25),$"{amount:F2}份",hintStyle);
            }
        if(Time.unscaledTime<hintUntil) GUI.Label(new Rect(0,100,Screen.width,26),message,hintStyle);
    }
    private void OnDestroy()
    {
        foreach(var obj in stoneViews)if(obj!=null)Destroy(obj);
        foreach(var obj in stoneProjections)if(obj!=null)Destroy(obj);

        if(marker!=null) Destroy(marker); if(markerMaterial!=null) Destroy(markerMaterial);
        if(waterMaterial!=null) Destroy(waterMaterial); if(previewMaterial!=null) Destroy(previewMaterial);
        foreach(var preview in sourcePreviews) if(preview!=null) Destroy(preview.gameObject);
        if(hintFont!=null) Destroy(hintFont);
        if(waterView!=null)Destroy(waterView);if(waterMesh!=null)Destroy(waterMesh);
    }
}
