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
    static PrototypePlayer player;static Rigidbody2D body;static Rigidbody grid;static bool mirror;
    static ValidateLearningNextFive(){EditorApplication.playModeStateChanged+=OnPlay;}
    public static void Run(){BuildLearningNextFive.Build();SessionState.SetInt("LearningNextTest",6);EditorApplication.isPlaying=true;}
    static void OnPlay(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetInt("LearningNextTest",0)>0)EditorApplication.delayCall+=Test;}
    static object Get(string n)=>typeof(PrototypePlayer).GetField(n,Flags).GetValue(player);
    static void Set(string n,object v)=>typeof(PrototypePlayer).GetField(n,Flags).SetValue(player,v);
    static object Call(string n,params object[] a)=>typeof(PrototypePlayer).GetMethod(n,Flags).Invoke(player,a);
    static object Paper(int i=0)=>((Array)Get("flowers")).GetValue(i);
    static object PaperGet(string n,int i=0)=>Paper(i).GetType().GetProperty(n).GetValue(Paper(i));
    static object PaperCall(string n,params object[] args)=>Paper().GetType().GetMethod(n).Invoke(Paper(),args);
    static int Count(object value){int count=0;foreach(var _ in (IEnumerable)value)count++;return count;}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message+" position="+grid.position+" platform="+body.position);Debug.Log("LEARNING_R2_PASS "+message);}
    static int X(int x)=>mirror?1-x:x;
    static Vector2Int World(Vector2Int point)=>new Vector2Int(X(point.x),point.y);
    static void Tick(Vector2 input=default,bool jump=false)
    {
        Set("moveInput",input);Set("waitForMoveRelease",false);Set("jumpRequested",jump);Call("FixedUpdate");Physics2D.Simulate(.02f);if(player.Mode==PlayerMode.Platform)Call("CopyPlatformPosition");Physics.SyncTransforms();
    }
    static void Wait(int n){for(int i=0;i<n;i++)Tick();}
    static void Hold(Vector2 input,int n){for(int i=0;i<n;i++)Tick(input);}
    static void WalkRaw(Vector2Int step){Set("nextGridStep",0f);Set("queuedGridDirection",new Vector3(step.x,0,step.y));Tick();}
    static void Walk(int x,int z,int n=1){for(int i=0;i<n;i++)WalkRaw(new Vector2Int(mirror?-x:x,z));}
    static void Switch(){Set("switchRequested",true);Tick();}
    static void Palette(int count){for(int i=0;i<count;i++){Set("fanhuaInteractionRequested",true);Tick();}}
    static void Travel(float x,int max=250)
    {for(int i=0;i<max&&!(bool)Get("levelComplete")&&Mathf.Abs(body.position.x-x)>.06f;i++)Tick(new Vector2(Mathf.Sign(x-body.position.x),0));Check((bool)Get("levelComplete")||Mathf.Abs(body.position.x-x)<.12f,"platform travel to "+x);}
    static void SwimTo(Vector2 point,int max=250)
    {
        for(int i=0;i<max&&!(bool)Get("levelComplete")&&Vector2.Distance(body.position,point)>.07f;i++)
        {var d=point-body.position;Tick(new Vector2(Mathf.Abs(d.x)<.04f?0:Mathf.Sign(d.x),Mathf.Abs(d.y)<.04f?0:Mathf.Sign(d.y)));}
        Check((bool)Get("levelComplete")||Vector2.Distance(body.position,point)<.15f,"swim target "+point);
    }
    static bool FreeCell(Vector2Int point)
    {
        if(point.x< -9||point.x>15||point.y< -3||point.y>17)return false;
        var position=new Vector3(point.x,.7f,point.y);if(!(bool)Call("HasSupport",position))return false;
        return !(bool)typeof(PrototypePlayer).GetMethod("HasObstacle",Flags).Invoke(player,new object[]{position,null,null});
    }
    static bool PullEdge(Vector2Int at,Vector2Int step)
    {
        foreach(var paper in (Array)Get("flowers"))if((bool)paper.GetType().GetMethod("IsAtPullEdge").Invoke(paper,new object[]{at,step}))return true;
        return false;
    }
    static bool PushEdge(Vector2Int at,Vector2Int step)
    {
        foreach(var paper in (Array)Get("flowers"))if((bool)paper.GetType().GetMethod("TryPush").Invoke(paper,new object[]{at,step,(LayerMask)1,player.GetComponent<Collider>(),false}))return true;
        return false;
    }
    // Plan only free walking; every returned edge is replayed through the real grid movement.
    static void Move(int x,int z)
    {
        var goal=World(new Vector2Int(x,z));var start=Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z));
        var queue=new Queue<Vector2Int>();var parent=new Dictionary<Vector2Int,Vector2Int>{{start,start}};queue.Enqueue(start);
        while(queue.Count>0&&!parent.ContainsKey(goal))
        {
            var at=queue.Dequeue();
            foreach(var step in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
            {var next=at+step;if(parent.ContainsKey(next)||!FreeCell(next)||PullEdge(at,step)||PushEdge(at,step))continue;parent[next]=at;queue.Enqueue(next);}
        }
        Check(parent.ContainsKey(goal),"free walking route to "+goal);
        var path=new List<Vector2Int>();for(var at=goal;at!=start;at=parent[at])path.Add(at);path.Reverse();
        foreach(var next in path){var at=Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z));WalkRaw(next-at);if(Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z))!=next)throw new Exception("Free walk replay failed "+next);}
    }
    // Same geometry, support, snapshot, and actor movement as the player's E+direction branch.
    static void EditStrip(int dz)
    {
        var at=Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z));var step=new Vector2Int(0,dz);var next=at+step;
        Check((bool)Call("HasSupport",new Vector3(next.x,.7f,next.y)),"strip edit actor support");
        var args=new object[]{at,step,(LayerMask)1,player.GetComponent<Collider>(),false};
        Check((bool)PaperCall("TryShiftStrip",args),"E edit available: "+PaperGet("LastEditFailure"));
        var before=Call("CaptureState");args[4]=true;Check((bool)PaperCall("TryShiftStrip",args),"E edit applies");
        var history=Get("history");history.GetType().GetMethod("Push").Invoke(history,new[]{before});if((bool)PaperGet("LastEditMovesActor"))grid.position=new Vector3(next.x,.7f,next.y);Call("EndAction");Call("RefreshGates");Physics.SyncTransforms();
    }
    static void ExpectEnd(int x){Check((Vector2Int)PaperGet("EndCell")==World(new Vector2Int(x,4)),"paper endpoint "+x);}
    static void Reset(){Set("resetRequested",true);Tick();}
    static void Shortcuts(int stage)
    {
        // A supported setup position is not an airborne launch pad in platform mode.
        Move(stage==10?8:6,stage==10||stage==6?4:6);Switch();Hold(Vector2.up,40);Wait(80);
        Check(!(bool)Get("levelComplete"),"unbuilt map cannot be cleared by switching/falling");Reset();
        if(stage==6)
        {
            Move(6,6);Walk(0,1);Wait(60);
            Check(!(bool)Get("levelComplete"),"unsupported step cannot bypass paper to exit");Reset();
        }
        if(stage==10)
        {
            // Attack the exit from the best existing solid ledge, without any paper.
            foreach(float launch in new[]{4.8f,5f,5.2f,5.4f,5.5f})
            {
                Move(5,4);Switch();Wait(15);Travel(launch);Tick(Vector2.right,true);Hold(Vector2.right,70);Wait(10);
                Check(!(bool)Get("levelComplete"),"bare ledge jump cannot bypass the final paper from "+launch);Reset();
            }
        }
        // Probe the strongest quick-release shortcut, with blue above red and no shaping.
        Palette(3);Walk(1,0);ExpectEnd(2);Switch();Switch();
        if(player.Mode==PlayerMode.Grid)Walk(1,0,6);
        var end=(Vector2Int)PaperGet("EndCell");int canonical=mirror?1-end.x:end.x;
        Check(canonical< (stage==10?7:6)&&!(bool)Get("levelComplete"),"early release and straight pull do not cross all combs");Reset();
    }
    static void Challenge(int stage)
    {
        if(mirror){Palette(1);Check(PaperGet("PaletteHint").ToString().StartsWith("B"),"leftward blue/yellow chosen before expansion");}
        if(stage==6)
        {
            var pillar=GameObject.Find("Upper comb").GetComponent<BoxCollider>();
            Check(Mathf.Abs(pillar.bounds.min.z-4.5f)<.001f,"first pillar aligned to grid edge");
            Walk(1,0);ExpectEnd(2);
            Walk(1,0);ExpectEnd(2); // A blocked pull must not move the actor or paper into the pillar.
            Check(Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z))==new Vector2Int(3,4),"blocked pull stays on its grid cell");
            Move(2,6);Walk(0,-1);Move(3,4);Walk(1,0,3);ExpectEnd(5);
            Move(5,5);Check((bool)PaperCall("TryShiftStrip",new Vector2Int(5,5),Vector2Int.up,(LayerMask)1,player.GetComponent<Collider>(),false),"tip can straighten without moving the earlier run");
            // The proposed blue corner reaches this point, outside the old .44
            // cell-centre overlap box. It must reject both preview and apply.
            var corner=GameObject.CreatePrimitive(PrimitiveType.Cube);corner.name="Sloping corner regression obstacle";
            corner.transform.position=new Vector3(5.48f,.5f,5.4f);corner.transform.localScale=new Vector3(.02f,1,.02f);Physics.SyncTransforms();
            var beforeCorner=PaperCall("Capture");
            Check(!(bool)PaperCall("TryShiftStrip",new Vector2Int(5,5),Vector2Int.up,(LayerMask)1,player.GetComponent<Collider>(),false),"continuous corner blocks preview");
            Check(!(bool)PaperCall("TryShiftStrip",new Vector2Int(5,5),Vector2Int.up,(LayerMask)1,player.GetComponent<Collider>(),true),"continuous corner blocks apply");
            var beforeOffsets=(IDictionary)beforeCorner.GetType().GetField("Offsets").GetValue(beforeCorner);
            var afterCorner=PaperCall("Capture");var afterOffsets=(IDictionary)afterCorner.GetType().GetField("Offsets").GetValue(afterCorner);
            foreach(DictionaryEntry pair in beforeOffsets)Check(Equals(pair.Value,afterOffsets[pair.Key]),"rejected edit leaves section "+pair.Key+" unchanged");
            UnityEngine.Object.DestroyImmediate(corner);Physics.SyncTransforms();
            Move(5,2);Walk(0,1);
            var pushed=PaperCall("Capture");var pushedOffsets=(IDictionary)pushed.GetType().GetField("Offsets").GetValue(pushed);
            Check((int)pushedOffsets[5]==0,"actual upward push from below lifts the tip locally");
            Check(grid.position.z==2,"actor stays clear of the sloping lower edge");
            Move(6,4);Walk(1,0);ExpectEnd(6);Move(7,4);EditStrip(1);
            Move(-1,5);Switch();Wait(15);Travel(0);SwimTo(new Vector2(1,4.65f));SwimTo(new Vector2(2,4));SwimTo(new Vector2(3,4));SwimTo(new Vector2(4,4));SwimTo(new Vector2(5,5));SwimTo(new Vector2(6,6));SwimTo(new Vector2(6,7));
            return;
        }
        Walk(1,0);ExpectEnd(2);
        Check(!(bool)PaperCall("CanSetEnd",World(new Vector2Int(5,4)),(LayerMask)1,player.GetComponent<Collider>()),"straight pull blocked by first comb");
        Move(2,6);Walk(0,-1);Check((int)((IDictionary)PaperCall("Capture").GetType().GetField("Offsets").GetValue(PaperCall("Capture")))[X(2)]==-1,"pushing from bonded blue side reshapes the pair");Move(3,4);Walk(1,0,2);ExpectEnd(4);
        Check(!(bool)PaperCall("CanSetEnd",World(new Vector2Int(5,4)),(LayerMask)1,player.GetComponent<Collider>()),"downward tip cannot cross lower comb");
        Move(4,5);
        Check((bool)PaperCall("TryShiftStrip",World(new Vector2Int(4,5)),Vector2Int.up,(LayerMask)1,player.GetComponent<Collider>(),false),"local tail lift leaves the first bend in place");
        EditStrip(1);
        if(stage==10)
        {
            Move(5,4);Walk(1,0,3);ExpectEnd(7);
            Check(!(bool)PaperCall("CanSetEnd",World(new Vector2Int(8,4)),(LayerMask)1,player.GetComponent<Collider>()),"third comb blocks skipping final bend");
            Move(8,4);EditStrip(-1);Move(8,4);Walk(1,0);ExpectEnd(8);
            Check((int)PaperGet("Extension")==10,"three-turn construction uses ten-cell budget");
            Move(-1,5);Switch();Wait(15);Travel(0);SwimTo(new Vector2(2,4));SwimTo(new Vector2(3,4));SwimTo(new Vector2(4,4.65f));SwimTo(new Vector2(5,5));SwimTo(new Vector2(6,4.65f));SwimTo(new Vector2(7,4));SwimTo(new Vector2(8.35f,4.4f));Hold(new Vector2(1,1),35);
        }
        else
        {
            Move(5,4);Walk(1,0,2);ExpectEnd(6);Move(7,4);EditStrip(1);EditStrip(1);
            Move(-1,5);Switch();Wait(15);Travel(X(0));SwimTo(new Vector2(X(1),4.65f));SwimTo(new Vector2(X(2),4));SwimTo(new Vector2(X(3),4));SwimTo(new Vector2(X(4),5));SwimTo(new Vector2(X(5),6.5f));SwimTo(new Vector2(X(6),7));
        }
    }
    static void Test()
    {
        try
        {
            int stage=SessionState.GetInt("LearningNextTest",6);if(SceneManager.GetActiveScene().name!=$"Learning{stage:00}"){EditorApplication.delayCall+=Test;return;}
            mirror=stage==8;player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();player.enabled=false;if(Get("platformBody")==null)Call("Start");body=(Rigidbody2D)Get("platformBody");grid=player.GetComponent<Rigidbody>();Physics2D.simulationMode=SimulationMode2D.Script;Physics.SyncTransforms();
            Check(!(bool)Get("requireAllGatesAtExit")&&Get("exitGate")==null,"arrival-only exit "+stage);Check(((Array)Get("flowers")).Length>0,"flower is present "+stage);Check(((PrototypeFallingBlock[])Get("fallingBlocks")).Length==0,"no standalone blue props "+stage);
            if(stage==6||stage==8||stage==10){Shortcuts(stage);Challenge(stage);Debug.Log("LEARNING_R2_REFERENCE_MECHANISM_RUNS "+stage+" "+(stage==6?6:7));}
            if(stage==7)
            {
                Move(2,1);Move(3,1);Walk(0,1);Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(3,3),"first curtain reshaped");
                Move(7,1);Move(8,1);Walk(0,1);Check((Vector2Int)PaperGet("EndCell",1)==new Vector2Int(8,3),"second curtain reshaped independently");
                Move(1,2);Switch();Wait(15);Travel(3.8f);Wait(15);Tick(Vector2.right,true);Hold(Vector2.right,27);Wait(20);Travel(8.8f);Wait(15);Tick(Vector2.right,true);Hold(Vector2.right,27);Wait(20);Travel(12);Tick();
            }
            if(stage==9)
            {
                Palette(3);Walk(1,0,3);ExpectEnd(4);Move(-1,3);Switch();Wait(80);
                var water=player.GetComponent<PrototypeWaterLevel>();bool caught=false;foreach(var stone in water.Simulation.StoneCells)if(stone==new Vector2Int(4,3))caught=true;
                Check(caught&&water.Simulation.TotalSpent>=4.99f,"the flower itself creates and drops gray steps");
                Travel(-.8f);Tick(Vector2.right,true);Hold(Vector2.right,28);Wait(25);Check(body.position.y>3.7f,"stand on left flower stone");Travel(1.9f);Tick(Vector2.right,true);Hold(Vector2.right,27);Wait(20);Check(body.position.y>3.7f,"stand on intermediate flower stone");Travel(4.2f);Wait(10);Tick(Vector2.right,true);Hold(Vector2.right,36);Wait(25);Switch();Check(player.Mode==PlayerMode.Grid,"return on high stone bank");Move(9,7);Tick();
            }
            Check((bool)Get("levelComplete"),"actual revised route completes "+stage);Set("undoRequested",true);Tick();Check(!(bool)Get("levelComplete"),"completion undo "+stage);Set("resetRequested",true);Tick();Check(player.Mode==PlayerMode.Grid&&!(bool)Get("levelComplete"),"reset restores "+stage);
            if(stage==7)Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(3,2)&&(Vector2Int)PaperGet("EndCell",1)==new Vector2Int(8,2),"both authored curtains restored");
            else Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(0,4),"folded paper restored");
            Debug.Log("LEARNING_R2_STAGE_PASSED "+stage);
            if(stage<10){SessionState.SetInt("LearningNextTest",stage+1);SceneManager.LoadScene($"Learning{stage+1:00}");EditorApplication.delayCall+=Test;}
            else{SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_REVISION_TWO_PASSED");EditorApplication.Exit(0);}
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
