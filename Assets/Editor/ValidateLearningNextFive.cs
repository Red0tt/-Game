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
    public static void RunSeven(){BuildLearningNextFive.BuildSeven();SessionState.SetBool("OnlySeven",true);SessionState.SetInt("LearningNextTest",7);EditorApplication.isPlaying=true;}
    public static void RunEight(){BuildLearningEightRework.Build();SessionState.SetBool("OnlyEight",true);SessionState.SetInt("LearningNextTest",8);EditorApplication.isPlaying=true;}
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
        var position=new Vector3(point.x,grid.position.y,point.y);if(!(bool)Call("HasSupport",position))return false;
        var args=new object[]{position,null,null};
        bool obstacle=(bool)typeof(PrototypePlayer).GetMethod("HasObstacle",Flags).Invoke(player,args);
        return !obstacle&&args[1]==null&&args[2]==null;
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
        foreach(var next in path){var at=Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z));WalkRaw(next-at);if(Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z))!=next)throw new Exception("Free walk replay failed "+next+" actual "+grid.position);}
    }
    // Same geometry, support, snapshot, and actor movement as the player's E+direction branch.
    static void EditStrip(int dz,int index=0)
    {
        var at=Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z));var step=new Vector2Int(0,dz);var next=at+step;
        Check((bool)Call("HasSupport",new Vector3(next.x,.7f,next.y)),"strip edit actor support");
        var args=new object[]{at,step,(LayerMask)1,player.GetComponent<Collider>(),false};
        var paper=Paper(index);var edit=paper.GetType().GetMethod("TryShiftStrip");
        Check((bool)edit.Invoke(paper,args),"E edit available: "+PaperGet("LastEditFailure",index));
        var before=Call("CaptureState");args[4]=true;Check((bool)edit.Invoke(paper,args),"E edit applies");
        var history=Get("history");history.GetType().GetMethod("Push").Invoke(history,new[]{before});if((bool)PaperGet("LastEditMovesActor",index))grid.position=new Vector3(next.x,.7f,next.y);Call("EndAction");Call("RefreshGates");Physics.SyncTransforms();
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
    static void Conflict()
    {
        var water=player.GetComponent<PrototypeWaterLevel>();
        Vector2 Box(string name){var p=GameObject.Find("Yellow block "+name).GetComponent<PrototypePushBox>().Position;return new Vector2(p.x,p.z);}
        int StoneHeight(){foreach(var stone in water.Simulation.StoneCells)if(stone.x==0)return stone.y;throw new Exception("F gray material missing");}
        void OpenAndPark(int pushes=4)
        {
            Walk(1,0,2);Check(Box("A")==new Vector2(-4,2),"A opens first gate but remains needed later");
            Move(-3,2);Walk(1,0,pushes);
        }
        void Catch(bool low=false)
        {
            Move(0,-1);Walk(-1,0);
            Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(0,-1),"C catcher expands without recovery");
            if(low){Move(0,1);EditStrip(-1);}
        }
        void MountB(int settle=60)
        {
            Move(1,2);Switch();Wait(10);Tick(Vector2.right,true);Hold(Vector2.right,12);Wait(settle);
            Switch();Check(player.Mode==PlayerMode.Grid&&grid.position.x==2&&grid.position.z==3,"B gives access to its north pushing stance");
        }
        void OpenSecond()
        {Walk(0,-1);Check(Box("B")==new Vector2(2,1),"B now holds second gate open");}
        void TransportA()
        {
            Move(-4,3);Walk(0,-1,4);Check(Box("A")==new Vector2(-4,-2),"A leaves first plate for transport");
            Move(-5,-2);Walk(1,0,8);
        }
        // Wrong order: moving A early closes the only gate through which B can be pushed.
        Walk(1,0,2);Move(-4,3);Walk(0,-1);Move(-3,2);Walk(1,0);
        Check(Box("B")==new Vector2(-2,2),"early A removal blocks B transport");Reset();
        // A plausible extra push removes the accessible north stance.
        OpenAndPark(5);Check(Box("B")==new Vector2(3,2)&&!FreeCell(new Vector2Int(3,3)),"B overshoot loses the north pushing stance");Reset();
        // A local success (mounting B) can spend too much global falling time.
        OpenAndPark();MountB(160);Check(StoneHeight()==-2,"unprepared F settles in A transport lane");OpenSecond();TransportA();
        Check(Box("A")==new Vector2(-1,-2)&&!(bool)Get("levelComplete"),"late unprepared run physically blocks A");Reset();
        // Catching the material is insufficient if the yellow band occupies the transport row.
        OpenAndPark();Catch(true);MountB(160);Check(StoneHeight()>-2,"low C still catches the falling gray");OpenSecond();TransportA();
        Check(Box("A")==new Vector2(-1,-2),"low catcher blocks A despite catching F");Reset();
        // Freezing is global: an early pause can preserve an obstruction in the upper corridor.
        OpenAndPark();Catch();MountB(20);Check(StoneHeight()==2&&!FreeCell(new Vector2Int(0,2)),"early pause freezes F in the return corridor");
        Wait(100);Check(StoneHeight()==2,"grid planning does not advance falling material");
        Switch();Wait(45);Switch();Check(StoneHeight()==1,"resuming lets F clear the return corridor onto C");Reset();
        // Reference route, using real push, jump, switch and paper inputs.
        OpenAndPark();Check(Box("B")==new Vector2(2,2),"B parked at temporary step");Catch();MountB();OpenSecond();
        Check(water.Simulation.HasSupport(new Vector2Int(-4,3)),"independent yellow A supports simulation materials");
        TransportA();Check(Box("A")==new Vector2(4,-2),"A travels under caught material to final step");
        Switch();Wait(60);Check(StoneHeight()==1,"C preserves transport clearance");
        Check(water.Simulation.HasSupport(new Vector2Int(4,-1))&&!water.Simulation.HasSupport(new Vector2Int(-4,3)),"yellow support follows the moved A without leaving a ghost support");
        Travel(2.8f);Tick(Vector2.right,true);Hold(Vector2.right,15);Wait(25);Travel(4.1f);Wait(40);
        Tick(Vector2.right,true);Hold(Vector2.right,23);Wait(20);
    }
    static void BorrowRoute()
    {
        HashSet<Vector2Int> Reachable()
        {
            var start=Vector2Int.RoundToInt(new Vector2(grid.position.x,grid.position.z));
            var seen=new HashSet<Vector2Int>{start};var queue=new Queue<Vector2Int>();queue.Enqueue(start);
            while(queue.Count>0)
            {
                var at=queue.Dequeue();foreach(var step in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
                {var next=at+step;if(seen.Contains(next)||!FreeCell(next)||PullEdge(at,step)||PushEdge(at,step))continue;seen.Add(next);queue.Enqueue(next);}
            }
            return seen;
        }
        Check(!Reachable().Contains(new Vector2Int(4,6)),"near bank and island have no bare grid walking connection");
        Walk(1,0);ExpectEnd(2);Move(2,6);Switch();Wait(20);SwimTo(new Vector2(2.2f,5.48f));
        Tick(Vector2.right,true);Hold(Vector2.right,24);Switch();
        Check(player.Mode==PlayerMode.Grid&&grid.position.x>=4,"short approach can reach the island but leaves its tip behind");
        bool noContact=true;
        foreach(var at in Reachable())
        {
            noContact &= (int)PaperCall("DistanceTo",at)>1;
            foreach(var step in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})noContact &= !PullEdge(at,step);
        }
        Check(noContact,"every early island stance is out of edit and pull reach of the short paper");
        Move(10,6);Switch();Tick(Vector2.right,true);Hold(Vector2.right,55);Wait(50);
        Check(!(bool)Get("levelComplete"),"far work floor alone cannot jump into the high exit");Reset();
        Walk(1,0,3);ExpectEnd(4);Walk(1,0);ExpectEnd(4);
        Check(grid.position.x==5&&grid.position.z==4,"near bank pull stops before the unsupported setup gap");
Move(4,3);Walk(0,1);
        Check((int)PaperGet("Extension")==4,"entry tip raised within budget");
        Move(-1,5);Switch();Wait(15);Travel(0);
        SwimTo(new Vector2(1,5));SwimTo(new Vector2(2,5));SwimTo(new Vector2(3,5.4f));SwimTo(new Vector2(4,6));
        Tick(Vector2.right,true);Hold(Vector2.right,9);Switch();
        Check(player.Mode==PlayerMode.Grid,"paper route reaches the island workshop");
        Move(5,6);Walk(1,0);ExpectEnd(5);Walk(1,0);ExpectEnd(5);
        Check(grid.position.x==6&&grid.position.z==6,"high pull stance is blocked by the low passage roof");
        Move(5,7);EditStrip(-1);
        Move(6,5);Walk(1,0,3);ExpectEnd(8);Move(9,4);Walk(1,0);ExpectEnd(9);
        Check((int)PaperGet("Extension")==10,"retaining entry hump spends full budget");
        Move(9,3);Check(!Reachable().Contains(new Vector2Int(4,7)),"extended blue band blocks the grid return route to the island");var beforeBudget=PaperCall("Capture");int historyBefore=Count(Get("history"));Walk(0,1);
        Check((int)PaperGet("Extension")==10&&PaperGet("LastEditFailure").ToString()=="形变所需长度超过10格","retained entry hump blocks exit rise with explicit length feedback");
        var prior=(IDictionary)beforeBudget.GetType().GetField("Offsets").GetValue(beforeBudget);
        var afterBudget=PaperCall("Capture");var after=(IDictionary)afterBudget.GetType().GetField("Offsets").GetValue(afterBudget);
        foreach(DictionaryEntry offset in prior)Check(Equals(offset.Value,after[offset.Key]),"budget rejection preserves strip "+offset.Key);
        Check(Count(Get("history"))==historyBefore,"budget rejection adds no undo entry");
        Move(10,6);Switch();Wait(15);SwimTo(new Vector2(9,5));SwimTo(new Vector2(8,5));SwimTo(new Vector2(7,5));SwimTo(new Vector2(6,5));
        SwimTo(new Vector2(5,5.4f));SwimTo(new Vector2(4,6));Tick(Vector2.up,true);Hold(Vector2.up,12);Switch();
        Check(player.Mode==PlayerMode.Grid,"return through blue paper to the island operating side");
        Move(4,7);EditStrip(-1);
        Check((int)PaperGet("Extension")==8,"reworking the entry hump frees two units");
        Move(5,6);Switch();Wait(15);SwimTo(new Vector2(6,5));SwimTo(new Vector2(7,5));SwimTo(new Vector2(9,5));Tick(Vector2.up,true);Hold(Vector2.up,12);Switch();
        Check(player.Mode==PlayerMode.Grid,"reshaped paper returns to the far workshop");
        Move(9,3);Walk(0,1);
        Check((int)PaperGet("Extension")==9,"flattened entry funds the final rise");
        Move(10,6);Switch();Wait(5);
        SwimTo(new Vector2(9.2f,6.48f));Tick(Vector2.right,true);Hold(Vector2.right,28);Wait(20);
    }
    static void Test()
    {
        try
        {
            int stage=SessionState.GetInt("LearningNextTest",6);if(SceneManager.GetActiveScene().name!=$"Learning{stage:00}"){EditorApplication.delayCall+=Test;return;}
            mirror=false;player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();player.enabled=false;if(Get("platformBody")==null)Call("Start");body=(Rigidbody2D)Get("platformBody");grid=player.GetComponent<Rigidbody>();Physics2D.simulationMode=SimulationMode2D.Script;Physics.SyncTransforms();
            Check(stage==7?Get("exitGate")!=null:!(bool)Get("requireAllGatesAtExit")&&Get("exitGate")==null,"exit contract "+stage);Check(((Array)Get("flowers")).Length>0,"flower is present "+stage);Check(((PrototypeFallingBlock[])Get("fallingBlocks")).Length==(stage==7?1:0),"authored blue sources "+stage);
            if(stage==6||stage==10){Shortcuts(stage);Challenge(stage);Debug.Log("LEARNING_R2_REFERENCE_MECHANISM_RUNS "+stage+" "+(stage==6?6:7));}
            if(stage==7)Conflict();
            if(stage==8)BorrowRoute();
            if(stage==9)
            {
                Palette(3);Walk(1,0,3);ExpectEnd(4);Move(-1,3);Switch();Wait(80);
                var water=player.GetComponent<PrototypeWaterLevel>();bool caught=false;foreach(var stone in water.Simulation.StoneCells)if(stone==new Vector2Int(4,3))caught=true;
                Check(caught&&water.Simulation.TotalSpent>=4.99f,"the flower itself creates and drops gray steps");
                Travel(-.8f);Tick(Vector2.right,true);Hold(Vector2.right,28);Wait(25);Check(body.position.y>3.7f,"stand on left flower stone");Travel(1.9f);Tick(Vector2.right,true);Hold(Vector2.right,27);Wait(20);Check(body.position.y>3.7f,"stand on intermediate flower stone");Travel(4.2f);Wait(10);Tick(Vector2.right,true);Hold(Vector2.right,36);Wait(25);Switch();Check(player.Mode==PlayerMode.Grid,"return on high stone bank");Move(9,7);Tick();
            }
            Check((bool)Get("levelComplete"),"actual revised route completes "+stage);Set("undoRequested",true);Tick();Check(!(bool)Get("levelComplete"),"completion undo "+stage);Set("resetRequested",true);Tick();Check(player.Mode==PlayerMode.Grid&&!(bool)Get("levelComplete"),"reset restores "+stage);
            if(stage==7)Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(1,-1)&&GameObject.Find("Yellow block A").transform.position.x==-6,"paper and yellow blocks reset");
            else Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(0,4),"folded paper restored");
            Debug.Log("LEARNING_R2_STAGE_PASSED "+stage);
            if(SessionState.GetBool("OnlyEight",false)){SessionState.SetBool("OnlyEight",false);SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_EIGHT_PASSED");EditorApplication.Exit(0);return;}
            if(SessionState.GetBool("OnlySeven",false)){SessionState.SetBool("OnlySeven",false);SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_SEVEN_PASSED");EditorApplication.Exit(0);return;}
            if(stage<10){SessionState.SetInt("LearningNextTest",stage+1);SceneManager.LoadScene($"Learning{stage+1:00}");EditorApplication.delayCall+=Test;}
            else{SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_REVISION_TWO_PASSED");EditorApplication.Exit(0);}
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
