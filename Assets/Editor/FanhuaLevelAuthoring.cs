using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FanhuaLevelAuthoring
{
    public const string GeneratedName="Generated level · apply layout to rebuild";
    public static string Validate(FanhuaLevelLayout layout)
    {
        if(layout==null)return "请先选择关卡布局。";
        if(layout.size.x<4||layout.size.y<4)return "地图范围至少为4×4。";
        var cells=layout.cells;
        if(cells.Count(c=>c.kind==FanhuaCellKind.Spawn)!=1)return "需要且只能有一个出生点。";
        if(cells.Count(c=>c.kind==FanhuaCellKind.Exit)!=1)return "需要且只能有一个出口。";
        if(!cells.Any(c=>c.kind==FanhuaCellKind.Flower))return "至少放置一朵翻花；先放的为主翻花。";
        int switches=cells.Count(c=>c.kind==FanhuaCellKind.Switch),doors=cells.Count(c=>c.kind==FanhuaCellKind.Door);
        if(doors>0&&switches==0)return $"网格布局记录了 {doors} 格门、0 格开关。请用「开关」画笔给门组添加至少一个开关。";
        if(switches>0&&doors==0)return $"网格布局记录了 {switches} 格开关、0 格门。请用「门」画笔添加门格。";
        if(cells.Any(c=>!new RectInt(layout.origin,layout.size).Contains(c.position)))return "存在地图范围外的方块，请扩大范围或移除。";
        if(cells.GroupBy(c=>(c.position,c.kind==FanhuaCellKind.Floor)).Any(g=>g.Count()>1))return "同一格的材料层或地板层有重复，请擦除后重画。";
        foreach(var marker in cells.Where(c=>c.kind==FanhuaCellKind.Spawn||c.kind==FanhuaCellKind.Exit))
            if(!cells.Any(c=>c.position==marker.position&&c.kind==FanhuaCellKind.Floor))return "出生点和出口下方需要地板。";
        foreach(var flower in cells.Where(c=>c.kind==FanhuaCellKind.Flower))
            for(int dx=0;dx<=1;dx++)for(int dz=0;dz<=1;dz++)
            {
                var at=flower.position+new Vector2Int(dx,dz);
                if(!new RectInt(layout.origin,layout.size).Contains(at))return "翻花的2×2基部超出了地图范围。";
                if(cells.Any(c=>c.position==at&&c.kind!=FanhuaCellKind.Floor&&!(c.kind==FanhuaCellKind.Flower&&c.position==flower.position)))return "翻花的2×2基部与其他材料或标记重叠，请留空。";
            }
        return null;
    }
    private static readonly string[] CellNames =
    {
        "Floor", "Fixed wall", "Blue", "Red spike", "Red spike", "Red spike", "Red spike",
        "Gray push block", "", "Material switch", "Green door", "Exit", "Player"
    };

    private static string CellName(FanhuaLevelLayout.Cell cell) =>
        cell.kind==FanhuaCellKind.Spawn?"Player":$"{CellNames[(int)cell.kind]} {cell.position.x},{cell.position.y}";

    private static FanhuaLevelLayout.Cell ReadSceneCell(GameObject obj,FanhuaCellKind kind)
    {
        if(kind>=FanhuaCellKind.RedUp&&kind<=FanhuaCellKind.RedRight&&obj.TryGetComponent<Unit02FireTile>(out var fire))
        {
            using(var settings=new SerializedObject(fire))
            {
                var direction=settings.FindProperty("spikeDirection").vector2Value;
                kind=Mathf.Abs(direction.x)>Mathf.Abs(direction.y)
                    ?(direction.x<0?FanhuaCellKind.RedLeft:FanhuaCellKind.RedRight)
                    :(direction.y<0?FanhuaCellKind.RedDown:FanhuaCellKind.RedUp);
            }
        }
        var position=obj.transform.position;
        return new FanhuaLevelLayout.Cell(Vector2Int.RoundToInt(new Vector2(position.x,position.z)),kind);
    }

    private static FanhuaLevelLayout.SceneSettings ReadSettings(Transform root)
    {
        var player=root.GetComponentInChildren<PrototypePlayer>(true);
        if(player==null)return null;
        using(var settings=new SerializedObject(player))
        {
            var extra=settings.FindProperty("additionalFanhuaAnchors");
            var anchors=new Vector2Int[extra.arraySize+1];
            anchors[0]=settings.FindProperty("fanhuaAnchor").vector2IntValue;
            for(int i=0;i<extra.arraySize;i++)anchors[i+1]=extra.GetArrayElementAtIndex(i).vector2IntValue;
            var water=player.GetComponent<PrototypeWaterLevel>();
            var gate=root.GetComponentInChildren<PrototypePressureGate>(true);
            bool pair=true;
            if(gate!=null)
                using(var gateSettings=new SerializedObject(gate))
                    pair=gateSettings.FindProperty("requireStoneAndPaperPair").boolValue;
            return new FanhuaLevelLayout.SceneSettings
            {
                anchors=anchors,origin=settings.FindProperty("fanhuaGridOrigin").vector2IntValue,
                size=settings.FindProperty("fanhuaGridSize").vector2IntValue,
                palette=settings.FindProperty("initialFanhuaPalette").intValue,
                fallInterval=water!=null?water.flowInterval:.4f,pairMaterials=pair
            };
        }
    }

    public static void RegisterSceneCell(FanhuaLevelLayout layout,GameObject obj,FanhuaCellKind kind)
    {
        var cell=ReadSceneCell(obj,kind);
        if(!new RectInt(layout.origin,layout.size).Contains(cell.position))
            throw new InvalidOperationException("选中对象不在地图范围内。");
        if(layout.cells.Any(existing=>existing.position==cell.position&&
            (existing.kind==FanhuaCellKind.Floor)==(kind==FanhuaCellKind.Floor)))
            throw new InvalidOperationException("目标格已有同层元素，请先移到空格。");
        if((kind==FanhuaCellKind.Spawn||kind==FanhuaCellKind.Exit)&&layout.cells.Any(existing=>existing.kind==kind))
            throw new InvalidOperationException("关卡只能有一个出生点和一个出口。");
        Undo.RecordObject(layout,"登记场景关卡元素");
        layout.cells.Add(cell);
        layout.sceneCells.Add(new FanhuaLevelLayout.SceneCell{sceneObject=obj,cell=cell});
        EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
    }

    public static bool SynchronizeScene(FanhuaLevelLayout layout)
    {
        var root=layout.transform.Find(GeneratedName);
        if(root==null||EditorApplication.isPlayingOrWillChangePlaymode)return false;

        var observed=new List<FanhuaLevelLayout.SceneCell>();
        var removed=new List<FanhuaLevelLayout.Cell>();
        var added=new List<FanhuaLevelLayout.Cell>();
        foreach(var binding in layout.sceneCells)
        {
            var obj=binding.sceneObject;
            if(obj==null||obj.scene!=layout.gameObject.scene)
            {
                removed.Add(binding.cell);
                continue;
            }
            var cell=ReadSceneCell(obj,binding.cell.kind);
            observed.Add(new FanhuaLevelLayout.SceneCell{sceneObject=obj,cell=cell});
            if(!cell.Equals(binding.cell))
            {
                removed.Add(binding.cell);
                added.Add(cell);
            }
        }
        bool migrated=layout.sceneCells.Count==0;
        foreach(Transform child in root)
        {
            if(observed.Any(binding=>binding.sceneObject==child.gameObject))continue;

            int suffix=child.name.LastIndexOf(" (",StringComparison.Ordinal);
            string name=suffix<0?child.name:child.name.Substring(0,suffix);
            var original=observed.FindIndex(binding=>CellName(binding.cell)==name);
            FanhuaCellKind kind;
            var authored=layout.cells.FindIndex(cell=>cell.kind!=FanhuaCellKind.Flower&&CellName(cell)==name);
            if(authored>=0)kind=layout.cells[authored].kind;
            else if(original>=0)kind=observed[original].cell.kind;
            else
            {
                int index=Array.FindIndex(CellNames,prefix=>prefix.Length>0&&name.StartsWith(prefix+" ",StringComparison.Ordinal));
                if(index<0)continue;
                kind=(FanhuaCellKind)index;
            }
            var actual=ReadSceneCell(child.gameObject,kind);
            observed.Add(new FanhuaLevelLayout.SceneCell{sceneObject=child.gameObject,cell=actual});
            if(migrated&&authored>=0&&!actual.Equals(layout.cells[authored]))removed.Add(layout.cells[authored]);
            if(!layout.cells.Contains(actual)||!migrated)added.Add(actual);
        }
        var settings=ReadSettings(root);
        var baseline=layout.sceneSettings;
        bool settingsChanged=settings!=null&&(baseline==null||
            settings.origin!=baseline.origin||settings.size!=baseline.size||
            settings.palette!=baseline.palette||settings.fallInterval!=baseline.fallInterval||
            settings.pairMaterials!=baseline.pairMaterials||!settings.anchors.SequenceEqual(baseline.anchors));
        if(!settingsChanged&&removed.Count==0&&added.Count==0&&observed.Count==layout.sceneCells.Count)return false;
        Undo.RecordObject(layout,"同步场景关卡元素");
        foreach(var cell in removed)
            if(!observed.Any(binding=>binding.cell.Equals(cell)))layout.cells.Remove(cell);
        foreach(var cell in added)if(!layout.cells.Contains(cell))layout.cells.Add(cell);
        if(settingsChanged&&baseline!=null)
        {
            if(settings.origin!=baseline.origin)layout.origin=settings.origin;
            if(settings.size!=baseline.size)layout.size=settings.size;
            if(settings.palette!=baseline.palette)layout.palette=settings.palette;
            if(settings.fallInterval!=baseline.fallInterval)layout.fallInterval=settings.fallInterval;
            if(settings.pairMaterials!=baseline.pairMaterials)layout.requireOneStoneAndOnePaper=settings.pairMaterials;
            if(!settings.anchors.SequenceEqual(baseline.anchors))
            {
                layout.cells.RemoveAll(cell=>cell.kind==FanhuaCellKind.Flower);
                foreach(var anchor in settings.anchors)
                    layout.cells.Add(new FanhuaLevelLayout.Cell(anchor,FanhuaCellKind.Flower));
            }
        }
        layout.sceneSettings=settings;
        layout.sceneCells=observed;
        EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
        return true;
    }

    public static void Build(FanhuaLevelLayout layout,bool recordUndo=true)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("请先退出Play模式。");
        SynchronizeScene(layout);
        string error=Validate(layout);if(error!=null)throw new InvalidOperationException(error);
        if(recordUndo)Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("应用翻花关卡布局");
        var root=layout.transform.Find(GeneratedName);
        var generated=root!=null?root.gameObject:new GameObject(GeneratedName);
        if(root==null)
        {
            generated.transform.SetParent(layout.transform,false);
            if(recordUndo)Undo.RegisterCreatedObjectUndo(generated,"生成关卡物体");
        }
        if(recordUndo)Undo.RecordObject(layout,"更新关卡对象引用");
        var previous=new List<FanhuaLevelLayout.SceneCell>(layout.sceneCells);
        var bindings=new List<FanhuaLevelLayout.SceneCell>();
        GameObject Existing(FanhuaLevelLayout.Cell cell)
        {
            int index=previous.FindIndex(binding=>binding.sceneObject!=null&&binding.cell.Equals(cell));
            if(index<0)return null;
            var obj=previous[index].sceneObject;
            previous.RemoveAt(index);
            bindings.Add(new FanhuaLevelLayout.SceneCell{sceneObject=obj,cell=cell});
            return obj;
        }
        var solids=new List<BoxCollider>();var sources=new List<PrototypeFallingBlock>();var plates=new List<Transform>();var doors=new List<BoxCollider>();var flowers=new List<Vector2Int>();Transform exit=null;
        var materials=new Dictionary<Color,Material>();var yellow=new Color(.96f,.78f,.32f);var beige=Color.white;var blue=new Color(.24f,.49f,.81f);var green=new Color(.3f,.7f,.45f);
        FanhuaLevelLayout.Cell activeCell=default;
        bool createdCell=false;
        GameObject Cube(string name,Vector2Int at,float height,Vector3 size,Color color)
        {
            var existing=Existing(activeCell);
            createdCell=existing==null;
            if(existing!=null)return existing;
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=$"{name} {at.x},{at.y}";o.transform.SetParent(generated.transform);o.transform.position=new Vector3(at.x,height,at.y);o.transform.localScale=size;
            if(!materials.TryGetValue(color,out var mat)){mat=new Material(Shader.Find("Standard"));mat.color=color;materials.Add(color,mat);}o.GetComponent<Renderer>().sharedMaterial=mat;
            bindings.Add(new FanhuaLevelLayout.SceneCell{sceneObject=o,cell=activeCell});
            if(recordUndo)Undo.RegisterCreatedObjectUndo(o,"生成关卡元素");
            return o;
        }
        foreach(var cell in layout.cells)
        {
            activeCell=cell;
            var at=cell.position;GameObject o;
            switch(cell.kind)
            {
                case FanhuaCellKind.Floor:Cube("Floor",at,-.1f,new Vector3(1,.2f,1),(at.x+at.y)%2==0?beige:beige*.96f);break;
                case FanhuaCellKind.Yellow:solids.Add(RequireComponent<BoxCollider>(Cube("Fixed wall",at,.5f,Vector3.one,yellow),recordUndo));break;
                case FanhuaCellKind.Blue:
                    var blueObject=Cube("Blue",at,.5f,new Vector3(.96f,1,.96f),blue);var b=RequireComponent<PrototypeFallingBlock>(blueObject,recordUndo);b.EnterableBlue=true;sources.Add(b);break;
                case FanhuaCellKind.RedUp:case FanhuaCellKind.RedDown:case FanhuaCellKind.RedLeft:case FanhuaCellKind.RedRight:
                    o=Cube("Red spike",at,.5f,Vector3.one,new Color(.9f,.22f,.16f));
                    bool needsDirection=!o.TryGetComponent<Unit02FireTile>(out var fire);
                    if(needsDirection)fire=RequireComponent<Unit02FireTile>(o,recordUndo);
                    Vector2 direction=cell.kind==FanhuaCellKind.RedDown?Vector2.down:cell.kind==FanhuaCellKind.RedLeft?Vector2.left:cell.kind==FanhuaCellKind.RedRight?Vector2.right:Vector2.up;
                    var fs=new SerializedObject(fire);fs.FindProperty("spikeDirection").vector2Value=direction;if(needsDirection)fs.ApplyModifiedProperties();break;
                case FanhuaCellKind.PushYellow:
                    o=Cube("Gray push block",at,.5f,new Vector3(.96f,1,.96f),Color.gray);if(!o.TryGetComponent<Rigidbody>(out _))RequireComponent<Rigidbody>(o,recordUndo).isKinematic=true;RequireComponent<PrototypePushBox>(o,recordUndo);break;
                case FanhuaCellKind.Switch:
                    o=Cube("Material switch",at,.025f,new Vector3(.8f,.05f,.8f),new Color(.04f,.33f,.28f));if(createdCell&&o.TryGetComponent<Collider>(out var collider))RemoveObject(collider,recordUndo);plates.Add(o.transform);break;
                case FanhuaCellKind.Door:var d=RequireComponent<BoxCollider>(Cube("Green door",at,.5f,Vector3.one,green),recordUndo);doors.Add(d);solids.Add(d);break;
                case FanhuaCellKind.Exit:o=Cube("Exit",at,.025f,new Vector3(.7f,.05f,.7f),green);if(createdCell&&o.TryGetComponent<Collider>(out var exitCollider))RemoveObject(exitCollider,recordUndo);exit=o.transform;break;
                case FanhuaCellKind.Flower:flowers.Add(at);break;
            }
        }
        bool topologyChanged=!layout.appliedObjects
            .SequenceEqual(bindings.Select(binding=>binding.sceneObject)
                .Concat(layout.sceneCells.Where(binding=>binding.cell.kind==FanhuaCellKind.Spawn).Select(binding=>binding.sceneObject)));
        PrototypePressureGate gate=null;
        if(doors.Count>0)
        {
            int gateDoor=doors.FindIndex(door=>door.GetComponent<PrototypePressureGate>()!=null);
            if(gateDoor>0)
            {
                var existingDoor=doors[gateDoor];
                doors.RemoveAt(gateDoor);
                doors.Insert(0,existingDoor);
            }
            gate=RequireComponent<PrototypePressureGate>(doors[0].gameObject,recordUndo);var gs=new SerializedObject(gate);
            if(topologyChanged||gs.FindProperty("door").objectReferenceValue==null)
            {
            gs.FindProperty("door").objectReferenceValue=doors[0];gs.FindProperty("doorVisual").objectReferenceValue=doors[0].GetComponent<Renderer>();
            var ps=gs.FindProperty("pairedMaterialPlates");ps.arraySize=plates.Count;for(int i=0;i<plates.Count;i++)ps.GetArrayElementAtIndex(i).objectReferenceValue=plates[i];
            var links=gs.FindProperty("linkedDoors");links.arraySize=doors.Count-1;for(int i=1;i<doors.Count;i++)links.GetArrayElementAtIndex(i-1).objectReferenceValue=doors[i];
            }
            gs.FindProperty("requireStoneAndPaperPair").boolValue=layout.requireOneStoneAndOnePaper;
            gs.ApplyModifiedProperties();
        }
        var spawn=layout.cells.First(c=>c.kind==FanhuaCellKind.Spawn).position;
        var spawnCell=new FanhuaLevelLayout.Cell(spawn,FanhuaCellKind.Spawn);
        var avatar=Existing(spawnCell);
        if(avatar==null)
        {
            int oldSpawn=previous.FindIndex(binding=>binding.cell.kind==FanhuaCellKind.Spawn&&binding.sceneObject!=null);
            if(oldSpawn>=0)
            {
                avatar=previous[oldSpawn].sceneObject;
                previous.RemoveAt(oldSpawn);
                if(recordUndo)Undo.RecordObject(avatar.transform,"移动出生点");
                var previousPosition=avatar.transform.position;
                avatar.transform.position=new Vector3(spawn.x,previousPosition.y,spawn.y);
                bindings.Add(new FanhuaLevelLayout.SceneCell{sceneObject=avatar,cell=spawnCell});
            }
        }
        bool newAvatar=avatar==null;
        if(newAvatar)
        {
            avatar=GameObject.CreatePrimitive(PrimitiveType.Capsule);avatar.name="Player";
            avatar.transform.SetParent(generated.transform,false);avatar.transform.position=new Vector3(spawn.x,.7f,spawn.y);
            avatar.GetComponent<CapsuleCollider>().height=1.4f;avatar.GetComponent<CapsuleCollider>().radius=.32f;
            avatar.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Player.mat");
            if(recordUndo)Undo.RegisterCreatedObjectUndo(avatar,"生成玩家");
            bindings.Add(new FanhuaLevelLayout.SceneCell{sceneObject=avatar,cell=spawnCell});
        }
        RequireComponent<Rigidbody>(avatar,recordUndo);
        var player=RequireComponent<PrototypePlayer>(avatar,recordUndo);
        if(layout.reviewStage>0)RequireComponent<LearningFiveNavigation>(avatar,recordUndo).stage=layout.reviewStage;
        var water=RequireComponent<PrototypeWaterLevel>(avatar,recordUndo);
        if(newAvatar){water.switchPosition=new Vector2(999,999);water.returnShore=spawn;}
        if(recordUndo)Undo.RecordObject(water,"更新下落间隔");
        water.flowInterval=layout.fallInterval;
        var so=new SerializedObject(player);if(newAvatar){so.FindProperty("groundLayers").intValue=1;so.FindProperty("enableFanhuaTest").boolValue=true;}so.FindProperty("fanhuaAnchor").vector2IntValue=flowers[0];so.FindProperty("initialFanhuaPalette").intValue=layout.palette;
        var anchors=so.FindProperty("additionalFanhuaAnchors");anchors.arraySize=flowers.Count-1;for(int i=1;i<flowers.Count;i++)anchors.GetArrayElementAtIndex(i-1).vector2IntValue=flowers[i];
        so.FindProperty("fanhuaGridOrigin").vector2IntValue=layout.origin;so.FindProperty("fanhuaGridSize").vector2IntValue=layout.size;
        if(newAvatar){so.FindProperty("teachFanhuaDirections").boolValue=false;so.FindProperty("jumpHeight").floatValue=1.2f;so.FindProperty("sideSpeed").floatValue=4;so.FindProperty("fallLimit").floatValue=layout.origin.y-3;}
        if(newAvatar||topologyChanged)
        {
        so.FindProperty("levelExit").objectReferenceValue=exit;so.FindProperty("exitGate").objectReferenceValue=gate;
        if(newAvatar)so.FindProperty("requireAllGatesAtExit").boolValue=gate!=null;
        var arr=so.FindProperty("gates");arr.arraySize=gate==null?0:1;if(gate!=null)arr.GetArrayElementAtIndex(0).objectReferenceValue=gate;
        arr=so.FindProperty("platformSolids");arr.arraySize=solids.Count;for(int i=0;i<solids.Count;i++)arr.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];arr=so.FindProperty("fallingBlocks");arr.arraySize=sources.Count;for(int i=0;i<sources.Count;i++)arr.GetArrayElementAtIndex(i).objectReferenceValue=sources[i];
        }
        so.ApplyModifiedProperties();
        if(generated.GetComponentInChildren<PrototypeCamera>(true)==null)
        {
            var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));camera.transform.SetParent(generated.transform);camera.tag="MainCamera";camera.GetComponent<Camera>().orthographic=true;camera.GetComponent<Camera>().orthographicSize=Mathf.Max(7,layout.size.y*.47f);camera.GetComponent<Camera>().backgroundColor=new Color(.93f,.94f,.9f);camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            var cs=new SerializedObject(camera.GetComponent<PrototypeCamera>());cs.FindProperty("player").objectReferenceValue=player;cs.FindProperty("focus").vector3Value=new Vector3(layout.origin.x+(layout.size.x-1)*.5f,.5f,layout.origin.y+(layout.size.y-1)*.5f);cs.ApplyModifiedPropertiesWithoutUndo();
            if(recordUndo)Undo.RegisterCreatedObjectUndo(camera,"生成相机");
        }
        if(root==null)
        {
            var light=new GameObject("Daylight",typeof(Light));light.transform.SetParent(generated.transform,false);
            light.transform.rotation=Quaternion.Euler(50,-30,0);RenderSettings.ambientLight=Color.white*.75f;
            if(recordUndo)Undo.RegisterCreatedObjectUndo(light,"生成灯光");
        }
        foreach(var binding in previous)if(binding.sceneObject!=null)RemoveObject(binding.sceneObject,recordUndo);
        layout.sceneCells=bindings;
        layout.appliedObjects=bindings.Select(binding=>binding.sceneObject).ToList();
        layout.sceneSettings=ReadSettings(generated.transform);
        if(recordUndo)Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);Physics.SyncTransforms();Selection.activeGameObject=layout.gameObject;
    }
    private static T RequireComponent<T>(GameObject obj,bool recordUndo) where T:Component
    {
        if(obj.TryGetComponent<T>(out var component))return component;
        return recordUndo?Undo.AddComponent<T>(obj):obj.AddComponent<T>();
    }

    private static void RemoveObject(UnityEngine.Object obj,bool recordUndo)
    {
        if(recordUndo)Undo.DestroyObjectImmediate(obj);
        else UnityEngine.Object.DestroyImmediate(obj);
    }
}
