using UnityEngine;

public sealed partial class PrototypePlayer
{
    private FanhuaTeachingRegion teachingRegion;
    private bool roomTransitionLocked;
    private bool transitionWasSimulated;
    private Vector2 transitionVelocity;

    internal bool CanCrossTeachingSeam(Vector3 destination)
    {
        return HasSupport(body.position) && HasSupport(destination) &&
            !HasObstacle(destination,out _,out _);
    }
    internal void BeginRoomScroll()
    {
        roomTransitionLocked=true;
        transitionWasSimulated=platformBody.simulated;
        transitionVelocity=platformBody.velocity;
        platformBody.simulated=false;
        moveInput=Vector2.zero;queuedGridDirection=Vector3.zero;
        jumpRequested=switchRequested=resetRequested=undoRequested=fanhuaInteractionRequested=false;
        EndAction();
    }
    internal void MoveDuringRoomScroll(Vector3 position)
    {
        body.position=position;transform.position=position;
        platformBody.position=new Vector2(position.x,position.z);
    }
    internal void FinishRoomScroll(Vector3 destination,Vector3 safeCheckpoint)
    {
        MoveDuringRoomScroll(destination);
        platformBody.simulated=transitionWasSimulated;
        platformBody.velocity=transitionVelocity;
        roomTransitionLocked=false;nextGridStep=Time.fixedTime+.05f;
        history.Clear();pendingPlatformWalk=null;EndAction();
        // Retry from safe ground in the new room, even if the seam was crossed in midair.
        spawnPosition=safeCheckpoint;
        initialState=CaptureState();
        initialState.Mode=PlayerMode.Grid;initialState.Position=safeCheckpoint;
        initialState.PlatformVelocity=Vector2.zero;
        Physics.SyncTransforms();
    }
}
