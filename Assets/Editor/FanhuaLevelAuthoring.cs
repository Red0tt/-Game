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
        if((switches!=0||doors!=0)&&(switches!=2||doors==0))return "当前门组需要两个开关和至少一格门；门格共用这两个开关。";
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
    public static void Build(FanhuaLevelLayout layout,bool recordUndo=true)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("请先退出Play模式。");
        string error=Validate(layout);if(error!=null)throw new InvalidOperationException(error);
        if(recordUndo)Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("应用翻花关卡布局");
        var old=layout.transform.Find(GeneratedName);if(old!=null){if(recordUndo)Undo.DestroyObjectImmediate(old.gameObject);else UnityEngine.Object.DestroyImmediate(old.gameObject);}
        var generated=new GameObject(GeneratedName);generated.transform.SetParent(layout.transform,false);
        var solids=new List<BoxCollider>();var sources=new List<PrototypeFallingBlock>();var plates=new List<Transform>();var doors=new List<BoxCollider>();var flowers=new List<Vector2Int>();Transform exit=null;
        var materials=new Dictionary<Color,Material>();var yellow=new Color(.96f,.78f,.32f);var beige=new Color(.91f,.87f,.75f);var blue=new Color(.24f,.49f,.81f);var green=new Color(.3f,.7f,.45f);
        GameObject Cube(string name,Vector2Int at,float height,Vector3 size,Color color)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=$"{name} {at.x},{at.y}";o.transform.SetParent(generated.transform);o.transform.position=new Vector3(at.x,height,at.y);o.transform.localScale=size;
            if(!materials.TryGetValue(color,out var mat)){mat=new Material(Shader.Find("Standard"));mat.color=color;materials.Add(color,mat);}o.GetComponent<Renderer>().sharedMaterial=mat;return o;
        }
        foreach(var cell in layout.cells)
        {
            var at=cell.position;GameObject o;
            switch(cell.kind)
            {
                case FanhuaCellKind.Floor:Cube("Floor",at,-.1f,new Vector3(1,.2f,1),(at.x+at.y)%2==0?beige:beige*.96f);break;
                case FanhuaCellKind.Yellow:solids.Add(Cube("Yellow wall",at,.5f,Vector3.one,yellow).GetComponent<BoxCollider>());break;
                case FanhuaCellKind.Blue:
                    var b=Cube("Blue",at,.5f,new Vector3(.96f,1,.96f),blue).AddComponent<PrototypeFallingBlock>();b.EnterableBlue=true;sources.Add(b);break;
                case FanhuaCellKind.RedUp:case FanhuaCellKind.RedDown:case FanhuaCellKind.RedLeft:case FanhuaCellKind.RedRight:
                    o=Cube("Red spike",at,.5f,Vector3.one,new Color(.9f,.22f,.16f));var fire=o.AddComponent<Unit02FireTile>();
                    Vector2 direction=cell.kind==FanhuaCellKind.RedDown?Vector2.down:cell.kind==FanhuaCellKind.RedLeft?Vector2.left:cell.kind==FanhuaCellKind.RedRight?Vector2.right:Vector2.up;
                    var fs=new SerializedObject(fire);fs.FindProperty("spikeDirection").vector2Value=direction;fs.ApplyModifiedPropertiesWithoutUndo();break;
                case FanhuaCellKind.PushYellow:
                    o=Cube("Pushable yellow",at,.5f,new Vector3(.96f,1,.96f),yellow);o.AddComponent<Rigidbody>().isKinematic=true;o.AddComponent<PrototypePushBox>();break;
                case FanhuaCellKind.Switch:
                    o=Cube("Material switch",at,.025f,new Vector3(.8f,.05f,.8f),new Color(.04f,.33f,.28f));UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());plates.Add(o.transform);break;
                case FanhuaCellKind.Door:var d=Cube("Green door",at,.5f,Vector3.one,green).GetComponent<BoxCollider>();doors.Add(d);solids.Add(d);break;
                case FanhuaCellKind.Exit:o=Cube("Exit",at,.025f,new Vector3(.7f,.05f,.7f),green);UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());exit=o.transform;break;
                case FanhuaCellKind.Flower:flowers.Add(at);break;
            }
        }
        PrototypePressureGate gate=null;
        if(doors.Count>0)
        {
            gate=doors[0].gameObject.AddComponent<PrototypePressureGate>();var gs=new SerializedObject(gate);
            gs.FindProperty("door").objectReferenceValue=doors[0];gs.FindProperty("doorVisual").objectReferenceValue=doors[0].GetComponent<Renderer>();
            var ps=gs.FindProperty("pairedMaterialPlates");ps.arraySize=2;for(int i=0;i<2;i++)ps.GetArrayElementAtIndex(i).objectReferenceValue=plates[i];
            gs.FindProperty("requireStoneAndPaperPair").boolValue=layout.requireOneStoneAndOnePaper;
            var links=gs.FindProperty("linkedDoors");links.arraySize=doors.Count-1;for(int i=1;i<doors.Count;i++)links.GetArrayElementAtIndex(i-1).objectReferenceValue=doors[i];gs.ApplyModifiedPropertiesWithoutUndo();
        }
        var spawn=layout.cells.First(c=>c.kind==FanhuaCellKind.Spawn).position;
        var avatar=GameObject.CreatePrimitive(PrimitiveType.Capsule);avatar.name="Player";avatar.transform.SetParent(generated.transform);avatar.transform.position=new Vector3(spawn.x,.7f,spawn.y);avatar.GetComponent<CapsuleCollider>().height=1.4f;avatar.GetComponent<CapsuleCollider>().radius=.32f;avatar.AddComponent<Rigidbody>();
        avatar.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Player.mat");var player=avatar.AddComponent<PrototypePlayer>();if(layout.reviewStage>0)avatar.AddComponent<LearningFiveNavigation>().stage=layout.reviewStage;
        var water=avatar.AddComponent<PrototypeWaterLevel>();water.switchPosition=new Vector2(999,999);water.returnShore=spawn;water.flowInterval=layout.fallInterval;
        var so=new SerializedObject(player);so.FindProperty("groundLayers").intValue=1;so.FindProperty("enableFanhuaTest").boolValue=true;so.FindProperty("fanhuaAnchor").vector2IntValue=flowers[0];so.FindProperty("initialFanhuaPalette").intValue=layout.palette;
        var anchors=so.FindProperty("additionalFanhuaAnchors");anchors.arraySize=flowers.Count-1;for(int i=1;i<flowers.Count;i++)anchors.GetArrayElementAtIndex(i-1).vector2IntValue=flowers[i];
        so.FindProperty("fanhuaGridOrigin").vector2IntValue=layout.origin;so.FindProperty("fanhuaGridSize").vector2IntValue=layout.size;so.FindProperty("levelExit").objectReferenceValue=exit;so.FindProperty("exitGate").objectReferenceValue=gate;so.FindProperty("requireAllGatesAtExit").boolValue=gate!=null;
        so.FindProperty("teachFanhuaDirections").boolValue=false;so.FindProperty("jumpHeight").floatValue=1.2f;so.FindProperty("sideSpeed").floatValue=4;so.FindProperty("fallLimit").floatValue=layout.origin.y-3;
        var arr=so.FindProperty("gates");arr.arraySize=gate==null?0:1;if(gate!=null)arr.GetArrayElementAtIndex(0).objectReferenceValue=gate;
        arr=so.FindProperty("platformSolids");arr.arraySize=solids.Count;for(int i=0;i<solids.Count;i++)arr.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];arr=so.FindProperty("fallingBlocks");arr.arraySize=sources.Count;for(int i=0;i<sources.Count;i++)arr.GetArrayElementAtIndex(i).objectReferenceValue=sources[i];so.ApplyModifiedPropertiesWithoutUndo();
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(PrototypeCamera));camera.transform.SetParent(generated.transform);camera.tag="MainCamera";camera.GetComponent<Camera>().orthographic=true;camera.GetComponent<Camera>().orthographicSize=Mathf.Max(7,layout.size.y*.47f);camera.GetComponent<Camera>().backgroundColor=new Color(.93f,.94f,.9f);camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        var cs=new SerializedObject(camera.GetComponent<PrototypeCamera>());cs.FindProperty("player").objectReferenceValue=player;cs.FindProperty("focus").vector3Value=new Vector3(layout.origin.x+(layout.size.x-1)*.5f,.5f,layout.origin.y+(layout.size.y-1)*.5f);cs.ApplyModifiedPropertiesWithoutUndo();
        var light=new GameObject("Daylight",typeof(Light));light.transform.SetParent(generated.transform);light.GetComponent<Light>().type=LightType.Directional;light.transform.rotation=Quaternion.Euler(50,-30,0);RenderSettings.ambientLight=Color.white*.75f;
        if(recordUndo){Undo.RegisterCreatedObjectUndo(generated,"生成关卡物体");Undo.CollapseUndoOperations(group);}
        EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);Physics.SyncTransforms();Selection.activeGameObject=layout.gameObject;
    }
}
