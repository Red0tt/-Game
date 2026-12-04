using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PlaytestFanhuaTeachingScroll
{
    const string Flag="Fanhua.TeachingScroll.Test";
    static readonly BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
    static IEnumerator steps;static double deadline;static bool failed;
    static PrototypePlayer player;static Rigidbody grid;static Rigidbody2D platform;
    static FanhuaTeachingRegion region;
    static PlaytestFanhuaTeachingScroll(){EditorApplication.playModeStateChanged+=OnMode;EditorApplication.update+=Update;}
    public static void BuildAndRun()
    {
        if(!Application.isBatchMode || !System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath,"../.fanhua-test-copy")))
            throw new Exception("Run only in a disposable project copy marked .fanhua-test-copy");
        BuildFanhuaExploration.Build();BuildFanhuaTeachingScroll.Build();
        PlayerSettings.companyName="FanhuaValidation";PlayerSettings.productName="TeachingScrollIntegration";
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    static void OnMode(PlayModeStateChange mode)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(mode==PlayModeStateChange.EnteredPlayMode){Application.logMessageReceived+=OnLog;deadline=EditorApplication.timeSinceStartup+120;steps=Scenario();}
        if(mode==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Flag,false);EditorApplication.Exit(failed?1:0);}
    }
    static void OnLog(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)failed=true;}
    static void Update()
    {
        if(steps==null)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Teaching integration timeout");
            if(steps.MoveNext())return;
            if(failed)throw new Exception("Unity logged runtime errors");
            Debug.Log("TEACHING_SCROLL_PLAYTEST_PASSED: full walking route, reverse edge, intermediate camera movement, jumping, mode-preserving seam, flower contact, paper bridge, retry and completion");
        }
        catch(Exception e){failed=true;Debug.LogException(e);}
        steps=null;EditorApplication.isPlaying=false;
    }
    static object Get(string n)=>typeof(PrototypePlayer).GetField(n,Fields).GetValue(player);
    static void Set(string n,object value)=>typeof(PrototypePlayer).GetField(n,Fields).SetValue(player,value);
    static object Call(string n,params object[] args)=>typeof(PrototypePlayer).GetMethod(n,Fields).Invoke(player,args);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message+" grid="+grid.position+" platform="+platform.position+" room="+region.CurrentRoom);Debug.Log("TEACHING_PASS "+message);}
    static void Tick(Vector2 input=default,bool jump=false)
    {
        Set("moveInput",input);Set("waitForMoveRelease",false);Set("jumpRequested",jump);Call("FixedUpdate");
        if(!region.Scrolling && player.Mode==PlayerMode.Platform) {Physics2D.Simulate(.02f);Call("CopyPlatformPosition");}
        Physics.SyncTransforms();
    }
    static void Walk(int x,int z,int count=1)
    {
        for(int n=0;n<count;n++){if(region.Scrolling)throw new Exception("Walk called during scroll");Set("nextGridStep",0f);Set("queuedGridDirection",new Vector3(x,0,z));Tick();if(region.Scrolling)break;}
    }
    static void Switch(){Set("switchRequested",true);Tick();}
    static void Idle(int count){for(int i=0;i<count;i++)Tick();}
    static void Travel(float x)
    {
        for(int i=0;i<400&&Mathf.Abs(platform.position.x-x)>.07f&&!region.Scrolling;i++)Tick(new Vector2(Mathf.Sign(x-platform.position.x),0));
        if(!region.Scrolling)Check(Mathf.Abs(platform.position.x-x)<.13f,"platform travel to "+x);
    }
    static void Capture(string name)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
        var camera=Camera.main;var previous=camera.targetTexture;
        var target=new RenderTexture(1280,720,24);var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var active=RenderTexture.active;
        try
        {
            camera.aspect=1280f/720;camera.SendMessage("LateUpdate");camera.targetTexture=target;camera.Render();
            Debug.Log("TEACHING_CAPTURE "+name+" focus="+region.roomCamera.RoomFocus+" camera="+camera.transform.position+" gapViewport="+camera.WorldToViewportPoint(new Vector3(23,0,4)));RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();
            if(name=="03-after-scroll")
            {
                var ray=camera.ViewportPointToRay(new Vector3(.425f,.36f,0));
                foreach(var visual in UnityEngine.Object.FindObjectsOfType<Renderer>())
                    if(visual.bounds.IntersectRay(ray))Debug.Log("TEACHING_GAP_RAY "+visual.name+" bounds="+visual.bounds);
            }
            string directory=System.IO.Path.Combine(Application.dataPath,"../TeachingCaptures");System.IO.Directory.CreateDirectory(directory);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory,name+".png"),pixels.EncodeToPNG());
        }
        finally{camera.targetTexture=previous;RenderTexture.active=active;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(pixels);}
    }
    static IEnumerator Wait(float seconds){double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)yield return null;}
    static IEnumerator Scenario()
    {
        var w=Wait(.3f);while(w.MoveNext())yield return null;
        player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();player.enabled=false;grid=player.GetComponent<Rigidbody>();platform=(Rigidbody2D)Get("platformBody");region=player.GetComponent<FanhuaTeachingRegion>();Physics2D.simulationMode=SimulationMode2D.Script;
        PlayerPrefs.DeleteKey("Fanhua.TeachingScroll.Completed");
        var scene=SceneManager.GetActiveScene();var instance=player.GetInstanceID();
        Walk(1,0,14);Check(Mathf.Abs(grid.position.x-14)<.05f&&region.ScrollCount==0,"no scroll before edge");
        w=Wait(.05f);while(w.MoveNext())yield return null;Capture("01-before-edge");
        Walk(1,0);Check(region.Scrolling,"attempt to cross edge starts scroll");
        while(region.Scrolling && region.ScrollProgress<.35f)yield return null;
        Capture("02-mid-scroll");
        Check(region.roomCamera.RoomFocus.x>4.5f&&region.roomCamera.RoomFocus.x<24.5f,"camera has intermediate positions");
        while(region.Scrolling)yield return null;
        Capture("03-after-scroll");
        Check(region.CurrentRoom==1&&Mathf.Abs(grid.position.x-15)<.05f&&Mathf.Abs(grid.position.z-4)<.05f,"crossed edge preserves row");
        Check(player.GetInstanceID()==instance&&SceneManager.GetActiveScene()==scene,"same player and world across seam");
        Walk(-1,0);while(region.Scrolling)yield return null;
        Check(region.CurrentRoom==0,"left edge returns to previous room");
        Walk(1,0);while(region.Scrolling)yield return null;
        Walk(1,0,7);Check(Mathf.Abs(grid.position.x-22)<.05f,"walked to jump gap");
        Walk(1,0);Check((bool)Get("fallingInGrid"),"grid cannot bypass jump gap");
        Set("resetRequested",true);Tick();Check(region.CurrentRoom==1&&Mathf.Abs(grid.position.x-15)<.05f,"retry stays in current room");
        Walk(1,0,7);Switch();Idle(15);Tick(Vector2.right,true);for(int i=0;i<31;i++)Tick(Vector2.right);Idle(30);
        Check(platform.position.x>24&&platform.position.y>3.7f,"real jump crosses missing floor");
        Travel(35);Check(region.Scrolling,"platform movement crosses edge");while(region.Scrolling)yield return null;
        Check(region.CurrentRoom==2&&player.Mode==PlayerMode.Platform,"scroll preserves platform mode");
        Switch();Check(player.Mode==PlayerMode.Grid,"switch back after seam");
        // Walk around the folded paper to its right edge, then pull with the real player movement.
        int startX=Mathf.RoundToInt(grid.position.x);Walk(1,0,38-startX);Walk(0,1,2);Walk(1,0,4);Walk(0,-1);
        Check(Mathf.Abs(grid.position.x-42)<.05f&&Mathf.Abs(grid.position.z-5)<.05f,"reached flower pull edge by walking");
        Walk(1,0,4);var gate=UnityEngine.Object.FindObjectOfType<PrototypePressureGate>();Check(gate.IsOpen,"real pulling reaches recessed contact");
        Walk(0,1);Walk(1,0,8);Check(Mathf.Abs(grid.position.x-54)<.05f,"walked through physical shutter");
        Walk(1,0);while(region.Scrolling)yield return null;Check(region.CurrentRoom==3,"entered paper bridge room");
        Walk(1,0,7);Walk(0,-1,2);Check(Mathf.Abs(grid.position.x-62)<.05f&&Mathf.Abs(grid.position.z-4)<.05f,"bridge pull edge reachable");
        Walk(1,0,7);Walk(0,-1);Walk(-1,0,13);Walk(0,1,2);Walk(1,0,3);
        Check(Mathf.Abs(grid.position.x-59)<.05f&&Mathf.Abs(grid.position.z-5)<.05f,"paper backside route reachable");
        Switch();Idle(15);Travel(67.9f);Tick(Vector2.right,true);for(int i=0;i<33;i++)Tick(Vector2.right);Idle(25);Travel(71);Idle(15);
        Switch();Check(player.Mode==PlayerMode.Grid&&grid.position.x>=70,"paper bridge reaches far bank");
        Walk(0,1,3);Walk(1,0,3);Walk(1,0);Check(PlayerPrefs.GetInt("Fanhua.TeachingScroll.Completed",0)==1,"teaching completed at final right edge");
    }
}
