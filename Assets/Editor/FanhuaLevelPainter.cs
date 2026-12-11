using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class FanhuaLevelPainter : EditorWindow
{
    static readonly string[] Labels={"地板","固定黄块","蓝块","红刺↑","红刺↓","红刺←","红刺→","可推灰箱","翻花基部","开关","门","出口","出生点","擦除"};
    FanhuaLevelLayout layout;int brush;bool painting=true,rectangle,addFloor;Vector2 scroll;Vector2Int? dragStart,lastCell;int strokeGroup;
    private const double MapFlashPeriod = .45;
    private double mapFlashStart = double.NegativeInfinity;
    private bool flashOrigin;

    [MenuItem("Fanhua/关卡画板")]
    public static void Open()
    {
        // Keep the palette visible when the user clicks the Scene view.
        foreach(var old in Resources.FindObjectsOfTypeAll<FanhuaLevelPainter>())old.Close();
        var window=CreateInstance<FanhuaLevelPainter>();window.titleContent=new GUIContent("翻花关卡画板");
        window.minSize=new Vector2(340,520);window.ShowUtility();
    }
    void OnEnable(){SceneView.duringSceneGui+=SceneGUI;Undo.undoRedoPerformed+=Refresh;EditorSceneManager.activeSceneChangedInEditMode+=OnSceneChanged;EditorApplication.playModeStateChanged+=OnPlayModeChanged;FindLayout();}
    void OnFocus(){FindLayout();}
    void OnDisable(){EditorApplication.update-=UpdateMapFlash;SceneView.duringSceneGui-=SceneGUI;Undo.undoRedoPerformed-=Refresh;EditorSceneManager.activeSceneChangedInEditMode-=OnSceneChanged;EditorApplication.playModeStateChanged-=OnPlayModeChanged;}
    void Refresh(){Repaint();SceneView.RepaintAll();}
    void OnInspectorUpdate()
    {
        if(layout!=null&&FanhuaLevelAuthoring.SynchronizeScene(layout))Refresh();
    }
    void OnSelectionChange(){Repaint();}
    void OnPlayModeChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            layout=null;
            dragStart=null;
            lastCell=null;
            FindLayout();
        }
        Refresh();
    }
    void OnSceneChanged(Scene previous, Scene next)
    {
        layout=null;dragStart=null;lastCell=null;scroll=Vector2.zero;
        mapFlashStart=double.NegativeInfinity;
        FindLayout();
        Refresh();
    }
    void FindLayout()
    {
        var scene=SceneManager.GetActiveScene();
        if(layout!=null&&layout.gameObject.scene==scene)return;
        layout=null;
        if(!scene.isLoaded)return;
        foreach(var root in scene.GetRootGameObjects())
        {
            layout=root.GetComponentInChildren<FanhuaLevelLayout>(true);
            if(layout!=null)break;
        }
    }
    int campaignIndex;
    bool CampaignScene => System.Array.IndexOf(CampaignFlow.Paths, SceneManager.GetActiveScene().path)>0;
    void CampaignControls()
    {
        EditorGUILayout.LabelField("StartMenu 第一页 · 主线关卡",EditorStyles.boldLabel);
        var names=new string[CampaignFlow.Paths.Length-1];
        for(int i=0;i<names.Length;i++)names[i]=System.IO.Path.GetFileNameWithoutExtension(CampaignFlow.Paths[i+1]);
        campaignIndex=EditorGUILayout.Popup("主线关卡",campaignIndex,names);
        if(GUILayout.Button("打开并编辑选中关卡"))
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(CampaignFlow.Paths[campaignIndex+1],OpenSceneMode.Single);
                FindLayout();
                GUIUtility.ExitGUI();
            }
        }
        if(!CampaignScene)return;
        if(GUILayout.Button("保存当前主线关卡"))EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        if(GUILayout.Button("保存并从 StartMenu 第一页测试"))
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(CampaignFlow.Paths[0],OpenSceneMode.Single);
                EditorApplication.isPlaying=true;
            }
        }
    }
    void SceneObjectControls()
    {
        var scene=SceneManager.GetActiveScene();
        EditorGUILayout.LabelField("场景对象编辑",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("在 Hierarchy 或 Scene 里选中要修改的对象。可以在画板调整位置，或打开 Inspector 编辑组件和机关引用。",MessageType.Info);
        var selected=Selection.activeGameObject;
        if(selected==null||selected.scene!=scene)selected=null;
        var target=(GameObject)EditorGUILayout.ObjectField("编辑对象",selected,typeof(GameObject),true);
        if(target!=selected&&target!=null&&target.scene==scene)
        {
            Selection.activeGameObject=target;
            selected=target;
        }
        if(selected==null)return;

        var transform=selected.transform;
        EditorGUI.BeginChangeCheck();
        var position=EditorGUILayout.Vector3Field("局部位置",transform.localPosition);
        if(EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(transform,"移动关卡对象");
            transform.localPosition=position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
        }
        if(GUILayout.Button("在 Inspector 编辑选中对象"))EditorApplication.ExecuteMenuItem("Window/General/Inspector");
    }
    static void FlowerPositionField(SerializedProperty property, string label)
    {
        EditorGUILayout.LabelField(label);
        var position=property.vector2IntValue;
        using(new EditorGUI.IndentLevelScope())
        {
            EditorGUI.BeginChangeCheck();
            position.x=EditorGUILayout.DelayedIntField("X",position.x);
            position.y=EditorGUILayout.DelayedIntField("Z",position.y);
            if(EditorGUI.EndChangeCheck())property.vector2IntValue=position;
        }
    }
    static IEnumerable<SerializedObject> SceneFlowerSettings()
    {
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach(var player in root.GetComponentsInChildren<PrototypePlayer>())
            {
                var settings=new SerializedObject(player);
                if(settings.FindProperty("enableFanhuaTest").boolValue)yield return settings;
                else settings.Dispose();
            }
        }
    }
    void SceneFlowerControls()
    {
        foreach(var settings in SceneFlowerSettings())
        {
            using(settings)
            {
                EditorGUILayout.LabelField("翻花基部 · "+settings.targetObject.name,EditorStyles.boldLabel);
                FlowerPositionField(settings.FindProperty("fanhuaAnchor"),"主翻花左下格");
                var additional=settings.FindProperty("additionalFanhuaAnchors");
                for(int i=0;i<additional.arraySize;i++)
                    FlowerPositionField(additional.GetArrayElementAtIndex(i),$"翻花 {i+2} 左下格");
                if(settings.ApplyModifiedProperties())SceneView.RepaintAll();
            }
        }
    }
    void LayoutFlowerControls(SerializedObject settings)
    {
        var cells=settings.FindProperty("cells");
        int flowerIndex=0;
        for(int i=0;i<layout.cells.Count;i++)
        {
            if(layout.cells[i].kind!=FanhuaCellKind.Flower)continue;

            if(flowerIndex==0)EditorGUILayout.LabelField("翻花基部位置",EditorStyles.boldLabel);
            var label=flowerIndex==0?"主翻花左下格":$"翻花 {flowerIndex+1} 左下格";
            FlowerPositionField(cells.GetArrayElementAtIndex(i).FindPropertyRelative("position"),label);
            flowerIndex++;
        }
    }
    void OnGUI()
    {
        bool playing=EditorApplication.isPlayingOrWillChangePlaymode;
        if(playing)
        {
            EditorGUILayout.HelpBox("Unity 正在试玩。停止试玩后即可编辑当前关卡。",MessageType.Info);
            if(GUILayout.Button("停止试玩并返回关卡编辑"))
            {
                EditorApplication.isPlaying=false;
                GUIUtility.ExitGUI();
            }
        }
        scroll=EditorGUILayout.BeginScrollView(scroll);
        using(new EditorGUI.DisabledScope(playing))
        {
            CampaignControls();
            if(CampaignScene&&layout==null)
            {
                SceneFlowerControls();
                SceneObjectControls();
                EditorGUILayout.EndScrollView();
                return;
            }
            EditorGUILayout.LabelField("选材料 → Scene彩色预览 → 应用后生成物体",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("编辑模式中使用。左键涂画，Shift+左键擦除，Ctrl/Cmd+Z撤回。1格=1单位；地板和材料分为两层，擦地板请选“地板”并按Shift。画板改动用“应用”写入场景。生成对象可在 Scene 或 Hierarchy 移动、复制和删除，组件参数在 Inspector 修改。",MessageType.Info);
            layout=(FanhuaLevelLayout)EditorGUILayout.ObjectField("关卡布局",layout,typeof(FanhuaLevelLayout),true);
            if(layout==null)
            {
                SceneFlowerControls();
                if(GUILayout.Button("寻找当前关卡布局"))FindLayout();
                if(GUILayout.Button("新建空白关卡"))NewRoom();EditorGUILayout.EndScrollView();return;
            }
            if(Event.current.type==EventType.Layout)FanhuaLevelAuthoring.SynchronizeScene(layout);
            var so=new SerializedObject(layout);so.Update();MapField(so.FindProperty("origin"),"地图左下格",true);MapField(so.FindProperty("size"),"地图格数",false);EditorGUILayout.PropertyField(so.FindProperty("fallInterval"),new GUIContent("下落一格的秒数"));
            EditorGUILayout.PropertyField(so.FindProperty("palette"),new GUIContent("翻花初始配色 0=A"));LayoutFlowerControls(so);
            if(so.ApplyModifiedProperties())SceneView.RepaintAll();
            painting=EditorGUILayout.ToggleLeft("开启Scene画笔（关闭后可正常选物体）",painting);rectangle=EditorGUILayout.ToggleLeft("拖矩形填充",rectangle);addFloor=EditorGUILayout.ToggleLeft("放材料时同时补地板",addFloor);
            int next=GUILayout.SelectionGrid(brush,Labels,3,GUILayout.MinHeight(150));if(next!=brush){brush=next;SceneView.RepaintAll();}
            if(brush==(int)FanhuaCellKind.Flower)EditorGUILayout.HelpBox("翻花占2×2，放置点是左下格。首朵为主翻花；在旁边留出拉伸站位与地板。",MessageType.None);
            int switches=layout.cells.FindAll(cell=>cell.kind==FanhuaCellKind.Switch).Count;
            int doors=layout.cells.FindAll(cell=>cell.kind==FanhuaCellKind.Door).Count;
            if(doors>0||switches>0||brush==(int)FanhuaCellKind.Door||brush==(int)FanhuaCellKind.Switch)
            {
                EditorGUILayout.LabelField($"网格门组 · {doors} 格门 / {switches} 个开关",EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("所有门格共用一组开关。用画笔增减开关，全部压住时开门。",MessageType.None);
                so.Update();
                using(new EditorGUI.DisabledScope(switches<2))
                {
                    EditorGUILayout.PropertyField(so.FindProperty("requireOneStoneAndOnePaper"),new GUIContent("至少两个不同开关分别由灰石和黄纸压住"));
                }
                so.ApplyModifiedProperties();
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("俯视并对准地图"))Focus();
                if(GUILayout.Button("选中布局"))Selection.activeGameObject=layout.gameObject;
            }
            string error=FanhuaLevelAuthoring.Validate(layout);EditorGUILayout.HelpBox(error??$"布局检查通过，共{layout.cells.Count}格。还需实际试玩检查跳跃、时序和解法。",error==null?MessageType.Info:MessageType.Warning);
            using(new EditorGUI.DisabledScope(error!=null))
            {
                if(GUILayout.Button("应用布局到场景",GUILayout.Height(30)))Apply(false);
                if(GUILayout.Button("应用并试玩",GUILayout.Height(30)))Apply(true);
            }
            var selected=Selection.activeGameObject;
            if(selected!=null&&layout.sceneCells.Exists(binding=>binding.sceneObject==selected))
            {
                EditorGUILayout.LabelField("选中对象 · "+selected.name,EditorStyles.boldLabel);
                if(GUILayout.Button("在 Inspector 编辑组件参数"))EditorApplication.ExecuteMenuItem("Window/General/Inspector");
            }
            else if(selected!=null&&selected!=layout.gameObject&&selected.scene==layout.gameObject.scene&&
                brush<Labels.Length-1&&brush!=(int)FanhuaCellKind.Flower&&
                !layout.transform.IsChildOf(selected.transform)&&selected.transform!=layout.transform.Find(FanhuaLevelAuthoring.GeneratedName))
            {
                if(GUILayout.Button("将选中对象添加为"+Labels[brush]))
                {
                    try{FanhuaLevelAuthoring.RegisterSceneCell(layout,selected,(FanhuaCellKind)brush);Refresh();}
                    catch(System.InvalidOperationException errorMessage){ShowNotification(new GUIContent(errorMessage.Message));}
                }
            }
            if(GUILayout.Button("新建空白关卡"))NewRoom();
            EditorGUILayout.HelpBox("改完按Ctrl/Cmd+S保存。想做新关卡，先用File → Save As另存场景，再画，避免覆盖第五关。退出Play后继续编辑。",MessageType.None);
        }
        EditorGUILayout.EndScrollView();
    }
    void Apply(bool play)
    {
        try{FanhuaLevelAuthoring.Build(layout);if(play)EditorApplication.isPlaying=true;else Focus();}
        catch(System.Exception e){Debug.LogException(e);ShowNotification(new GUIContent(e.Message));}
    }
    void NewRoom()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);layout=new GameObject("My Fanhua level · editable layout").AddComponent<FanhuaLevelLayout>();layout.size=new Vector2Int(12,10);
        for(int x=0;x<=6;x++)for(int z=0;z<=4;z++)SetCell(layout,new Vector2Int(x,z),(int)FanhuaCellKind.Floor,false,false);
        SetCell(layout,new Vector2Int(1,2),(int)FanhuaCellKind.Flower,false,false);SetCell(layout,new Vector2Int(3,2),(int)FanhuaCellKind.Spawn,false,false);SetCell(layout,new Vector2Int(6,2),(int)FanhuaCellKind.Exit,false,false);
        FanhuaLevelAuthoring.Build(layout);Focus();
    }
    void Focus()
    {
        if(layout==null)return;var view=SceneView.lastActiveSceneView;if(view==null)view=EditorWindow.GetWindow<SceneView>();view.orthographic=true;
        view.LookAt(new Vector3(layout.origin.x+(layout.size.x-1)*.5f,0,layout.origin.y+(layout.size.y-1)*.5f),Quaternion.Euler(90,0,0),Mathf.Max(layout.size.x,layout.size.y)*.6f);view.Repaint();
    }
    public static void SetCell(FanhuaLevelLayout target,Vector2Int at,int selected,bool erase,bool floorUnder)
    {
        if(!new RectInt(target.origin,target.size).Contains(at))return;
        bool floor=selected==(int)FanhuaCellKind.Floor;
        target.cells.RemoveAll(c=>c.position==at&&(floor?c.kind==FanhuaCellKind.Floor:c.kind!=FanhuaCellKind.Floor));
        if(erase||selected>=Labels.Length-1)return;
        var kind=(FanhuaCellKind)selected;
        if(kind==FanhuaCellKind.Spawn||kind==FanhuaCellKind.Exit)target.cells.RemoveAll(c=>c.kind==kind);
        target.cells.Add(new FanhuaLevelLayout.Cell(at,kind));
        if(floorUnder&&!floor&&!target.cells.Exists(c=>c.position==at&&c.kind==FanhuaCellKind.Floor))target.cells.Add(new FanhuaLevelLayout.Cell(at,FanhuaCellKind.Floor));
    }
    void Paint(Vector2Int at,bool erase)
    {
        SetCell(layout,at,brush,erase,addFloor);EditorUtility.SetDirty(layout);EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
    }
    static void DrawFlowerBase(Vector2Int anchor)
    {
        var center=new Vector3(anchor.x+.5f,.5f,anchor.y+.5f);
        using(new Handles.DrawingScope(ColorFor(FanhuaCellKind.Flower)))
        {
            Handles.DrawWireCube(center,new Vector3(2f,1f,2f));
            Handles.Label(center+Vector3.up*.55f,$"翻花基部  X {anchor.x}  Z {anchor.y}");
        }
    }
    void DrawFlowerBases()
    {
        if(layout!=null&&layout.gameObject.scene==SceneManager.GetActiveScene())
        {
            foreach(var cell in layout.cells)
                if(cell.kind==FanhuaCellKind.Flower)DrawFlowerBase(cell.position);
            return;
        }

        foreach(var settings in SceneFlowerSettings())
        {
            using(settings)
            {
                DrawFlowerBase(settings.FindProperty("fanhuaAnchor").vector2IntValue);
                var additional=settings.FindProperty("additionalFanhuaAnchors");
                for(int i=0;i<additional.arraySize;i++)
                    DrawFlowerBase(additional.GetArrayElementAtIndex(i).vector2IntValue);
            }
        }
    }
    void MapField(SerializedProperty property,string label,bool isOrigin)
    {
        var content=new GUIContent(label);
        var rect=EditorGUILayout.GetControlRect(true,EditorGUI.GetPropertyHeight(property,content));
        var input=Event.current;
        if(input.type==EventType.MouseDown&&input.button==0&&rect.Contains(input.mousePosition))
        {
            flashOrigin=isOrigin;
            mapFlashStart=EditorApplication.timeSinceStartup;
            EditorApplication.update-=UpdateMapFlash;
            EditorApplication.update+=UpdateMapFlash;
            SceneView.RepaintAll();
        }
        EditorGUI.PropertyField(rect,property,content);
    }

    void UpdateMapFlash()
    {
        if(EditorApplication.timeSinceStartup-mapFlashStart>=2*MapFlashPeriod)
            EditorApplication.update-=UpdateMapFlash;
        SceneView.RepaintAll();
    }

    void DrawMapBounds()
    {
        if(layout==null||layout.gameObject.scene!=SceneManager.GetActiveScene())return;
        var origin=layout.origin;
        var size=layout.size;
        if(size.x<=0||size.y<=0)return;

        float x=origin.x-.5f,z=origin.y-.5f;
        const float y=.08f;
        double elapsed=EditorApplication.timeSinceStartup-mapFlashStart;
        bool bright=elapsed<2*MapFlashPeriod&&elapsed%MapFlashPeriod<MapFlashPeriod*.5;
        var outline=new Color(.1f,.8f,1f,bright&&!flashOrigin?.95f:.45f);
        using(new Handles.DrawingScope(outline))
            Handles.DrawAAPolyLine(bright&&!flashOrigin?5f:2f,
                new Vector3(x,y,z),new Vector3(x+size.x,y,z),new Vector3(x+size.x,y,z+size.y),
                new Vector3(x,y,z+size.y),new Vector3(x,y,z));

        if(bright&&flashOrigin)
        {
            var corners=new[]{new Vector3(x,y,z),new Vector3(x+1,y,z),
                new Vector3(x+1,y,z+1),new Vector3(x,y,z+1)};
            Handles.DrawSolidRectangleWithOutline(corners,new Color(1f,.8f,.1f,.5f),Color.yellow);
            Handles.Label(new Vector3(origin.x,y,origin.y),$"地图左下格  X {origin.x}  Z {origin.y}");
        }
    }

    void SceneGUI(SceneView view)
    {
        if(EditorApplication.isPlaying)return;
        if(Event.current.type==EventType.Repaint)
        {
            DrawFlowerBases();
            var previousDepthTest=Handles.zTest;
            try
            {
                Handles.zTest=UnityEngine.Rendering.CompareFunction.Always;
                DrawMapBounds();
            }
            finally
            {
                Handles.zTest=previousDepthTest;
            }
        }
        if(layout==null||layout.gameObject.scene!=SceneManager.GetActiveScene()||!painting)return;
        var bounds=new RectInt(layout.origin,layout.size);var e=Event.current;
        for(int x=bounds.xMin;x<=bounds.xMax;x++){Handles.color=new Color(.2f,.3f,.4f,.2f);Handles.DrawLine(new Vector3(x-.5f,.02f,bounds.yMin-.5f),new Vector3(x-.5f,.02f,bounds.yMax-.5f));}
        for(int z=bounds.yMin;z<=bounds.yMax;z++){Handles.color=new Color(.2f,.3f,.4f,.2f);Handles.DrawLine(new Vector3(bounds.xMin-.5f,.02f,z-.5f),new Vector3(bounds.xMax-.5f,.02f,z-.5f));}
        foreach(var cell in layout.cells)
        {
            if(cell.kind==FanhuaCellKind.Flower)continue;
            var center=new Vector3(cell.position.x,.06f,cell.position.y);var color=ColorFor(cell.kind);color.a=cell.kind==FanhuaCellKind.Floor?.12f:.65f;
            var corners=new[]{center+new Vector3(-.46f,0,-.46f),center+new Vector3(-.46f,0,.46f),center+new Vector3(.46f,0,.46f),center+new Vector3(.46f,0,-.46f)};
            Handles.DrawSolidRectangleWithOutline(corners,color,Color.clear);
            if(cell.kind==FanhuaCellKind.Spawn||cell.kind==FanhuaCellKind.Exit||cell.kind==FanhuaCellKind.Switch)Handles.Label(center,Labels[(int)cell.kind]);
        }
        if(e.alt)return;
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance))return;
        var hit=ray.GetPoint(distance);var at=Vector2Int.RoundToInt(new Vector2(hit.x,hit.z));if(!bounds.Contains(at)&&dragStart==null)return;
        Handles.Label(new Vector3(at.x,.1f,at.y),$"({at.x},{at.y}) {Labels[brush]}");
        if(dragStart.HasValue&&rectangle)
        {
            var a=dragStart.Value;var min=Vector2Int.Min(a,at);var max=Vector2Int.Max(a,at);
            Handles.color=Color.white;Handles.DrawWireCube(new Vector3((min.x+max.x)*.5f,.1f,(min.y+max.y)*.5f),new Vector3(max.x-min.x+1,.02f,max.y-min.y+1));
        }
        if(e.type==EventType.MouseDown&&e.button==0)
        {
            Undo.IncrementCurrentGroup();strokeGroup=Undo.GetCurrentGroup();Undo.RegisterCompleteObjectUndo(layout,"涂画关卡");dragStart=at;lastCell=at;if(!rectangle)Paint(at,e.shift);e.Use();
        }
        else if(e.type==EventType.MouseDrag&&e.button==0&&dragStart.HasValue)
        {
            if(!rectangle){var from=lastCell??at;int n=Mathf.Max(Mathf.Abs(at.x-from.x),Mathf.Abs(at.y-from.y));for(int i=0;i<=n;i++)Paint(Vector2Int.RoundToInt(Vector2.Lerp(from,at,n==0?0:(float)i/n)),e.shift);lastCell=at;}e.Use();
        }
        else if(e.type==EventType.MouseUp&&e.button==0&&dragStart.HasValue)
        {
            if(rectangle){var min=Vector2Int.Max(bounds.min,Vector2Int.Min(dragStart.Value,at));var max=Vector2Int.Min(bounds.max-Vector2Int.one,Vector2Int.Max(dragStart.Value,at));for(int x=min.x;x<=max.x;x++)for(int z=min.y;z<=max.y;z++)Paint(new Vector2Int(x,z),e.shift);}
            Undo.CollapseUndoOperations(strokeGroup);dragStart=null;lastCell=null;e.Use();Repaint();
        }
        view.Repaint();
    }
    static Color ColorFor(FanhuaCellKind kind)
    {
        if(kind==FanhuaCellKind.Floor)return Color.white;
        if(kind==FanhuaCellKind.PushYellow)return Color.gray;
        if(kind==FanhuaCellKind.Blue)return Color.blue;
        if(kind>=FanhuaCellKind.RedUp&&kind<=FanhuaCellKind.RedRight)return Color.red;
        if(kind==FanhuaCellKind.Flower||kind==FanhuaCellKind.Spawn)return new Color(.6f,.3f,.8f);
        if(kind==FanhuaCellKind.Door||kind==FanhuaCellKind.Exit||kind==FanhuaCellKind.Switch)return Color.green;
        return Color.yellow;
    }
}
