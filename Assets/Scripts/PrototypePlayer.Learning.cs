using UnityEngine;

public sealed partial class PrototypePlayer
{
    internal bool PrepareLearningPaper(Vector2Int end)
    {
        if(Mode!=PlayerMode.Grid||fanhua==null)return false;
        Physics.SyncTransforms();
        if(!fanhua.CanSetEnd(end,groundLayers,capsule))return false;
        fanhua.SetEnd(end);RefreshGates();Physics.SyncTransforms();
        initialState=CaptureState();
        return true;
    }
}
