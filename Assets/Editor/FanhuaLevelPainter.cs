using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class FanhuaLevelPainter : EditorWindow
{
    static readonly string[] Labels={"地板","固定黄块","蓝块","红刺↑","红刺↓","红刺←","红刺→","可推灰箱","翻花基部","开关","门","出口","出生点","擦除"};
    FanhuaLevelLayout layout;int brush;bool painting=true,rectangle,addFloor;Vector2 scroll;Vector2Int? dragStart,lastCell;int strokeGroup;
    [MenuItem("Fanhua/关卡画板")]
    public static void Open()
    {
        // Keep the palette visible when the user clicks the Scene view.
        foreach(var old in Resources.FindObjectsOfTypeAll<FanhuaLevelPainter>())old.Close();
        var window=CreateInstance<FanhuaLevelPainter>();window.titleContent=new GUIContent("翻花关卡画板");
        window.minSize=new Vector2(340,520);window.ShowUtility();
    }
    void OnEnable(){SceneView.duringSceneGui+=SceneGUI;Undo.undoRedoPerformed+=Refresh;FindLayout();}
    void OnFocus(){FindLayout();}
    void OnDisable(){SceneView.duringSceneGui-=SceneGUI;Undo.undoRedoPerformed-=Refresh;}
    void Refresh(){Repaint();SceneView.RepaintAll();}
    void FindLayout(){if(layout==null)layout=FindObjectOfType<FanhuaLevelLayout>();}
    int campaignIndex;
    bool CampaignScene => System.Array.IndexOf(CampaignFlow.Paths, UnityEngine.SceneManagement.SceneManager.GetActiveScene().path)>0;
    void CampaignControls()
    {
        EditorGUILayout.LabelField("StartMenu 第一页 · 原场景编辑",EditorStyles.boldLabel);
        var names=new string[CampaignFlow.Paths.Length-1];
        for(int i=0;i<names.Length;i++)names[i]=System.IO.Path.GetFileNameWithoutExtension(CampaignFlow.Paths[i+1]);
        campaignIndex=EditorGUILayout.Popup("主线关卡",campaignIndex,names);
        if(GUILayout.Button("加载选中主线关卡"))
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(CampaignFlow.Paths[campaignIndex+1],OpenSceneMode.Single);
                layout=null;FindLayout();painting=false;
            }
        }
        if(!CampaignScene)return;
        EditorGUILayout.HelpBox("此关卡以原场景对象为数据源。选择物体后在下方或 Inspector 修改位置、机关引用、出生位置和通关参数；保存不会重新生成布局。新增机关时需同步玩家组件中的引用。",MessageType.Info);
        if(GUILayout.Button("保存当前主线关卡"))EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        if(GUILayout.Button("保存并从 StartMenu 第一页测试"))
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(CampaignFlow.Paths[0],OpenSceneMode.Single);
                EditorApplication.isPlaying=true;
            }
        }
        var selected=Selection.activeGameObject;
        if(selected!=null&&selected.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene())
        {
            EditorGUILayout.LabelField("选中对象："+selected.name,EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("在 Scene 中移动对象；点击下方按钮查看并修改全部组件参数。",MessageType.None);
            if(GUILayout.Button("在 Inspector 编辑选中对象"))EditorApplication.ExecuteMenuItem("Window/General/Inspector");
        }
    }
    void OnGUI()
    {
        scroll=EditorGUILayout.BeginScrollView(scroll);EditorGUILayout.LabelField("选材料 → Scene彩色预览 → 应用后生成物体",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("编辑模式中使用。左键涂画，Shift+左键擦除，Ctrl/Cmd+Z撤回。1格=1单位；地板和材料分为两层，擦地板请选“地板”并按Shift。画板改动以“应用”为准，直接移动生成物体会在下次应用时被替换。",MessageType.Info);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlaying))
        {
            CampaignControls();
            if(CampaignScene){EditorGUILayout.EndScrollView();return;}
            layout=(FanhuaLevelLayout)EditorGUILayout.ObjectField("关卡布局",layout,typeof(FanhuaLevelLayout),true);
            if(layout==null)
            {
                if(GUILayout.Button("寻找当前关卡布局"))FindLayout();
                if(GUILayout.Button("新建空白关卡"))NewRoom();EditorGUILayout.EndScrollView();return;
            }
            var so=new SerializedObject(layout);so.Update();EditorGUILayout.PropertyField(so.FindProperty("origin"),new GUIContent("地图左下格"));EditorGUILayout.PropertyField(so.FindProperty("size"),new GUIContent("地图格数"));EditorGUILayout.PropertyField(so.FindProperty("fallInterval"),new GUIContent("下落一格的秒数"));
            EditorGUILayout.PropertyField(so.FindProperty("palette"),new GUIContent("翻花初始配色 0=A"));EditorGUILayout.PropertyField(so.FindProperty("requireOneStoneAndOnePaper"),new GUIContent("两个开关需一灰一黄纸"));so.ApplyModifiedProperties();
            painting=EditorGUILayout.ToggleLeft("开启Scene画笔（关闭后可正常选物体）",painting);rectangle=EditorGUILayout.ToggleLeft("拖矩形填充",rectangle);addFloor=EditorGUILayout.ToggleLeft("放材料时同时补地板",addFloor);
            int next=GUILayout.SelectionGrid(brush,Labels,3,GUILayout.MinHeight(150));if(next!=brush){brush=next;SceneView.RepaintAll();}
            if(brush==(int)FanhuaCellKind.Flower)EditorGUILayout.HelpBox("翻花占2×2，放置点是左下格。首朵为主翻花；在旁边留出拉伸站位与地板。",MessageType.None);
            if(brush==(int)FanhuaCellKind.Door||brush==(int)FanhuaCellKind.Switch)EditorGUILayout.HelpBox("当前支持一组门：两个开关控制所有门格。长门直接拖矩形。配对规则可在上面切换。",MessageType.None);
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
    void SceneGUI(SceneView view)
    {
        if(layout==null||EditorApplication.isPlaying||!painting)return;
        var bounds=new RectInt(layout.origin,layout.size);var e=Event.current;
        for(int x=bounds.xMin;x<=bounds.xMax;x++){Handles.color=new Color(.2f,.3f,.4f,.2f);Handles.DrawLine(new Vector3(x-.5f,.02f,bounds.yMin-.5f),new Vector3(x-.5f,.02f,bounds.yMax-.5f));}
        for(int z=bounds.yMin;z<=bounds.yMax;z++){Handles.color=new Color(.2f,.3f,.4f,.2f);Handles.DrawLine(new Vector3(bounds.xMin-.5f,.02f,z-.5f),new Vector3(bounds.xMax-.5f,.02f,z-.5f));}
        foreach(var cell in layout.cells)
        {
            var center=new Vector3(cell.position.x,.06f,cell.position.y);var color=ColorFor(cell.kind);color.a=cell.kind==FanhuaCellKind.Floor?.12f:.65f;
            var corners=new[]{center+new Vector3(-.46f,0,-.46f),center+new Vector3(-.46f,0,.46f),center+new Vector3(.46f,0,.46f),center+new Vector3(.46f,0,-.46f)};
            Handles.DrawSolidRectangleWithOutline(corners,color,Color.clear);
            if(cell.kind==FanhuaCellKind.Spawn||cell.kind==FanhuaCellKind.Exit||cell.kind==FanhuaCellKind.Flower||cell.kind==FanhuaCellKind.Switch)Handles.Label(center,Labels[(int)cell.kind]);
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
