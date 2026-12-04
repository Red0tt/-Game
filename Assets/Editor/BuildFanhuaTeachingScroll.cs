using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildFanhuaTeachingScroll
{
    public const string Folder="Assets/Level/TeachingScroll";
    public const string ScenePath=Folder+"/FanhuaTeachingScroll.unity";
    [MenuItem("Fanhua/Continuous Teaching/Open")]
    public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
    [MenuItem("Fanhua/Continuous Teaching/Rebuild")]
    public static void Build()
    {
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        System.IO.Directory.CreateDirectory(Folder);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Continuous teaching · four adjacent rooms");
        var solids=new List<BoxCollider>();var gates=new List<PrototypePressureGate>();
        var floorCells=new HashSet<Vector2Int>();
        Material Mat(string id,Color color)
        {
            string path=Folder+"/"+id+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}mat.color=color;return mat;
        }
        var paper=Mat("Paper",new Color(.9f,.86f,.73f));var stone=Mat("Stone",new Color(.58f,.56f,.66f));
        var yellow=Mat("Contact",new Color(.98f,.78f,.3f));var teal=Mat("Seam",new Color(.3f,.7f,.62f));
        GameObject Cube(string name,Vector3 pos,Vector3 size,Material mat,bool solid=false)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(root.transform);obj.transform.position=pos;obj.transform.localScale=size;
            obj.GetComponent<Renderer>().sharedMaterial=mat;
            if(solid)solids.Add(obj.GetComponent<BoxCollider>());else Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }
        void Floor(int offset,int x0,int x1,int z0,int z1)
        {for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)floorCells.Add(new Vector2Int(offset+x,z));}
        void Wall(int offset,int x0,int x1,int z0,int z1,string name)
        {Cube(name,new Vector3(offset+(x0+x1)*.5f,.5f,(z0+z1)*.5f),new Vector3(x1-x0+1,1,z1-z0+1),stone,true);}
        // 01: no puzzle at the first seam. Learning the edge itself is the only task.
        Floor(0,-5,14,0,11);Wall(0,-5,14,-1,-1,"Entry lower bank");Wall(0,-6,-6,0,12,"World left boundary");
        // 02: based on Learning01. Grid cannot cross the missing column; jump in platform mode.
        Floor(20,-5,2,4,8);Floor(20,4,14,4,8);
        Cube("Jump gap backdrop",new Vector3(23,-.5f,5.5f),new Vector3(.95f,.05f,6),Mat("Gap",new Color(.22f,.26f,.3f)));
        Wall(20,-5,2,3,3,"Jump left abutment");Wall(20,4,14,3,3,"Jump right abutment");
        // 03: based on Learning02. Stand at (local 2,5), pull right to reach the recessed contact.
        Floor(40,-5,14,2,8);for(int x=0;x<=6;x++)floorCells.Remove(new Vector2Int(40+x,4));
        Wall(40,-5,-1,1,1,"Contact safe landing");
        var contact=Cube("Recessed yellow contact",new Vector3(44,.025f,4),new Vector3(.75f,.05f,.75f),yellow);
        var door=Cube("Paper shutter",new Vector3(48,.5f,5),new Vector3(1,1,30),stone,true);
        var gate=door.AddComponent<PrototypePressureGate>();gates.Add(gate);
        var gs=new SerializedObject(gate);gs.FindProperty("flowerPlate").objectReferenceValue=contact.transform;
        gs.FindProperty("door").objectReferenceValue=door.GetComponent<BoxCollider>();gs.FindProperty("doorVisual").objectReferenceValue=door.GetComponent<Renderer>();gs.ApplyModifiedPropertiesWithoutUndo();
        Cube("Contact linkage",new Vector3(46,.018f,4),new Vector3(4,.025f,.05f),yellow);
        // 04: based on Learning03. Lay out the paper, go around the back, then use its platform profile.
        Floor(60,-5,2,3,8);Floor(60,2,9,3,4);Floor(60,10,14,5,8);
        Wall(60,-3,-1,4,4,"Bridge left abutment");Wall(60,10,14,4,4,"Bridge far abutment");
        Wall(60,15,15,0,12,"Teaching end boundary");
        // Physical floor has no cracks between cells and is excluded from platform projection.
        foreach(var cell in floorCells)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=$"Paper {cell.x},{cell.y}";obj.transform.SetParent(root.transform);
            obj.transform.position=new Vector3(cell.x,-.1f,cell.y);obj.transform.localScale=new Vector3(1,.2f,1);obj.GetComponent<Renderer>().sharedMaterial=paper;
        }
        for(int i=0;i<3;i++)
        {
            float x=14.5f+i*20;
            Cube("Edge stitching "+(i+1),new Vector3(x,.015f,5.5f),new Vector3(.035f,.03f,5),teal);
            // These marks indicate a traversable seam, not a proximity trigger.
        }
        Cube("Teaching finish",new Vector3(74,.03f,7),new Vector3(.8f,.06f,1.5f),teal);
        var actor=GameObject.CreatePrimitive(PrimitiveType.Capsule);actor.name="Player";actor.transform.SetParent(root.transform);actor.transform.position=new Vector3(0,.7f,4);
        actor.GetComponent<CapsuleCollider>().height=1.4f;actor.GetComponent<CapsuleCollider>().radius=.32f;
        actor.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Player.mat");
        var player=actor.AddComponent<PrototypePlayer>();var region=actor.AddComponent<FanhuaTeachingRegion>();
        var water=actor.AddComponent<PrototypeWaterLevel>();water.switchPosition=new Vector2(999,999);water.returnShore=new Vector2Int(-4,4);water.flowInterval=.12f;
        var ps=new SerializedObject(player);ps.FindProperty("groundLayers").intValue=1;ps.FindProperty("enableFanhuaTest").boolValue=true;
        ps.FindProperty("fanhuaAnchor").vector2IntValue=new Vector2Int(40,4);
        var anchors=ps.FindProperty("additionalFanhuaAnchors");anchors.arraySize=1;anchors.GetArrayElementAtIndex(0).vector2IntValue=new Vector2Int(60,4);
        ps.FindProperty("fanhuaGridOrigin").vector2IntValue=new Vector2Int(-6,-4);ps.FindProperty("fanhuaGridSize").vector2IntValue=new Vector2Int(82,18);
        ps.FindProperty("fallLimit").floatValue=-5;ps.FindProperty("teachFanhuaDirections").boolValue=false;
        var a=ps.FindProperty("platformSolids");a.arraySize=solids.Count;for(int i=0;i<solids.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];
        a=ps.FindProperty("gates");a.arraySize=gates.Count;for(int i=0;i<gates.Count;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=gates[i];ps.ApplyModifiedPropertiesWithoutUndo();
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));camera.tag="MainCamera";
        camera.GetComponent<Camera>().orthographic=true;camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;camera.GetComponent<Camera>().backgroundColor=new Color(.93f,.94f,.9f);
        var cam=camera.GetComponent<PrototypeCamera>();var cs=new SerializedObject(cam);cs.FindProperty("player").objectReferenceValue=player;cs.FindProperty("roomWidth").floatValue=20;cs.FindProperty("focus").vector3Value=new Vector3(4.5f,.5f,5.5f);cs.ApplyModifiedPropertiesWithoutUndo();
        region.roomCamera=cam;region.scrollDuration=.42f;region.contactGate=gate;
        string[] titles={"走到边缘","换一个方向","纸能碰到远处","路由自己铺"};
        string[] hints={"沿纸路向右走，跨出画面边缘，继续进入下一房间", "格子形态不能跳：右Shift切换，空格跨过缺口，再切回格子走到右边缘", "绕到翻花右侧，背对它向右走；让黄色纸面碰到远处花纹，再穿过门", "向右拉出长纸路，绕到纸背，切换形态走过纸路；到对岸切回格子，再跨右边缘"};
        region.rooms=new FanhuaTeachingRegion.Room[4];
        for(int i=0;i<4;i++)region.rooms[i]=new FanhuaTeachingRegion.Room{title=titles[i],instruction=hints[i],cells=new RectInt(i*20-5,0,20,12),focus=new Vector3(i*20+4.5f,.5f,5.5f),checkpoint=new Vector3(i*20-4,.7f, i==2?6:4),left=i-1,right=i==3?-1:i+1};
        var sun=new GameObject("Daylight",typeof(Light));sun.GetComponent<Light>().type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(50,-30,0);RenderSettings.ambientLight=Color.white*.75f;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),ScenePath);
        var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);scenes.RemoveAll(s=>s.path==ScenePath);scenes.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();
        Debug.Log("TEACHING_SCROLL_BUILT: one player, four spatially adjacent rooms, movement-triggered camera scroll");
    }
}
