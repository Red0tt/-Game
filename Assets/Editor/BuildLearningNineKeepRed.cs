using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildLearningNineKeepRed
{
    public const string Path="Assets/Level/Learning15/Learning09.unity";
    [MenuItem("Fanhua/Learning 15/Open Level 09")]
    public static void Open()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("请先退出Play模式，再打开第九关。");return;}
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Path);
    }
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Learning 09 · Keep the red");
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
        Floor(-4,5,2,6);
        Solid("Near jumping bank",-3,-1,4,4);
        Solid("High exit bank",4,6,6,6);
        foreach(var cell in floors)Cube($"Floor {cell.x},{cell.y}",new Vector3(cell.x,-.1f,cell.y),new Vector3(1,.2f,1),(cell.x+cell.y)%2==0?paper:paper*.96f);
        var end=Cube("Exit",new Vector3(5,1.1f,7),new Vector3(.7f,.05f,.7f),new Color(.3f,.7f,.45f));Object.DestroyImmediate(end.GetComponent<Collider>());
        var obj=GameObject.CreatePrimitive(PrimitiveType.Capsule);obj.name="Player";obj.transform.SetParent(root.transform);
        obj.transform.position=new Vector3(-1,.7f,5);obj.GetComponent<CapsuleCollider>().height=1.4f;obj.GetComponent<CapsuleCollider>().radius=.32f;obj.AddComponent<Rigidbody>();
        obj.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Player.mat");
        var player=obj.AddComponent<PrototypePlayer>();obj.AddComponent<LearningFiveNavigation>().stage=9;
        var water=obj.AddComponent<PrototypeWaterLevel>();water.switchPosition=new Vector2(99,99);water.returnShore=new Vector2Int(-1,5);water.flowInterval=.12f;
        var so=new SerializedObject(player);so.FindProperty("groundLayers").intValue=1;so.FindProperty("enableFanhuaTest").boolValue=true;
        so.FindProperty("fanhuaAnchor").vector2IntValue=new Vector2Int(0,4);so.FindProperty("initialFanhuaPalette").intValue=1;
        so.FindProperty("fanhuaGridOrigin").vector2IntValue=new Vector2Int(-4,-3);so.FindProperty("fanhuaGridSize").vector2IntValue=new Vector2Int(13,17);
        so.FindProperty("levelExit").objectReferenceValue=end.transform;so.FindProperty("exitGate").objectReferenceValue=null;so.FindProperty("requireAllGatesAtExit").boolValue=false;
        so.FindProperty("teachFanhuaDirections").boolValue=false;so.FindProperty("jumpHeight").floatValue=1.2f;so.FindProperty("sideSpeed").floatValue=4;so.FindProperty("fallLimit").floatValue=-5;
        var yellow=Cube("Yellow support",new Vector3(3,.5f,3),new Vector3(.96f,1,.96f),new Color(.98f,.79f,.3f));
        var rigid=yellow.AddComponent<Rigidbody>();rigid.isKinematic=true;yellow.AddComponent<PrototypePushBox>();
        var source=Cube("Upper blue",new Vector3(2,.5f,9),new Vector3(.96f,1,.96f),new Color(.24f,.49f,.81f)).AddComponent<PrototypeFallingBlock>();
        var sources=so.FindProperty("fallingBlocks");sources.arraySize=1;sources.GetArrayElementAtIndex(0).objectReferenceValue=source;
        var setup=obj.AddComponent<LearningPaperStart>();setup.end=new Vector2Int(2,4);
        water.flowInterval=.25f;
        var array=so.FindProperty("platformSolids");array.arraySize=solids.Count;for(int i=0;i<solids.Count;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));camera.tag="MainCamera";
        camera.GetComponent<Camera>().orthographic=true;camera.GetComponent<Camera>().orthographicSize=5.5f;camera.GetComponent<Camera>().backgroundColor=new Color(.93f,.94f,.9f);camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        var cs=new SerializedObject(camera.GetComponent<PrototypeCamera>());cs.FindProperty("player").objectReferenceValue=player;cs.FindProperty("focus").vector3Value=new Vector3(1,.5f,5.5f);cs.ApplyModifiedPropertiesWithoutUndo();
        var light=new GameObject("Daylight",typeof(Light));light.GetComponent<Light>().type=LightType.Directional;light.transform.rotation=Quaternion.Euler(50,-30,0);RenderSettings.ambientLight=Color.white*.75f;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),Path);AssetDatabase.SaveAssets();Debug.Log("LEARNING09_KEEP_RED_BUILT");
    }
}
