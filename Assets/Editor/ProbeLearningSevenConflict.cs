using System;
using System.Collections.Generic;
using UnityEngine;

// Isolated simulation probe; never writes scenes or changes game rules.
public static class ProbeLearningSevenConflict
{
    static List<Vector2Int> Terrain(bool catcher)
    {
        var cells=new List<Vector2Int>();
        for(int x=5;x<=11;x++)cells.Add(new Vector2Int(x,1));
        if(catcher)cells.Add(new Vector2Int(8,4));
        return cells;
    }
    static Unit02WaterSimulation Create(bool catcher)
    {
        var sim=new Unit02WaterSimulation(new RectInt(5,0,7,12),new[]{new Vector2Int(8,9)},true);
        sim.SetSolids(Terrain(catcher));sim.AddFire(new Vector2Int(8,8));return sim;
    }
    static Vector2Int Stone(Unit02WaterSimulation sim)
    {foreach(var stone in sim.StoneCells)return stone;throw new Exception("no stone");}
    static void Check(bool value,string message)
    {if(!value)throw new Exception(message);Debug.Log("CONFLICT_PROBE_PASS "+message);}
    public static void Run()
    {
        var safe=Create(true);for(int i=0;i<10;i++)safe.Step();
        Check(Stone(safe)==new Vector2Int(8,5),"catcher preserves bottom transport row");
        var late=Create(false);for(int i=0;i<10;i++)late.Step();
        Check(Stone(late)==new Vector2Int(8,2),"missing catcher blocks bottom transport row");
        late.SetSolids(Terrain(true));for(int i=0;i<10;i++)late.Step();
        Check(Stone(late)==new Vector2Int(8,2),"installing catcher afterwards cannot lift settled stone");
        var recover=Create(false);recover.Step();
        Check(Stone(recover)==new Vector2Int(8,7),"first tick gives visible descent before blockage");
        var snapshot=recover.Capture();var at=Stone(recover);
        recover.Restore(snapshot);Check(Stone(recover)==at&&recover.TickCount==snapshot.Tick,"paused snapshot preserves falling state");
        recover.SetSolids(Terrain(true));for(int i=0;i<10;i++)recover.Step();
        Check(Stone(recover)==new Vector2Int(8,5),"early pause permits recovery before stone crosses catcher height");
        recover.Restore(snapshot);Check(Stone(recover)==new Vector2Int(8,7),"undo restores pre-consequence stone position");
        Debug.Log("LEARNING07_CONFLICT_CORE_PASSED");
    }
}
