using System;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ValidateLearningNextFive
{
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static PrototypePlayer player;static Rigidbody2D body;static Rigidbody grid;
    static ValidateLearningNextFive(){EditorApplication.playModeStateChanged+=OnPlay;}
    public static void Run(){BuildLearningNextFive.Build();
        for(int i=1;i<10;i++)
        {
            int current=SceneUtility.GetBuildIndexByScenePath($"Assets/Level/Learning15/Learning{i:00}.unity");
            int next=SceneUtility.GetBuildIndexByScenePath($"Assets/Level/Learning15/Learning{i+1:00}.unity");
            if(current<0||next!=current+1)throw new Exception("Learning navigation order is broken at "+i);
        }
        Debug.Log("LEARNING_NAVIGATION_01_10_ORDERED");
        SessionState.SetInt("LearningNextTest",6);EditorApplication.isPlaying=true;}
    static void OnPlay(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetInt("LearningNextTest",0)>0)EditorApplication.delayCall+=Test;}
    static object Get(string n)=>typeof(PrototypePlayer).GetField(n,Flags).GetValue(player);
    static void Set(string n,object v)=>typeof(PrototypePlayer).GetField(n,Flags).SetValue(player,v);
    static object Call(string n,params object[] a)=>typeof(PrototypePlayer).GetMethod(n,Flags).Invoke(player,a);
    static object Flower=>((Array)Get("flowers")).GetValue(0);
    static object FlowerGet(string n)=>Flower.GetType().GetProperty(n).GetValue(Flower);
    static int Count(object value){int count=0;foreach(var _ in (IEnumerable)value)count++;return count;}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message+" position="+grid.position+" platform="+body.position);Debug.Log("LEARNING_NEXT_PASS "+message);}
    static void Tick(Vector2 input=default,bool jump=false)
    {
        Set("moveInput",input);Set("waitForMoveRelease",false);Set("jumpRequested",jump);Call("FixedUpdate");Physics2D.Simulate(.02f);if(player.Mode==PlayerMode.Platform)Call("CopyPlatformPosition");Physics.SyncTransforms();
    }
    static void Wait(int n){for(int i=0;i<n;i++)Tick();}
    static void Hold(Vector2 input,int n){for(int i=0;i<n;i++)Tick(input);}
    static void Walk(int x,int z,int n=1){for(int i=0;i<n;i++){Set("nextGridStep",0f);Set("queuedGridDirection",new Vector3(x,0,z));Tick();}}
    static void Switch(){Set("switchRequested",true);Tick();}
    static void Travel(float x,int max=250){for(int i=0;i<max&&!(bool)Get("levelComplete")&&Mathf.Abs(body.position.x-x)>.06f;i++)Tick(new Vector2(Mathf.Sign(x-body.position.x),0));Check((bool)Get("levelComplete")||Mathf.Abs(body.position.x-x)<.12f,"platform travel to "+x);}
    static void CheckGridBypass(int stage)
    {
        var start=Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z));var target=(Transform)Get("levelExit");var goal=Vector2Int.RoundToInt(new Vector2(target.position.x,target.position.z));
        var seen=new HashSet<Vector2Int>{start};var queue=new Queue<Vector2Int>();queue.Enqueue(start);
        while(queue.Count>0&&seen.Count<1500)
        {
            var cell=queue.Dequeue();if(cell==goal)throw new Exception("plain grid bypass stage "+stage);
            foreach(var step in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
            {
                var next=cell+step;if(next.x< -7||next.x>17||next.y< -5||next.y>18||seen.Contains(next))continue;
                var point=new Vector3(next.x,.7f,next.y);if(!(bool)Call("HasSupport",point))continue;
                var args=new object[]{point,null,null};if((bool)typeof(PrototypePlayer).GetMethod("HasObstacle",Flags).Invoke(player,args))continue;
                seen.Add(next);queue.Enqueue(next);
            }
        }
        Debug.Log("LEARNING_NEXT_GRID_BYPASS_BLOCKED "+stage+" explored="+seen.Count);
    }
    static void Test()
    {
        try
        {
            int stage=SessionState.GetInt("LearningNextTest",6);
            if(SceneManager.GetActiveScene().name!=$"Learning{stage:00}"){EditorApplication.delayCall+=Test;return;}
            player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();player.enabled=false;if(Get("platformBody")==null)Call("Start");body=(Rigidbody2D)Get("platformBody");grid=player.GetComponent<Rigidbody>();Physics2D.simulationMode=SimulationMode2D.Script;Physics.SyncTransforms();
            Check(!(bool)Get("requireAllGatesAtExit")&&Get("exitGate")==null,"arrival-only exit stage "+stage);CheckGridBypass(stage);
            var water=player.GetComponent<PrototypeWaterLevel>();
            if(stage==6)
            {
                Switch();Wait(100);Check(water.Simulation.Depth(new Vector2Int(5,7))>.99f,"falling blue stacks to upper chamber");
                Travel(3);Wait(15);Hold(Vector2.down,120);Check(body.position.y<2.5f,"dive into connecting passage");Hold(Vector2.right,33);Hold(Vector2.up,160);Tick();
            }
            if(stage==7)
            {
                Check((Vector2Int)FlowerGet("EndCell")==new Vector2Int(3,2),"authored red-yellow curtain starts unfolded");
                Walk(1,0,2);Walk(0,-1);Walk(1,0);Walk(0,1);
                Check((Vector2Int)FlowerGet("EndCell")==new Vector2Int(3,3),"real player lifts red-yellow tip");
                Set("undoRequested",true);Tick();Check((Vector2Int)FlowerGet("EndCell")==new Vector2Int(3,2),"undo restores dangerous tip");Walk(0,1);
                Walk(-1,0,2);Switch();Wait(20);Travel(3.8f);Wait(20);Check(body.position.y<1.1f,"lower sill reached below safe face");
                Tick(Vector2.right,true);Hold(Vector2.right,30);Wait(20);Travel(7);Tick();
            }
            if(stage==8)
            {
                // Skip support: the three loose blue cells must fall away, rather than forming an invisible route.
                Walk(0,-1);for(int i=0;i<25&&grid.position.x>-4;i++)Walk(-1,0);Walk(0,1,2);Walk(1,0,3);Switch();Wait(115);
                Check(water.Simulation.TotalLost>2.99f&&!(bool)Get("levelComplete"),"without yellow support loose blue falls out");
                Set("resetRequested",true);Tick();Check(water.Simulation==null,"restart restores unreleased material");
                Walk(1,0,5);Check((Vector2Int)FlowerGet("EndCell")==new Vector2Int(6,4),"real pull places yellow support under falling blue");
                Walk(0,-1);for(int i=0;i<25&&grid.position.x>-4;i++)Walk(-1,0);Walk(0,1,2);Walk(1,0,3);Switch();Wait(100);
                Check(water.Simulation.Depth(new Vector2Int(6,8))>.99f,"yellow-supported blue stack reaches outlet");
                Travel(6);Hold(Vector2.up,90);Tick();
            }
            if(stage==9)
            {
                // Unaligned blue cannot create the missing step by merely switching views.
                Switch();Wait(115);Check(water.Simulation.TotalSpent==0&&Count(water.Simulation.StoneCells)==0&&!(bool)Get("levelComplete"),"unaligned blue cannot create a gray step");
                Set("resetRequested",true);Tick();
                Walk(1,0,2);Walk(0,1,4);Walk(1,0);Check(((PrototypeFallingBlock[])Get("fallingBlocks"))[0].CurrentState.Position==new Vector2(4,7),"real push aligns blue above red");
                Walk(-1,0);Walk(0,-1,4);Walk(-1,0);Switch();Wait(90);
                Check(water.Simulation.TotalSpent>.99f&&Count(water.Simulation.StoneCells)==1,"one blue plus one red creates one stone");
                bool landed=false;foreach(var stone in water.Simulation.StoneCells)if(stone==new Vector2Int(4,3))landed=true;Check(landed,"stone falls onto physical catch");
                Travel(1.9f);Tick(Vector2.right,true);Hold(Vector2.right,30);Wait(15);Travel(4.2f);Wait(10);Check(body.position.y>3.7f,"stone is a playable intermediate step");
                Tick(Vector2.right,true);Hold(Vector2.right,36);Wait(30);Check(body.position.x>6.7f&&body.position.y>4.7f,"stone jump reaches raised bank");Switch();Check(player.Mode==PlayerMode.Grid,"raised bank permits mode return");for(int i=0;i<8&&grid.position.x<9;i++)Walk(1,0);Walk(0,1,2);Tick();
            }
            if(stage==10)
            {
                int red=Count(FlowerGet("FireCells"));Check(red>0&&Count(FlowerGet("BrokenFireCells"))==0,"upper red starts intact in grid");Switch();Wait(35);
                Check(Count(FlowerGet("BrokenFireCells"))==red&&Count(FlowerGet("FireCells"))==0,"blue release clears unsupported red");
                Check(water.Simulation.TotalSpent==0&&Count(water.Simulation.StoneCells)==0,"reverse order does not produce stone");
                Set("undoRequested",true);Tick();Check(player.Mode==PlayerMode.Grid&&Count(FlowerGet("BrokenFireCells"))==0,"undo restores red and unreleased blue");Switch();Wait(35);
                Travel(-.8f);Tick(Vector2.right,true);Hold(Vector2.right,46);Wait(25);Check(body.position.x>2.7f&&body.position.y>4.7f,"cleared red allows low-roof crossing");Switch();Check(player.Mode==PlayerMode.Grid,"return on far bank");for(int i=0;i<8&&grid.position.x<5;i++)Walk(1,0);Walk(0,1);Tick();
            }
            Check((bool)Get("levelComplete"),"actual route completes stage "+stage);
            Set("undoRequested",true);Tick();Check(!(bool)Get("levelComplete"),"undo exits completion stage "+stage);Set("resetRequested",true);Tick();Check(!(bool)Get("levelComplete")&&player.Mode==PlayerMode.Grid,"restart restores initial mode stage "+stage);
            if(stage==7||stage==10)Check((Vector2Int)FlowerGet("EndCell")==player.GetComponent<LearningPaperStart>().end,"restart restores authored paper stage "+stage);
            Debug.Log("LEARNING_NEXT_STAGE_PASSED "+stage);
            if(stage<10){SessionState.SetInt("LearningNextTest",stage+1);SceneManager.LoadScene($"Learning{stage+1:00}");EditorApplication.delayCall+=Test;}
            else{SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_NEXT_FIVE_PASSED");EditorApplication.Exit(0);}
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
