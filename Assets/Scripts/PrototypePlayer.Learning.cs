using UnityEngine;

public sealed partial class PrototypePlayer
{
    internal bool PrepareLearningPaper(Vector2Int end,int index=0)
    {
        if(Mode!=PlayerMode.Grid||index<0||index>=flowers.Length)return false;
        var paper=flowers[index];
        Physics.SyncTransforms();
        if(!paper.CanSetEnd(end,groundLayers,capsule))return false;
        paper.SetEnd(end);RefreshGates();Physics.SyncTransforms();
        initialState=CaptureState();
        return true;
    }
    internal bool PrepareLearningEndRise(int height)
    {
        if(Mode!=PlayerMode.Grid||fanhua==null)return false;
        for(int n=0;n<height;n++)
            if(!fanhua.TryShiftStrip(fanhua.EndCell+Vector2Int.up*(n+2),Vector2Int.up,groundLayers,capsule,true))return false;
        RefreshGates();Physics.SyncTransforms();initialState=CaptureState();return true;
    }
    internal bool PrepareLearningSimulation(float seconds)
    {
        if(Mode!=PlayerMode.Grid||waterLevel==null)return false;
        waterLevel.Advance(seconds,flowers);RefreshGates();Physics.SyncTransforms();initialState=CaptureState();return true;
    }
}
