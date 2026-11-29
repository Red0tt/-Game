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
}
