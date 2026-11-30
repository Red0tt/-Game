using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Preserve the old transport puzzle; only save the new Learning07 copy.
public static class BuildLearningSevenConflict
{
    public const string Path="Assets/Level/Learning15/Learning07.unity";
    public static void Build()
    {
        EditorSceneManager.OpenScene("Assets/Level/Level07.unity");
        var player=Object.FindObjectOfType<PrototypePlayer>();var root=player.transform.parent;
        if(root==null)
        {
            root=new GameObject("Learning 07").transform;
            foreach(var obj in EditorSceneManager.GetActiveScene().GetRootGameObjects())if(obj.transform!=root)obj.transform.SetParent(root,true);
        }
        root.name="Learning 07 · Keep the transport lane";
        var so=new SerializedObject(player);var solids=new List<BoxCollider>();
        var array=so.FindProperty("platformSolids");
        for(int i=0;i<array.arraySize;i++)solids.Add((BoxCollider)array.GetArrayElementAtIndex(i).objectReferenceValue);
        var yellow=new Color(.98f,.79f,.3f);var stone=new Color(.63f,.59f,.68f);
        GameObject Cube(string name,Vector3 pos,Vector3 size,Color color)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(root);
            obj.transform.position=pos;obj.transform.localScale=size;
            var mat=new Material(Shader.Find("Standard"));mat.color=color;obj.GetComponent<Renderer>().sharedMaterial=mat;return obj;
        }
        void Floor(int x,int z){Cube($"C workspace {x},{z}",new Vector3(x,-.1f,z),new Vector3(1,.2f,1),new Color(.91f,.87f,.75f));}
        // C's left pull needs an actor cell, not a box-sized new bypass corridor.
        // A cannot turn upward from the bottom lane: its required south stance is a wall.
        foreach(var shape in solids.ToArray())
        {
            if(shape==null)continue;
            if(shape.name=="Wall row 0, cols 0-15")
            {
                solids.Remove(shape);Object.DestroyImmediate(shape.gameObject);
                foreach(var span in new[]{new Vector2Int(-8,-1),new Vector2Int(1,7)})
                    solids.Add(Cube("Preserved roof",new Vector3((span.x+span.y)*.5f,.25f,4),new Vector3(span.y-span.x+1,.5f,1),stone).GetComponent<BoxCollider>());
            }
            else if(shape.name=="Wall row 5, cols 5-7")
            {
                solids.Remove(shape);Object.DestroyImmediate(shape.gameObject);
                solids.Add(Cube("Preserved lower divider",new Vector3(-2.5f,.25f,-1),new Vector3(2,.5f,1),stone).GetComponent<BoxCollider>());
            }
        }
        foreach(var cell in new[]{new Vector2Int(-1,-1),new Vector2Int(0,-1),new Vector2Int(0,0),new Vector2Int(0,1)})Floor(cell.x,cell.y);
        foreach(var box in Object.FindObjectsOfType<PrototypePushBox>())
        {
            if(box.name=="Push box C"){Object.DestroyImmediate(box.gameObject);continue;}
            var mat=new Material(Shader.Find("Standard"));mat.color=yellow;box.GetComponent<Renderer>().sharedMaterial=mat;
            box.name=box.name.Replace("Push box","Yellow block");
        }
        foreach(var old in Object.FindObjectsOfType<PrototypeFallingBlock>())Object.DestroyImmediate(old.gameObject);
        var blue=Cube("Blue source F",new Vector3(0,.5f,5),new Vector3(.96f,1,.96f),new Color(.24f,.49f,.81f)).AddComponent<PrototypeFallingBlock>();
        Cube("Red reaction F",new Vector3(0,.5f,4),Vector3.one,new Color(.79f,.27f,.33f)).AddComponent<Unit02FireTile>();
        var water=player.gameObject.AddComponent<PrototypeWaterLevel>();water.flowInterval=.35f;water.switchPosition=new Vector2(99,99);water.returnShore=new Vector2Int(-7,2);
        player.gameObject.AddComponent<LearningFiveNavigation>().stage=7;
        so.FindProperty("enableFanhuaTest").boolValue=true;
        so.FindProperty("fanhuaAnchor").vector2IntValue=new Vector2Int(1,-1);
        so.FindProperty("initialFanhuaPalette").intValue=1;
        so.FindProperty("additionalFanhuaAnchors").arraySize=0;
        so.FindProperty("fanhuaGridOrigin").vector2IntValue=new Vector2Int(-9,-5);
        so.FindProperty("fanhuaGridSize").vector2IntValue=new Vector2Int(18,13);
        so.FindProperty("requireAllGatesAtExit").boolValue=false;
        so.FindProperty("teachFanhuaDirections").boolValue=false;
        // Keep the legacy jump and speed; timing comes from shared falling, not harder jumping.
        array=so.FindProperty("fallingBlocks");array.arraySize=1;array.GetArrayElementAtIndex(0).objectReferenceValue=blue;
        array=so.FindProperty("platformSolids");array.arraySize=solids.Count;
        for(int i=0;i<solids.Count;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=solids[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        Camera.main.orthographicSize=6.5f;
        var camera=new SerializedObject(Object.FindObjectOfType<PrototypeCamera>());
        camera.FindProperty("focus").vector3Value=new Vector3(-.5f,.5f,1);camera.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),Path);AssetDatabase.SaveAssets();
        Debug.Log("LEARNING07_CONFLICT_BUILT");
    }
}
