using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// New rooms only: never rewrites Learning01-05 or the historical campaign.
public static class BuildLearningNextFive
{
    public const string Folder="Assets/Level/Learning15";
    [MenuItem("Fanhua/Learning 15/Open Levels 06-10")]
    public static void Open()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("请先退出Play模式，再打开关卡场景。");return;}
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Folder+"/Learning06.unity");
    }
    [MenuItem("Fanhua/Learning 15/Rebuild Levels 06-10")]
    public static void Rebuild(){if(!EditorApplication.isPlaying&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Build();}
    public static void Build()
    {
        System.IO.Directory.CreateDirectory(Folder);
        for(int stage=6;stage<=10;stage++)Room(stage);
        RegisterScenes();AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(Folder+"/Learning06.unity");Debug.Log("LEARNING_NEXT_FIVE_BUILT");
    }
    public static void RegisterScenes()
    {
        var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s=>s.path.StartsWith(Folder+"/Learning"));
        for(int i=1;i<=10;i++){string path=$"{Folder}/Learning{i:00}.unity";if(System.IO.File.Exists(path))scenes.Add(new EditorBuildSettingsScene(path,true));}
        EditorBuildSettings.scenes=scenes.ToArray();
    }
    static void Room(int stage)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject($"Learning {stage:00}");var solids=new List<BoxCollider>();var floors=new HashSet<Vector2Int>();var sources=new List<PrototypeFallingBlock>();
        var stone=new Color(.63f,.59f,.68f);var paper=new Color(.91f,.87f,.75f);
        var materials=new Dictionary<Color,Material>();
        GameObject Cube(string name,Vector3 pos,Vector3 size,Color color)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(root.transform);obj.transform.position=pos;obj.transform.localScale=size;
            if(!materials.TryGetValue(color,out var mat)){mat=new Material(Shader.Find("Standard"));mat.color=color;materials.Add(color,mat);}obj.GetComponent<Renderer>().sharedMaterial=mat;return obj;
        }
        void Floor(int x0,int x1,int z0,int z1){for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)floors.Add(new Vector2Int(x,z));}
        void Solid(int x0,int x1,int z0,int z1,string name="Stone bank")
        {solids.Add(Cube(name,new Vector3((x0+x1)*.5f,.5f,(z0+z1)*.5f),new Vector3(x1-x0+1,1,z1-z0+1),stone).GetComponent<BoxCollider>());}
        void Blue(int x,int z,string name="Blue interior")
        {sources.Add(Cube(name,new Vector3(x,.5f,z),new Vector3(.96f,1,.96f),new Color(.24f,.49f,.81f)).AddComponent<PrototypeFallingBlock>());}
        var spawn=new Vector2Int(1,8);var exit=new Vector2Int(5,7);var anchor=new Vector2Int(0,4);int palette=0;bool flower=false;Vector2Int? preparedEnd=null;
        if(stage==6)
        {
            Floor(-2,2,8,9);Solid(-2,1,7,7,"Observation ledge");Solid(2,2,0,7,"Left shaft wall");Solid(3,5,0,0,"Basin bottom");Solid(6,6,0,13,"Right shaft wall");Solid(4,4,3,13,"Submerged divider");Solid(5,5,12,13,"Chamber roof");
            for(int z=1;z<=7;z++)Blue(3,z);for(int z=1;z<=2;z++)Blue(4,z);for(int z=1;z<=5;z++)Blue(5,z);
            Blue(5,9,"Blue stacking drop");Blue(5,10,"Blue stacking drop");
        }
        if(stage==7)
        {
            spawn=new Vector2Int(0,2);exit=new Vector2Int(7,2);anchor=new Vector2Int(3,6);palette=2;flower=true;preparedEnd=new Vector2Int(3,2);
            Floor(-3,5,0,3);Floor(5,6,2,3);
            Solid(-2,1,1,1,"Left tunnel floor");Solid(5,9,1,1,"Far tunnel floor");Solid(2,4,0,0,"Recessed sill");
            Solid(-2,2,4,4,"Low tunnel roof");Solid(5,9,4,4,"Low tunnel roof");Solid(3,4,10,10,"Paper chamber cap");
        }
        if(stage==8)
        {
            spawn=new Vector2Int(2,4);exit=new Vector2Int(6,8);flower=true;
            Floor(-4,2,3,7);Floor(2,7,3,4);Solid(-3,-1,4,4,"Paper abutment");
            Blue(6,8,"Blue stacking drop");Blue(6,9,"Blue stacking drop");Blue(6,10,"Blue stacking drop");
        }
        if(stage==9)
        {
            spawn=new Vector2Int(0,3);exit=new Vector2Int(9,7);
            Floor(-2,2,3,7);Floor(2,4,7,7);Floor(7,10,5,7);
            Solid(-2,2,2,2,"First stepping bank");Solid(4,4,2,2,"Stone catch");Solid(7,10,4,4,"Raised exit bank");Solid(5,6,6,12,"Low transfer ceiling");
            Blue(3,7,"Pushable reaction source");Cube("Red reaction cell",new Vector3(4,.5f,5),Vector3.one,new Color(.79f,.27f,.33f)).AddComponent<Unit02FireTile>();
        }
        if(stage==10)
        {
            spawn=new Vector2Int(-2,5);exit=new Vector2Int(5,6);flower=true;palette=1;preparedEnd=new Vector2Int(2,4);
            Floor(-4,-1,5,6);Floor(3,6,5,7);
            Solid(-4,-1,4,4,"Observation bank");Solid(3,6,4,4,"Far bank");Solid(0,2,1,1,"Blue catch basin");Solid(-4,6,7,7,"Low passage roof");
        }
        foreach(var cell in floors)Cube($"Floor {cell.x},{cell.y}",new Vector3(cell.x,-.1f,cell.y),new Vector3(1,.2f,1),(cell.x+cell.y)%2==0?paper:paper*.96f);
        var end=Cube("Exit · arrival only",new Vector3(exit.x,1.1f,exit.y),new Vector3(.7f,.05f,.7f),new Color(.3f,.7f,.45f));Object.DestroyImmediate(end.GetComponent<Collider>());
        var obj=GameObject.CreatePrimitive(PrimitiveType.Capsule);obj.name="Player";obj.transform.SetParent(root.transform);obj.transform.position=new Vector3(spawn.x,.7f,spawn.y);obj.GetComponent<CapsuleCollider>().height=1.4f;obj.GetComponent<CapsuleCollider>().radius=.32f;obj.AddComponent<Rigidbody>();obj.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Player.mat");
        var player=obj.AddComponent<PrototypePlayer>();obj.AddComponent<LearningFiveNavigation>().stage=stage;
        var water=obj.AddComponent<PrototypeWaterLevel>();water.switchPosition=new Vector2(99,99);water.returnShore=spawn;water.flowInterval=.12f;
        var so=new SerializedObject(player);so.FindProperty("groundLayers").intValue=1;so.FindProperty("enableFanhuaTest").boolValue=flower;so.FindProperty("fanhuaAnchor").vector2IntValue=anchor;so.FindProperty("initialFanhuaPalette").intValue=palette;
        so.FindProperty("fanhuaGridOrigin").vector2IntValue=new Vector2Int(-6,-4);so.FindProperty("fanhuaGridSize").vector2IntValue=new Vector2Int(23,23);
        so.FindProperty("levelExit").objectReferenceValue=end.transform;so.FindProperty("requireAllGatesAtExit").boolValue=false;so.FindProperty("exitGate").objectReferenceValue=null;so.FindProperty("teachFanhuaDirections").boolValue=false;so.FindProperty("jumpHeight").floatValue=1.2f;so.FindProperty("sideSpeed").floatValue=4;so.FindProperty("fallLimit").floatValue=-5;
        var a=so.FindProperty("platformSolids");a.arraySize=solids.Count;for(int i=0;i<solids.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];a=so.FindProperty("fallingBlocks");a.arraySize=sources.Count;for(int i=0;i<sources.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=sources[i];so.ApplyModifiedPropertiesWithoutUndo();
        if(preparedEnd.HasValue)obj.AddComponent<LearningPaperStart>().end=preparedEnd.Value;
        var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));cam.tag="MainCamera";cam.GetComponent<Camera>().orthographic=true;cam.GetComponent<Camera>().orthographicSize=stage==6?9:8;cam.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;cam.GetComponent<Camera>().backgroundColor=new Color(.93f,.94f,.9f);
        so=new SerializedObject(cam.GetComponent<PrototypeCamera>());so.FindProperty("player").objectReferenceValue=player;so.FindProperty("focus").vector3Value=new Vector3(stage==10?1:stage==6?2:4,.5f,stage==6?6:stage==7?4:5);so.ApplyModifiedPropertiesWithoutUndo();
        var light=new GameObject("Daylight",typeof(Light));light.GetComponent<Light>().type=LightType.Directional;light.transform.rotation=Quaternion.Euler(50,-30,0);RenderSettings.ambientLight=Color.white*.75f;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),$"{Folder}/Learning{stage:00}.unity");
    }
}
