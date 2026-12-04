using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs in a disposable project copy. Traverses real scene loads and player/gate updates.
[InitializeOnLoad]
public static class PlaytestFanhuaExploration
{
    const string Flag="Fanhua.Exploration.Playtest";
    static IEnumerator steps;
    static double deadline;
    static bool failed;
    static PlaytestFanhuaExploration()
    {
        EditorApplication.playModeStateChanged+=OnMode;
        EditorApplication.update+=Tick;
    }
    public static void Run()
    {
        if(!Application.isBatchMode) throw new Exception("Run this integration test in a disposable batch-mode project copy.");
        ValidateFanhuaExploration.Validate();
        PlayerSettings.companyName="FanhuaValidation";
        PlayerSettings.productName="ExplorationIntegration";
        SessionState.SetBool(Flag,true);
        EditorSceneManager.OpenScene("Assets/Level/Exploration/Petal01_A.unity");
        EditorApplication.isPlaying=true;
    }
    static void OnMode(PlayModeStateChange mode)
    {
        if(!SessionState.GetBool(Flag,false)) return;
        if(mode==PlayModeStateChange.EnteredPlayMode)
        {
            Application.logMessageReceived+=OnLog;
            deadline=EditorApplication.timeSinceStartup+100;
            steps=Scenario();
        }
        if(mode==PlayModeStateChange.EnteredEditMode)
        { SessionState.SetBool(Flag,false); EditorApplication.Exit(failed?1:0); }
    }
    static void OnLog(string message,string stack,LogType type)
    { if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert) failed=true; }
    static void Tick()
    {
        if(steps==null) return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Runtime test timeout");
            if(steps.MoveNext())return;
            if(failed)throw new Exception("Unity logged a runtime error during the integration test");
            Debug.Log("EXPLORATION_PLAYTEST_PASSED: locks, real flower pull, round trips, key persistence, reset, shortcut, finale and resume");
        }
        catch(Exception e) { failed=true;Debug.LogException(e); }
        steps=null;EditorApplication.isPlaying=false;
    }
    static IEnumerator Wait(float seconds)
    { double until=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<until)yield return null; }
    static FanhuaExplorationRoom Room => UnityEngine.Object.FindObjectOfType<FanhuaExplorationRoom>();
    static object Field(object target,string name) => target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
    static void Set(object target,string name,object value) => target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
    static void Invoke(object target,string name,params object[] args) => target.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(target,args);
    static void Require(bool yes,string text) { if(!yes)throw new Exception(text); }
    static void Place(float x,float z)
    {
        var p=new Vector3(x,.7f,z);Room.player.GetComponent<Rigidbody>().position=p;Room.player.transform.position=p;Physics.SyncTransforms();
    }
    static IEnumerator Move(Vector3 direction)
    {
        Set(Room.player,"queuedGridDirection",direction);
        var wait=Wait(.25f);while(wait.MoveNext())yield return null;
    }
    static IEnumerator Scenario()
    {
        // Only the isolated test product's save is reset.
        PlayerPrefs.DeleteKey("Fanhua.Exploration.Petal01.v1");
        typeof(FanhuaExplorationProgress).GetField("current",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,null);
        SceneManager.LoadScene("Petal01_A");
        var w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.player.Mode==PlayerMode.Grid,"Player did not initialize");
        Place(5,0);w=Wait(.04f);while(w.MoveNext())yield return null;
        Room.ReturnToMap();w=Wait(1);while(w.MoveNext())yield return null;
        Require(SceneManager.GetActiveScene().name=="FanhuaWorldMap"&&FanhuaExplorationProgress.Current.room=="Petal01_A","Return during transition committed wrong checkpoint");
        SceneManager.LoadScene(FanhuaExplorationProgress.Current.room);w=Wait(1);while(w.MoveNext())yield return null;
        Place(5,0);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_B","A → B failed");
        Require(Vector3.Distance(Room.player.transform.position,new Vector3(-4,.7f,0))<.1f,"Wrong arrival point");
        for(int step=0;step<4;step++)
        {
            w=Move(Vector3.right);while(w.MoveNext())yield return null;
            Require(Mathf.Abs(Room.player.transform.position.x-(-3+step))<.1f,"B walking blocked at "+Room.player.transform.position);
        }
        for(int step=0;step<4;step++)
        {
            w=Move(Vector3.forward);while(w.MoveNext())yield return null;
            Require(Mathf.Abs(Room.player.transform.position.z-(step+1))<.1f,"B north path blocked at "+Room.player.transform.position);
        }
        Debug.Log("EXPLORATION_REAL_WALK_B_PASSED");
        Place(0,-5);w=Wait(.4f);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_B"&&!FanhuaExplorationProgress.Current.door,"Lock allowed entry without key");
        Place(5,0);w=Wait(.4f);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_B","Shortcut opened from wrong side");
        Place(0,5);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_C","B → C failed");
        Require(!Room.challengeGate.IsOpen,"Challenge gate starts open");
        Place(5,0);w=Wait(.35f);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_C","Challenge bypassed");
        // Pull the actual flower with the player's normal queued movement path.
        Place(0,1);w=Move(Vector3.right);while(w.MoveNext())yield return null;
        Require(Room.challengeGate.IsOpen,"One-step flower pull does not press target");
        Place(5,0);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_D","C → D failed");
        Place(0,-5);w=Wait(.35f);while(w.MoveNext())yield return null;
        Require(!FanhuaExplorationProgress.Current.shortcut,"Shortcut opened without key");
        Place(-5,0);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_C"&&Room.challengeGate.IsOpen,"Returning corridor trapped player behind reset gate");
        Place(0,-5);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_B","Solved corridor return failed");
        Place(0,5);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.challengeGate.IsOpen,"Corridor lost permanent opening");
        Place(5,0);w=Wait(1);while(w.MoveNext())yield return null;
        Place(2,2);w=Wait(.2f);while(w.MoveNext())yield return null;
        Require(FanhuaExplorationProgress.Current.key,"Key pickup failed");
        Set(Room.player,"resetRequested",true);w=Wait(.25f);while(w.MoveNext())yield return null;
        Require(FanhuaExplorationProgress.Current.key,"Room reset lost key");
        Place(0,-5);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_B"&&FanhuaExplorationProgress.Current.shortcut,"Shortcut return failed");
        Place(5,0);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_D","Unlocked shortcut not bidirectional");
        SceneManager.LoadScene("Petal01_D");w=Wait(1);while(w.MoveNext())yield return null;
        typeof(FanhuaExplorationProgress).GetField("current",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,null);
        Require(FanhuaExplorationProgress.Current.key&&FanhuaExplorationProgress.Current.shortcut,"Disk save reload lost progress");
        Place(0,-5);w=Wait(1);while(w.MoveNext())yield return null;
        Place(0,-5);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_E"&&FanhuaExplorationProgress.Current.door,"Key did not unlock door");
        Place(5,0);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_F","E → F failed");
        Place(0,1);w=Move(Vector3.right);while(w.MoveNext())yield return null;
        Require(Room.challengeGate.IsOpen,"Final flower gate does not open");
        Place(4,0);w=Wait(1);while(w.MoveNext())yield return null;
        Require(SceneManager.GetActiveScene().name=="FanhuaWorldMap"&&FanhuaExplorationProgress.Current.complete,"Finish did not return to map");
        SceneManager.LoadScene(FanhuaExplorationProgress.Current.room);w=Wait(1);while(w.MoveNext())yield return null;
        Require(Room.roomId=="Petal01_F"&&Vector3.Distance(Room.player.transform.position,new Vector3(-4,.7f,0))<.1f,"Resume checkpoint failed");
    }
}
