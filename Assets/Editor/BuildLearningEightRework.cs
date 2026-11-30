using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildLearningEightRework
{
    public const string Path="Assets/Level/Learning15/Learning08.unity";
    [MenuItem("Fanhua/Learning 15/Open Level 08")]
    public static void Open()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("请先退出Play模式，再打开第八关。");return;}
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Path);
    }
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Learning 08 · Borrow the route");
        var solids=new List<BoxCollider>();var floors=new HashSet<Vector2Int>();
        var stone=new Color(.63f,.59f,.68f);var paper=new Color(.91f,.87f,.75f);
        var materials=new Dictionary<Color,Material>();
        GameObject Cube(string name,Vector3 pos,Vector3 size,Color color)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(root.transform);
            obj.transform.position=pos;obj.transform.localScale=size;
            if(!materials.TryGetValue(color,out var mat)){mat=new Material(Shader.Find("Standard"));mat.color=color;materials.Add(color,mat);}
            obj.GetComponent<Renderer>().sharedMaterial=mat;return obj;
        }
        void Floor(int x0,int x1,int z0,int z1)
        {for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)floors.Add(new Vector2Int(x,z));}
        void Solid(string name,int x0,int x1,int z0,int z1)
        {solids.Add(Cube(name,new Vector3((x0+x1)*.5f,.5f,(z0+z1)*.5f),new Vector3(x1-x0+1,1,z1-z0+1),stone).GetComponent<BoxCollider>());}
        Floor(-4,2,2,6);Floor(3,4,2,4);Floor(5,5,3,4);
        // The missing row 5 separates the initial pull runway from the upper workshop.
        Floor(4,5,6,8);Floor(6,6,5,8);
        Floor(7,10,5,5);Floor(8,11,3,6);
        Solid("Near abutment",-3,-1,4,4);
        Solid("Low passage roof",7,7,6,18);
        Solid("Exit landing",11,12,6,6);
        foreach(var cell in floors)Cube($"Floor {cell.x},{cell.y}",new Vector3(cell.x,-.1f,cell.y),new Vector3(1,.2f,1),(cell.x+cell.y)%2==0?paper:paper*.96f);
        var end=Cube("Exit",new Vector3(11,1.1f,7),new Vector3(.7f,.05f,.7f),new Color(.3f,.7f,.45f));Object.DestroyImmediate(end.GetComponent<Collider>());
        var obj=GameObject.CreatePrimitive(PrimitiveType.Capsule);obj.name="Player";obj.transform.SetParent(root.transform);
        obj.transform.position=new Vector3(2,.7f,4);obj.GetComponent<CapsuleCollider>().height=1.4f;obj.GetComponent<CapsuleCollider>().radius=.32f;obj.AddComponent<Rigidbody>();
        obj.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Player.mat");
        var player=obj.AddComponent<PrototypePlayer>();obj.AddComponent<LearningFiveNavigation>().stage=8;
        var water=obj.AddComponent<PrototypeWaterLevel>();water.switchPosition=new Vector2(99,99);water.returnShore=new Vector2Int(-1,5);water.flowInterval=.12f;
        var so=new SerializedObject(player);so.FindProperty("groundLayers").intValue=1;so.FindProperty("enableFanhuaTest").boolValue=true;
        so.FindProperty("fanhuaAnchor").vector2IntValue=new Vector2Int(0,4);so.FindProperty("initialFanhuaPalette").intValue=0;
        so.FindProperty("fanhuaGridOrigin").vector2IntValue=new Vector2Int(-4,-2);so.FindProperty("fanhuaGridSize").vector2IntValue=new Vector2Int(18,22);
        so.FindProperty("levelExit").objectReferenceValue=end.transform;so.FindProperty("exitGate").objectReferenceValue=null;so.FindProperty("requireAllGatesAtExit").boolValue=false;
        so.FindProperty("teachFanhuaDirections").boolValue=false;so.FindProperty("jumpHeight").floatValue=1.2f;so.FindProperty("sideSpeed").floatValue=4;so.FindProperty("fallLimit").floatValue=-5;
        var array=so.FindProperty("platformSolids");array.arraySize=solids.Count;for(int i=0;i<solids.Count;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));camera.tag="MainCamera";
        camera.GetComponent<Camera>().orthographic=true;camera.GetComponent<Camera>().orthographicSize=6.5f;camera.GetComponent<Camera>().backgroundColor=new Color(.93f,.94f,.9f);camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        var cs=new SerializedObject(camera.GetComponent<PrototypeCamera>());cs.FindProperty("player").objectReferenceValue=player;cs.FindProperty("focus").vector3Value=new Vector3(4,.5f,5);cs.ApplyModifiedPropertiesWithoutUndo();
        var light=new GameObject("Daylight",typeof(Light));light.GetComponent<Light>().type=LightType.Directional;light.transform.rotation=Quaternion.Euler(50,-30,0);RenderSettings.ambientLight=Color.white*.75f;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),Path);AssetDatabase.SaveAssets();Debug.Log("LEARNING08_REWORK_BUILT");
    }
}
