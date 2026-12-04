using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildFanhuaExploration
{
    const string Folder="Assets/Level/Exploration";
    [MenuItem("Fanhua/Exploration/Build Six Room Petal")]
    public static void Build()
    {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        System.IO.Directory.CreateDirectory(Folder);
        for(int i=0;i<6;i++) BuildRoom(i);
        var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for(int i=0;i<6;i++)
        {
            string path=Folder+"/Petal01_"+(char)('A'+i)+".unity";
            scenes.RemoveAll(s=>s.path==path); scenes.Add(new EditorBuildSettingsScene(path,true));
        }
        EditorBuildSettings.scenes=scenes.ToArray(); AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Level/try/FanhuaWorldMap.unity");
        ValidateFanhuaExploration.Validate();
        Debug.Log("EXPLORATION_BUILT: six rooms, key, lock, shortcut and checkpoints");
    }
    static Vector3 P(float x,float z) => new Vector3(x,.7f,z);
    static FanhuaExplorationRoom.Exit E(float x,float z,string target,float sx,float sz,string label,bool locked=false,bool shortcut=false)
        => new FanhuaExplorationRoom.Exit{position=P(x,z),target="Petal01_"+target,spawn=P(sx,sz),label=label,locked=locked,shortcut=shortcut};
    static void BuildRoom(int index)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Petal room"); var solids=new List<BoxCollider>();
        GameObject Cube(string name,Vector3 pos,Vector3 size,Color color,bool solid=true)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(root.transform);
            obj.transform.position=pos;obj.transform.localScale=size;
            var material=new Material(Shader.Find("Standard")){color=color};
            // Persist generated materials so saved scenes retain their colors.
            string matPath=Folder+"/"+name.Replace(" ","_")+"_"+index+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(existing==null) { AssetDatabase.CreateAsset(material,matPath);existing=material; }
            else Object.DestroyImmediate(material);
            obj.GetComponent<Renderer>().sharedMaterial=existing;
            if(solid) solids.Add(obj.GetComponent<BoxCollider>()); else Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }
        Cube("Paper floor",new Vector3(0,-.15f,0),new Vector3(11,.3f,11),new Color(.85f,.9f,.83f));
        solids.Clear(); // Ground supports grid movement; only raised obstacles enter the 2D projection.
        var actor=GameObject.CreatePrimitive(PrimitiveType.Capsule);actor.name="Player";actor.transform.SetParent(root.transform);actor.transform.position=P(0,0);
        actor.GetComponent<CapsuleCollider>().height=1.4f;actor.GetComponent<CapsuleCollider>().radius=.32f;
        var player=actor.AddComponent<PrototypePlayer>();actor.AddComponent<FanhuaReturnToMap>();
        var room=root.AddComponent<FanhuaExplorationRoom>();room.player=player;room.roomId="Petal01_"+(char)('A'+index);
        room.title=new[]{"A · 纸岸入口","B · 花纹中庭","C · 翻花回廊","D · 藏钥花台","E · 花锁内庭","F · 盛放庭院"}[index];
        switch(index)
        {
            case 0: room.exits=new[]{E(5,0,"B",-4,0,"中庭 →")};break;
            case 1: room.exits=new[]{E(-5,0,"A",4,0,"← 纸岸"),E(0,5,"C",0,-4,"↑ 主路 · 寻找花钥"),E(0,-5,"E",0,4,"↓ 花锁门",true),E(5,0,"D",0,-4,"近路 →",false,true)};
                room.lockVisual=Cube("Flower lock",new Vector3(0,1,-5),new Vector3(1.4f,2,.2f),new Color(.7f,.45f,.65f),false);break;
            case 2: room.exits=new[]{E(0,-5,"B",0,4,"↓ 中庭"),E(5,0,"D",-4,0,"藏钥花台 →")};break;
            case 3: room.exits=new[]{E(-5,0,"C",4,0,"← 回廊"),E(0,-5,"B",4,0,"↓ 开启回中庭近路",false,true)};
                room.keyVisual=Cube("Flower key",new Vector3(2,.35f,2),new Vector3(.65f,.7f,.65f),Color.yellow,false).transform;break;
            case 4: room.exits=new[]{E(0,5,"B",0,-4,"↑ 中庭"),E(5,0,"F",-4,0,"盛放庭院 →")};break;
            case 5: room.exits=new[]{E(-5,0,"E",4,0,"← 内庭")};
                room.finishVisual=Cube("Petal bloom",new Vector3(4,.15f,0),new Vector3(.8f,.3f,.8f),new Color(1,.6f,.7f),false).transform;break;
        }
        foreach(var e in room.exits) Cube("Exit "+e.target,e.position-new Vector3(0,.65f,0),new Vector3(.9f,.1f,.9f),e.locked?new Color(.7f,.45f,.65f):new Color(.4f,.75f,.7f),false);
        if(index==1)
        {
            Cube("North main route",new Vector3(0,.015f,2.5f),new Vector3(.45f,.03f,4),new Color(.3f,.75f,.65f),false);
            Cube("Arrival route",new Vector3(-2,.015f,0),new Vector3(4,.03f,.45f),new Color(.3f,.75f,.65f),false);
        }
        if(index==2 || index==5)
        {
            var plate=Cube("Flower plate",new Vector3(-1,.025f,1),new Vector3(.85f,.05f,.85f),Color.yellow,false);
            var door=Cube("Challenge gate",new Vector3(3,.6f,0),new Vector3(.25f,1.2f,11),new Color(.6f,.5f,.7f));
            var gate=door.AddComponent<PrototypePressureGate>();var gs=new SerializedObject(gate);
            gs.FindProperty("flowerPlate").objectReferenceValue=plate.transform;
            gs.FindProperty("door").objectReferenceValue=door.GetComponent<BoxCollider>();
            gs.FindProperty("doorVisual").objectReferenceValue=door.GetComponent<Renderer>();gs.ApplyModifiedPropertiesWithoutUndo();
            room.challengeGate=gate;
        }
        var ps=new SerializedObject(player);ps.FindProperty("groundLayers").intValue=1;
        ps.FindProperty("enableFanhuaTest").boolValue=index==2 || index==5;ps.FindProperty("initialFanhuaPalette").intValue=2;
        ps.FindProperty("fanhuaAnchor").vector2IntValue=new Vector2Int(-2,1);
        ps.FindProperty("fanhuaGridOrigin").vector2IntValue=new Vector2Int(-5,-5);ps.FindProperty("fanhuaGridSize").vector2IntValue=new Vector2Int(11,11);
        var arr=ps.FindProperty("platformSolids");arr.arraySize=solids.Count;for(int n=0;n<solids.Count;n++)arr.GetArrayElementAtIndex(n).objectReferenceValue=solids[n];
        if(room.challengeGate!=null) { var gates=ps.FindProperty("gates");gates.arraySize=1;gates.GetArrayElementAtIndex(0).objectReferenceValue=room.challengeGate; }
        ps.ApplyModifiedPropertiesWithoutUndo();
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));camera.tag="MainCamera";
        camera.GetComponent<Camera>().orthographic=true;camera.GetComponent<Camera>().orthographicSize=8;camera.GetComponent<Camera>().backgroundColor=new Color(.93f,.92f,.87f);camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        var cs=new SerializedObject(camera.GetComponent<PrototypeCamera>());cs.FindProperty("player").objectReferenceValue=player;cs.FindProperty("focus").vector3Value=Vector3.zero;cs.ApplyModifiedPropertiesWithoutUndo();
        new GameObject("Sun",typeof(Light)).GetComponent<Light>().type=LightType.Directional;RenderSettings.ambientLight=Color.white*.8f;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),Folder+"/"+room.roomId+".unity");
    }
}
