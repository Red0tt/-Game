using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ValidateFanhuaLevelAuthoring
{
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var layout=new GameObject("Authoring smoke test").AddComponent<FanhuaLevelLayout>();
        void Paint(int x,int z,FanhuaCellKind k)=>FanhuaLevelPainter.SetCell(layout,new Vector2Int(x,z),(int)k,false,false);
        for(int x=0;x<8;x++)for(int z=0;z<5;z++)Paint(x,z,FanhuaCellKind.Floor);
        Paint(1,1,FanhuaCellKind.Flower);Paint(3,1,FanhuaCellKind.Spawn);Paint(7,1,FanhuaCellKind.Exit);
        Paint(5,0,FanhuaCellKind.Yellow);Paint(5,0,FanhuaCellKind.Blue);
        Require(layout.cells.Count(c=>c.position==new Vector2Int(5,0))==2,"replacing material preserves underlying floor");
        Undo.RegisterCompleteObjectUndo(layout,"paint smoke test");Paint(6,4,FanhuaCellKind.RedLeft);Undo.FlushUndoRecordObjects();Undo.PerformUndo();Require(!layout.cells.Any(c=>c.kind==FanhuaCellKind.RedLeft),"brush undo restores authored data");Undo.PerformRedo();Require(layout.cells.Any(c=>c.kind==FanhuaCellKind.RedLeft),"brush redo restores data");
        Paint(3,3,FanhuaCellKind.Switch);Paint(4,3,FanhuaCellKind.Switch);Paint(6,1,FanhuaCellKind.Door);Paint(6,2,FanhuaCellKind.Door);
        Require(FanhuaLevelAuthoring.Validate(layout)==null,"painted room validates");FanhuaLevelAuthoring.Build(layout,false);
        Require(UnityEngine.Object.FindObjectsOfType<PrototypePlayer>().Length==1,"apply creates one player");
        Require(UnityEngine.Object.FindObjectsOfType<PrototypeFallingBlock>().Length==1,"blue brush creates real falling material");
        var player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();var so=new SerializedObject(player);
        Require(so.FindProperty("fallingBlocks").arraySize==1&&so.FindProperty("gates").arraySize==1,"apply wires runtime blue and gate references");
        var gate=UnityEngine.Object.FindObjectOfType<PrototypePressureGate>();var gs=new SerializedObject(gate);Require(gs.FindProperty("linkedDoors").arraySize==1&&gs.FindProperty("pairedMaterialPlates").arraySize==2,"rectangle door links all cells to both switches");
        FanhuaLevelAuthoring.Build(layout,false);Require(UnityEngine.Object.FindObjectsOfType<PrototypePlayer>().Length==1,"reapply replaces generated content instead of duplicating player");
        string path=AssetDatabase.GenerateUniqueAssetPath("Assets/Level/Learning15/AuthoringSmoke.unity");
        int expectedCells=layout.cells.Count;EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),path);EditorSceneManager.OpenScene(path);
        Require(UnityEngine.Object.FindObjectOfType<FanhuaLevelLayout>().cells.Count==expectedCells,"saved scene retains paintable source layout");
        player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();so=new SerializedObject(player);Require(so.FindProperty("fallingBlocks").GetArrayElementAtIndex(0).objectReferenceValue!=null,"saved scene retains runtime source references");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);AssetDatabase.DeleteAsset(path);Undo.ClearAll();Debug.Log("FANHUA_LEVEL_AUTHORING_PASSED");
    }
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);Debug.Log("AUTHORING_PASS "+message);}
}
