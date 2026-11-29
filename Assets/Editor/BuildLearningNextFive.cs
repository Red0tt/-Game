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
    [System.Serializable] public class ChallengeFile { public ChallengeRoom[] rooms; }
    [System.Serializable] public class ChallengeRoom { public int stage;public int[] spawn,exit;public RectData[] solids,floors; }
    [System.Serializable] public class RectData { public int x0,x1,z0,z1;public string name; }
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
        {
            // Room 06 keeps pillar faces on half-integer grid boundaries.
            // Its longer middle span provides head clearance without a fractional cut.
            // Other rooms retain their existing authored clearance.
            bool upper=name.ToLowerInvariant().Contains("upper comb");float cut=upper&&stage!=6?.75f:0;
            solids.Add(Cube(name,new Vector3((x0+x1)*.5f,.5f,(z0+z1)*.5f+cut*.5f),new Vector3(x1-x0+1,1,z1-z0+1-cut),stone).GetComponent<BoxCollider>());
        }
        var spawn=new Vector2Int(2,4);var exit=new Vector2Int(6,7);var anchor=new Vector2Int(0,4);int palette=0;bool flower=true;Vector2Int? preparedEnd=null;
        var extraAnchors=new Vector2Int[0];var extraEnds=new Vector2Int[0];
        if(stage==6||stage==8||stage==10)
        {
            var config=JsonUtility.FromJson<ChallengeFile>(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath,"../Design/Learning15/Revision2/ShapeChallenges.json")));
            var room=System.Array.Find(config.rooms,r=>r.stage==stage);
            spawn=new Vector2Int(room.spawn[0],room.spawn[1]);exit=new Vector2Int(room.exit[0],room.exit[1]);
            foreach(var r in room.floors)Floor(r.x0,r.x1,r.z0,r.z1);
            foreach(var r in room.solids)Solid(r.x0,r.x1,r.z0,r.z1,r.name);
        }
        if(stage==7)
        {
            spawn=new Vector2Int(0,2);exit=new Vector2Int(12,2);anchor=new Vector2Int(3,6);palette=2;preparedEnd=new Vector2Int(3,2);
            extraAnchors=new[]{new Vector2Int(8,6)};extraEnds=new[]{new Vector2Int(8,2)};
            Floor(-3,11,0,3);
            Solid(-2,1,1,1,"Left tunnel floor");Solid(5,6,1,1,"Middle resting sill");Solid(10,14,1,1,"Far tunnel floor");
            Solid(2,4,0,0,"First recessed sill");Solid(7,9,0,0,"Second recessed sill");
            Solid(-2,2,4,4,"First low tunnel roof");Solid(5,7,4,4,"Middle low tunnel roof");Solid(10,14,4,4,"Far low tunnel roof");
            Solid(3,4,10,10,"First paper cap");Solid(8,9,10,10,"Second paper cap");
        }
        if(stage==9)
        {
            spawn=new Vector2Int(2,4);exit=new Vector2Int(9,7);anchor=new Vector2Int(0,4);
            Floor(-2,2,3,5);Floor(2,5,3,5);Floor(7,10,5,7);
            Solid(-2,2,2,2,"First stepping bank");Solid(4,4,2,2,"Stone catch");Solid(7,10,4,4,"Raised exit bank");Solid(5,6,6,18,"Low transfer ceiling");
        }
        foreach(var cell in floors)Cube($"Floor {cell.x},{cell.y}",new Vector3(cell.x,-.1f,cell.y),new Vector3(1,.2f,1),(cell.x+cell.y)%2==0?paper:paper*.96f);
        var end=Cube("Exit · arrival only",new Vector3(exit.x,1.1f,exit.y),new Vector3(.7f,.05f,.7f),new Color(.3f,.7f,.45f));Object.DestroyImmediate(end.GetComponent<Collider>());
        var obj=GameObject.CreatePrimitive(PrimitiveType.Capsule);obj.name="Player";obj.transform.SetParent(root.transform);obj.transform.position=new Vector3(spawn.x,.7f,spawn.y);obj.GetComponent<CapsuleCollider>().height=1.4f;obj.GetComponent<CapsuleCollider>().radius=.32f;obj.AddComponent<Rigidbody>();obj.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Player.mat");
        var player=obj.AddComponent<PrototypePlayer>();obj.AddComponent<LearningFiveNavigation>().stage=stage;
        var water=obj.AddComponent<PrototypeWaterLevel>();water.switchPosition=new Vector2(99,99);water.returnShore=spawn;water.flowInterval=.12f;
        var so=new SerializedObject(player);so.FindProperty("groundLayers").intValue=1;so.FindProperty("enableFanhuaTest").boolValue=flower;so.FindProperty("fanhuaAnchor").vector2IntValue=anchor;so.FindProperty("initialFanhuaPalette").intValue=palette;
        var anchors=so.FindProperty("additionalFanhuaAnchors");anchors.arraySize=extraAnchors.Length;for(int i=0;i<extraAnchors.Length;i++)anchors.GetArrayElementAtIndex(i).vector2IntValue=extraAnchors[i];
        so.FindProperty("fanhuaGridOrigin").vector2IntValue=new Vector2Int(-10,-4);so.FindProperty("fanhuaGridSize").vector2IntValue=new Vector2Int(27,23);
        so.FindProperty("levelExit").objectReferenceValue=end.transform;so.FindProperty("requireAllGatesAtExit").boolValue=false;so.FindProperty("exitGate").objectReferenceValue=null;so.FindProperty("teachFanhuaDirections").boolValue=false;so.FindProperty("jumpHeight").floatValue=1.2f;so.FindProperty("sideSpeed").floatValue=4;so.FindProperty("fallLimit").floatValue=-5;
        var a=so.FindProperty("platformSolids");a.arraySize=solids.Count;for(int i=0;i<solids.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];a=so.FindProperty("fallingBlocks");a.arraySize=sources.Count;for(int i=0;i<sources.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=sources[i];so.ApplyModifiedPropertiesWithoutUndo();
        if(preparedEnd.HasValue){var setup=obj.AddComponent<LearningPaperStart>();setup.end=preparedEnd.Value;setup.additionalEnds=extraEnds;}
        var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));cam.tag="MainCamera";cam.GetComponent<Camera>().orthographic=true;cam.GetComponent<Camera>().orthographicSize=9;cam.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;cam.GetComponent<Camera>().backgroundColor=new Color(.93f,.94f,.9f);
        so=new SerializedObject(cam.GetComponent<PrototypeCamera>());so.FindProperty("player").objectReferenceValue=player;so.FindProperty("focus").vector3Value=new Vector3(stage==8?-2:stage==7?5:4,.5f,6);so.ApplyModifiedPropertiesWithoutUndo();
        var light=new GameObject("Daylight",typeof(Light));light.GetComponent<Light>().type=LightType.Directional;light.transform.rotation=Quaternion.Euler(50,-30,0);RenderSettings.ambientLight=Color.white*.75f;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),$"{Folder}/Learning{stage:00}.unity");
    }
}
