using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildLearningFive
{
    public const string Folder = "Assets/Level/Learning15";
    public static readonly string[] Titles = { "换一个方向", "纸能碰到远处", "路由自己铺", "绕过纸背", "看得见的深处" };
    [MenuItem("Fanhua/Learning 15/Open First Five")]
    public static void Open() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Folder + "/Learning01.unity"); }
    [MenuItem("Fanhua/Learning 15/Rebuild First Five")]
    public static void Rebuild()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }
    public static void Build()
    {
        System.IO.Directory.CreateDirectory(Folder);
        for (int stage = 1; stage <= 5; stage++) Room(stage);
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 1; i <= 5; i++) { string path = $"{Folder}/Learning{i:00}.unity"; scenes.RemoveAll(s => s.path == path); scenes.Add(new EditorBuildSettingsScene(path, true)); }
        EditorBuildSettings.scenes = scenes.ToArray(); AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Folder + "/Learning01.unity");
        Debug.Log("LEARNING_FIVE_BUILT");
    }
    static void Room(int stage)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject($"Learning {stage:00} · {Titles[stage-1]}");
        var solids = new List<BoxCollider>(); var floors = new HashSet<Vector2Int>(); var sources = new List<PrototypeFallingBlock>(); var gates = new List<PrototypePressureGate>();
        var stone = new Color(.63f,.59f,.68f); var paper = new Color(.91f,.87f,.75f);
        GameObject Cube(string name, Vector3 pos, Vector3 scale, Color color)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = name; o.transform.SetParent(root.transform); o.transform.position = pos; o.transform.localScale = scale;
            var material = new Material(Shader.Find("Standard")); material.color = color; o.GetComponent<Renderer>().sharedMaterial = material; return o;
        }
        void Floor(int x0,int x1,int z0,int z1) { for(int x=x0;x<=x1;x++) for(int z=z0;z<=z1;z++) floors.Add(new Vector2Int(x,z)); }
        void Solid(int x0,int x1,int z0,int z1,string name="Stone bank") { solids.Add(Cube(name,new Vector3((x0+x1)*.5f,.5f,(z0+z1)*.5f),new Vector3(x1-x0+1,1,z1-z0+1),stone).GetComponent<BoxCollider>()); }
        var spawn = new Vector2Int(2,4); var exit = new Vector2Int(11,8);
        if(stage==1)
        {
            spawn=new Vector2Int(0,4); exit=new Vector2Int(7,7);
            Floor(-2,2,4,6); Floor(4,8,4,7); Solid(-2,2,3,3); Solid(4,8,3,3);
            // The gap has no grid floor. The high exit row requires returning to grid movement.
        }
        if(stage==2)
        {
            spawn=new Vector2Int(2,5);Floor(-2,12,2,8);for(int x=0;x<=6;x++)floors.Remove(new Vector2Int(x,4));exit=new Vector2Int(11,5);
            var plate=Cube("Recessed yellow contact",new Vector3(4,.025f,4),new Vector3(.75f,.05f,.75f),new Color(.98f,.79f,.3f)); Object.DestroyImmediate(plate.GetComponent<Collider>());
            var door=Cube("Physical paper shutter",new Vector3(8,.5f,5),new Vector3(1,1,30),stone); solids.Add(door.GetComponent<BoxCollider>());
            var gate=door.AddComponent<PrototypePressureGate>(); var g=new SerializedObject(gate);
            g.FindProperty("flowerPlate").objectReferenceValue=plate.transform; g.FindProperty("door").objectReferenceValue=door.GetComponent<BoxCollider>(); g.FindProperty("doorVisual").objectReferenceValue=door.GetComponent<Renderer>();g.ApplyModifiedPropertiesWithoutUndo();gates.Add(gate);
            // Visible linkage is decoration, never an extra completion predicate.
            var wire=Cube("Contact to shutter link",new Vector3(6,.015f,4),new Vector3(4,.025f,.045f),new Color(.98f,.79f,.3f));Object.DestroyImmediate(wire.GetComponent<Collider>());
            Solid(-2,-1,1,1,"Safe 2D landing");
        }
        if(stage==3)
        {
            spawn=new Vector2Int(2,4); Floor(-4,2,3,8); Floor(2,9,3,4); Floor(10,12,5,8);
            Solid(-3,-1,4,4,"Left bridge abutment"); Solid(10,12,4,4,"Far bridge abutment");
        }
        if(stage==4)
        {
            spawn=new Vector2Int(2,5);exit=new Vector2Int(10,10);
            Floor(-4,2,3,8); Floor(2,7,3,6); Floor(8,11,7,10);
            Solid(-3,-1,4,4,"Low abutment"); Solid(8,11,6,6,"Raised abutment");
        }
        if(stage==5)
        {
            spawn=new Vector2Int(1,8);exit=new Vector2Int(5,6);
            Floor(-2,2,8,9);Solid(-2,1,7,7,"Observation ledge");Solid(2,2,-2,7,"Left shaft wall");Solid(3,5,-2,-2,"Basin bottom");Solid(6,6,-2,10,"Right shaft wall");Solid(4,4,3,10,"Submerged divider");Solid(5,5,8,10,"Chamber roof");
            for(int x=3;x<=5;x++) for(int z=-1;z<=(x==4?2:7);z++)
            {
                var block=Cube("Blue interior",new Vector3(x,.5f,z),new Vector3(.96f,1,.96f),new Color(.24f,.49f,.81f)).AddComponent<PrototypeFallingBlock>();block.EnterableBlue=true;sources.Add(block);
            }
        }
        foreach(var cell in floors) Cube($"Floor {cell.x},{cell.y}",new Vector3(cell.x,-.1f,cell.y),new Vector3(1,.2f,1),(cell.x+cell.y)%2==0?paper:paper*.96f);
        var end=Cube("Exit · arrival only",new Vector3(exit.x,stage==5?1.1f:.025f,exit.y),new Vector3(.7f,.05f,.7f),new Color(.3f,.7f,.45f));Object.DestroyImmediate(end.GetComponent<Collider>());
        var avatar=GameObject.CreatePrimitive(PrimitiveType.Capsule);avatar.name="Player";avatar.transform.SetParent(root.transform);avatar.transform.position=new Vector3(spawn.x,.7f,spawn.y);
        avatar.GetComponent<CapsuleCollider>().height=1.4f;avatar.GetComponent<CapsuleCollider>().radius=.32f;avatar.AddComponent<Rigidbody>();
        avatar.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Player.mat");
        var player=avatar.AddComponent<PrototypePlayer>();var nav=avatar.AddComponent<LearningFiveNavigation>();nav.stage=stage;
        if(stage>=2){var water=avatar.AddComponent<PrototypeWaterLevel>();water.switchPosition=new Vector2(99,99);water.returnShore=stage==5?spawn:new Vector2Int(-2,6);water.flowInterval=.12f;}
        var so=new SerializedObject(player);
        so.FindProperty("groundLayers").intValue=1;so.FindProperty("enableFanhuaTest").boolValue=stage>=2&&stage<=4;
        so.FindProperty("fanhuaAnchor").vector2IntValue=new Vector2Int(0,4);so.FindProperty("initialFanhuaPalette").intValue=0;
        so.FindProperty("fanhuaGridOrigin").vector2IntValue=new Vector2Int(-5,-4);so.FindProperty("fanhuaGridSize").vector2IntValue=new Vector2Int(21,21);
        so.FindProperty("levelExit").objectReferenceValue=end.transform;so.FindProperty("requireAllGatesAtExit").boolValue=false;so.FindProperty("exitGate").objectReferenceValue=null;
        so.FindProperty("teachFanhuaDirections").boolValue=false;so.FindProperty("jumpHeight").floatValue=1.2f;so.FindProperty("sideSpeed").floatValue=4;
        so.FindProperty("fallLimit").floatValue=-5;
        var a=so.FindProperty("platformSolids");a.arraySize=solids.Count;for(int i=0;i<solids.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];
        a=so.FindProperty("fallingBlocks");a.arraySize=sources.Count;for(int i=0;i<sources.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=sources[i];
        a=so.FindProperty("gates");a.arraySize=gates.Count;for(int i=0;i<gates.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=gates[i];so.ApplyModifiedPropertiesWithoutUndo();
        var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));cam.tag="MainCamera";cam.GetComponent<Camera>().orthographic=true;cam.GetComponent<Camera>().orthographicSize=8;cam.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;cam.GetComponent<Camera>().backgroundColor=new Color(.93f,.94f,.9f);
        so=new SerializedObject(cam.GetComponent<PrototypeCamera>());so.FindProperty("player").objectReferenceValue=player;so.FindProperty("focus").vector3Value=new Vector3(stage==5?2:4,.5f,stage==5?4:5);so.ApplyModifiedPropertiesWithoutUndo();
        var light=new GameObject("Daylight",typeof(Light));light.GetComponent<Light>().type=LightType.Directional;light.transform.rotation=Quaternion.Euler(50,-30,0);RenderSettings.ambientLight=Color.white*.75f;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),$"{Folder}/Learning{stage:00}.unity");
    }
}
