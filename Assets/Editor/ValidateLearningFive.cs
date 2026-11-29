using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ValidateLearningFive
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static PrototypePlayer player;static Rigidbody2D body;static Rigidbody grid;
    static ValidateLearningFive(){EditorApplication.playModeStateChanged+=OnPlay;}
    public static void Run(){BuildLearningFive.Build();SessionState.SetInt("LearningFiveTest",1);EditorApplication.isPlaying=true;}
    static void OnPlay(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetInt("LearningFiveTest",0)>0)EditorApplication.delayCall+=Test;}
    static object Get(string n)=>typeof(PrototypePlayer).GetField(n,Flags).GetValue(player);
    static void Set(string n,object v)=>typeof(PrototypePlayer).GetField(n,Flags).SetValue(player,v);
    static object Call(string n,params object[] a)=>typeof(PrototypePlayer).GetMethod(n,Flags).Invoke(player,a);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message+" position="+grid.position+" platform="+body.position);Debug.Log("LEARNING_PASS "+message);}
    static void Tick(Vector2 input=default,bool jump=false)
    {
        Set("moveInput",input);Set("waitForMoveRelease",false);Set("jumpRequested",jump);Call("FixedUpdate");Physics2D.Simulate(.02f);if(player.Mode==PlayerMode.Platform)Call("CopyPlatformPosition");Physics.SyncTransforms();
    }
    static void Wait(int n){for(int i=0;i<n;i++)Tick();}
    static void Walk(int x,int z,int n=1){for(int i=0;i<n;i++){Set("nextGridStep",0f);Set("queuedGridDirection",new Vector3(x,0,z));Tick();}}
    static void Switch(){Set("switchRequested",true);Tick();}
    static void Travel(float x,int max=250){for(int i=0;i<max&&Mathf.Abs(body.position.x-x)>.06f;i++)Tick(new Vector2(Mathf.Sign(x-body.position.x),0));Check(Mathf.Abs(body.position.x-x)<.12f,"platform travel to "+x);}
    static void CheckGridBypass(int stage)
    {
        var start=Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z));
        var target=(Transform)Get("levelExit");var goal=Vector2Int.RoundToInt(new Vector2(target.position.x,target.position.z));
        var seen=new HashSet<Vector2Int>{start};var queue=new Queue<Vector2Int>();queue.Enqueue(start);
        while(queue.Count>0&&seen.Count<1500)
        {
            var cell=queue.Dequeue();if(cell==goal)throw new Exception("plain grid bypass stage "+stage);
            foreach(var step in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
            {
                var next=cell+step;if(next.x< -6||next.x>16||next.y< -5||next.y>16||seen.Contains(next))continue;
                var point=new Vector3(next.x,.7f,next.y);
                if(!(bool)Call("HasSupport",point))continue;
                var args=new object[]{point,null,null};
                if((bool)typeof(PrototypePlayer).GetMethod("HasObstacle",Flags).Invoke(player,args))continue;
                seen.Add(next);queue.Enqueue(next);
            }
        }
        Debug.Log("LEARNING_GRID_BYPASS_BLOCKED "+stage+" explored="+seen.Count);
    }
    static void Test()
    {
        try
        {
            int stage=SessionState.GetInt("LearningFiveTest",1);
            if(SceneManager.GetActiveScene().name!=$"Learning{stage:00}"){EditorApplication.delayCall+=Test;return;}
            player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();player.enabled=false;
            if(Get("platformBody")==null)Call("Start");body=(Rigidbody2D)Get("platformBody");grid=player.GetComponent<Rigidbody>();Physics2D.simulationMode=SimulationMode2D.Script;Physics.SyncTransforms();
            Check(!(bool)Get("requireAllGatesAtExit")&&Get("exitGate")==null,"exit is arrival only stage "+stage);
            CheckGridBypass(stage);
            if(stage==1)
            {
                Walk(1,0,2);Walk(1,0);Check(grid.position.x==3||grid.position.x==2,"gap approached");
                // Walking into the gap starts a fall: rewind it, then take the actual jumping route.
                Set("resetRequested",true);Tick();Walk(1,0,2);Switch();Wait(15);Tick(Vector2.right,true);for(int i=0;i<31;i++)Tick(Vector2.right);Wait(30);
                Check(body.position.x>4&&body.position.y>3.7f,"jump crossed gap");Switch();Check(player.Mode==PlayerMode.Grid,"return to grid");
                for(int n=0;n<20&&grid.position.x<7;n++)Walk(1,0);Walk(0,1,3);Tick();
            }
            if(stage==2)
            {
                Check(!UnityEngine.Object.FindObjectOfType<PrototypePressureGate>().IsOpen,"shutter initially closed");
                Walk(1,0,4);Check(UnityEngine.Object.FindObjectOfType<PrototypePressureGate>().IsOpen,"real pulling reaches contact");
                Set("undoRequested",true);Tick();Check(!UnityEngine.Object.FindObjectOfType<PrototypePressureGate>().IsOpen,"undo releases contact");
                Walk(1,0,4);Walk(1,0,5);Tick();
            }
            if(stage==3||stage==4)
            {
                Walk(1,0,stage==3?7:5);
                var flowers=(Array)Get("flowers");var flower=flowers.GetValue(0);var ft=flower.GetType();
                Check((int)ft.GetProperty("Extension").GetValue(flower)>0,"real player extends bridge");
                if(stage==4)
                {
                    Walk(0,-1,2);Walk(-1,0); // actor (6,3), below tip
                    Walk(0,1,2);Check((int)ft.GetProperty("Extension").GetValue(flower)>6,"real pushing raises tip");
                    Walk(0,-1,2);
                }
                else Walk(0,-1);
                for(int n=0;n<30&&grid.position.x>-4;n++)Walk(-1,0);Walk(0,1,2);Walk(1,0,3);
                Check(grid.position.x==-1&&grid.position.z==5,"left abutment reachable after setup");
                Switch();Wait(15);
                if(stage==3){Travel(7.9f);Tick(Vector2.right,true);for(int n=0;n<33;n++)Tick(Vector2.right);Wait(25);Travel(11);Wait(15);Switch();Check(player.Mode==PlayerMode.Grid,"bridge reaches far bank");Walk(0,1,3);Tick();}
                else {Travel(5.9f);Tick(Vector2.right,true);for(int i=0;i<33;i++)Tick(Vector2.right);Wait(25);Check(body.position.x>8&&body.position.y>6.7f,"raised tip reaches high bank");Switch();Check(player.Mode==PlayerMode.Grid,"high bank return");for(int n=0;n<20&&grid.position.x<10;n++)Walk(1,0);Walk(0,1,3);Tick();}
            }
            if(stage==5)
            {
                Switch();Wait(15);Travel(3);Wait(15);Check(player.GetComponent<PrototypeWaterLevel>().Simulation!=null,"blue interior exists");
                for(int i=0;i<125;i++)Tick(Vector2.down);
                Check(body.position.y<4,"blue allows deliberate descent");
                for(int i=0;i<33;i++)Tick(Vector2.right);
                for(int i=0;i<160;i++)Tick(Vector2.up);Tick();
            }
            Check((bool)Get("levelComplete"),"stage "+stage+" actual route completes");
            Set("undoRequested",true);Tick();Check(!(bool)Get("levelComplete"),"undo leaves completion stage "+stage);
            Set("resetRequested",true);Tick();Check(!(bool)Get("levelComplete")&&player.Mode==PlayerMode.Grid,"restart restores stage "+stage);
            Debug.Log("LEARNING_STAGE_PASSED "+stage);
            if(stage<5){SessionState.SetInt("LearningFiveTest",stage+1);SceneManager.LoadScene($"Learning{stage+1:00}");EditorApplication.delayCall+=Test;}
            else{SessionState.SetInt("LearningFiveTest",0);Debug.Log("LEARNING_FIVE_PASSED");EditorApplication.Exit(0);}
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
