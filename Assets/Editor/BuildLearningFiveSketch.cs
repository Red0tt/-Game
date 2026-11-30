using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildLearningFiveSketch
{
    public const string Path="Assets/Level/Learning15/Learning05.unity";
    [MenuItem("Fanhua/Learning 15/Open Level 05")]
    public static void Open(){if(!EditorApplication.isPlaying&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Path);}
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var layout=new GameObject("Learning 05 · User redraw · editable layout").AddComponent<FanhuaLevelLayout>();
        layout.reviewStage=5;layout.origin=new Vector2Int(-2,-2);layout.size=new Vector2Int(22,19);layout.fallInterval=.4f;
        void Put(FanhuaCellKind kind,int x0,int x1,int z0,int z1)
        {for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)FanhuaLevelPainter.SetCell(layout,new Vector2Int(x,z),(int)kind,false,false);}
        Put(FanhuaCellKind.Floor,1,5,0,10);Put(FanhuaCellKind.Floor,5,11,0,3);Put(FanhuaCellKind.Floor,6,14,9,12);Put(FanhuaCellKind.Floor,10,11,3,9);Put(FanhuaCellKind.Floor,13,17,2,7);Put(FanhuaCellKind.Floor,11,14,2,2);
        Put(FanhuaCellKind.Yellow,0,0,0,13);Put(FanhuaCellKind.Yellow,0,12,13,13);Put(FanhuaCellKind.Yellow,1,5,11,12);
        Put(FanhuaCellKind.Yellow,6,6,4,10);Put(FanhuaCellKind.Yellow,5,5,8,10);
        Put(FanhuaCellKind.Yellow,8,8,4,7);Put(FanhuaCellKind.RedLeft,7,7,4,7);Put(FanhuaCellKind.RedRight,9,9,4,7);
        Put(FanhuaCellKind.RedUp,6,10,9,9);
        Put(FanhuaCellKind.Yellow,12,12,3,8);Put(FanhuaCellKind.Yellow,13,13,8,8);Put(FanhuaCellKind.RedUp,12,13,9,9);
        Put(FanhuaCellKind.Blue,13,13,3,7);
        Put(FanhuaCellKind.Yellow,15,17,0,6);Put(FanhuaCellKind.Yellow,10,14,0,1);Put(FanhuaCellKind.Yellow,10,10,2,2);Put(FanhuaCellKind.RedUp,11,11,2,2);Put(FanhuaCellKind.Yellow,13,13,2,2);
        Put(FanhuaCellKind.Blue,15,15,7,12);
        Put(FanhuaCellKind.Door,1,4,8,8);Put(FanhuaCellKind.Exit,1,1,10,10);
        Put(FanhuaCellKind.Flower,12,12,11,11);Put(FanhuaCellKind.Flower,1,1,1,1);
        Put(FanhuaCellKind.Switch,5,5,3,3);Put(FanhuaCellKind.Switch,8,8,0,0);Put(FanhuaCellKind.Spawn,16,16,7,7);
        FanhuaLevelAuthoring.Build(layout,false);EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),Path);AssetDatabase.SaveAssets();Debug.Log("LEARNING05_REDRAW_BUILT");
    }
}
