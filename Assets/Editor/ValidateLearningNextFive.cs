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
    public static void RunSketchFiveWithPreview(){SessionState.SetBool("SketchFivePreview",true);RunSketchFive();}
    public static void RunSketchFive(){ValidateFanhuaLevelAuthoring.Run();GrayRuleChecks.Run();BuildLearningFiveSketch.Build();SessionState.SetInt("LearningNextTest",5);EditorApplication.isPlaying=true;}
    public static void Run(){BuildLearningNextFive.Build();SessionState.SetInt("LearningNextTest",6);EditorApplication.isPlaying=true;}
    public static void RunSeven(){BuildLearningNextFive.BuildSeven();SessionState.SetBool("OnlySeven",true);SessionState.SetInt("LearningNextTest",7);EditorApplication.isPlaying=true;}
    public static void RunEight(){BuildLearningEightRework.Build();SessionState.SetBool("OnlyEight",true);SessionState.SetInt("LearningNextTest",8);EditorApplication.isPlaying=true;}
    public static void RunNine(){BuildLearningNineKeepRed.Build();SessionState.SetBool("OnlyNine",true);SessionState.SetInt("LearningNextTest",9);EditorApplication.isPlaying=true;}
    public static void RunTen(){BuildLearningTenHandoff.Build();SessionState.SetBool("OnlyTen",true);SessionState.SetInt("LearningNextTest",10);EditorApplication.isPlaying=true;}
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
    static void KeepRed()
    {
        var water=player.GetComponent<PrototypeWaterLevel>();
        bool Fire(int x){foreach(Vector2Int cell in (IEnumerable)PaperGet("FireCells"))if(cell==new Vector2Int(x,5))return true;return false;}
        bool Stone(int z=5){foreach(var cell in water.Simulation.StoneCells)if(cell==new Vector2Int(2,z))return true;return false;}
        void Support(int pushes=1){Move(4,3);Walk(-1,0,pushes);}
        void Release(int ticks=110){Move(-1,5);Switch();Wait(ticks);}
        // Clearing every spike is a real local success, but destroys the required reaction target.
        Release();Check(Count(PaperGet("BrokenFireCells"))==3&&water.Simulation.TotalSpent==0,"clearing all spikes removes the future stone material");
        Set("undoRequested",true);Tick();Check(player.Mode==PlayerMode.Grid&&Count(PaperGet("BrokenFireCells"))==0&&Fire(2),"undo restores the failed reaction and target material");Release();
        Travel(-.7f);Tick(Vector2.right,true);Hold(Vector2.right,65);Wait(30);
        Check(!(bool)Get("levelComplete"),"cleared gap without stone cannot reach high exit");Reset();
        Support(2);Release();Check(Fire(1)&&!Fire(2)&&water.Simulation.TotalSpent==0,"wrong column preserves a spike but misses upper blue");Reset();
        Support();Release(5);Check(Fire(2)&&Count(PaperGet("BrokenFireCells"))==0,"stationary blue remains genuine red support before first fall");
        Switch();Move(1,3);Walk(1,0);Release();
        Check(!Fire(2)&&water.Simulation.TotalSpent==0,"withdrawing support before reaction loses target red");Reset();
        Support();Release();Check(Stone()&&water.Simulation.TotalSpent>.99f,"correct support makes the high gray intermediate step");
        Switch();
        var yellow=GameObject.Find("Yellow support").GetComponent<BoxCollider>();bool canRecover=false;
        var destination=typeof(PrototypePushBox).GetMethod("TryGetPushDestination",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
        {
            var stance=new Vector2Int(2,3)-d;if(!FreeCell(stance))continue;
            var args=new object[]{yellow,new Vector3(d.x,0,d.y),(LayerMask)1,false};
            if((bool)destination.Invoke(null,args)&&(bool)args[3])canRecover=true;
        }
        Check(!canRecover,"after reaction blue occupancy removes the yellow block recovery stances");Reset();
        // Reference: preserve one section, allow the approach sections to break, then solidify it.
        Support();Release(5);Check(Count(PaperGet("BrokenFireCells"))==0,"zero-displacement red does not shatter");
        Wait(20);Check(Fire(2)&&!Fire(0)&&!Fire(1),"local support preserves only the target while the approach clears");
        Switch();int tick=water.Simulation.TickCount;Wait(100);Check(water.Simulation.TickCount==tick&&Fire(2),"grid pause preserves material and timing");
        Switch();Wait(110);Check(Stone()&&water.Simulation.TotalSpent>.99f,"upper blue solidifies preserved red without extra material");
        Travel(-.7f);Tick(Vector2.right,true);Hold(Vector2.right,32);Wait(30);
        Check(body.position.y>5.8f,"cleared approach reaches gray intermediate step");Travel(2.1f);Wait(20);
        Tick(Vector2.right,true);Hold(Vector2.right,25);Wait(30);Check(body.position.y>6.8f,"gray intermediate step reaches high exit bank");Travel(5);Tick();
    }
    static void Handoff()
    {
        var water=player.GetComponent<PrototypeWaterLevel>();
        int StoneHeight(){foreach(var at in water.Simulation.StoneCells)if(at.x==4)return at.y;throw new Exception("handoff stone missing");}
        float Carrier()=>GameObject.Find("Yellow carrier").GetComponent<PrototypePushBox>().Position.x;
        void Mount()
        {
            Move(0,7);Switch();Wait(20);Travel(.25f);Tick(Vector2.right,true);Hold(Vector2.right,22);Wait(40);Travel(2.25f);Wait(15);
            Tick(Vector2.right,true);Hold(Vector2.right,21);Wait(40);Check(body.position.y>7.8f,"carrier and high gray supply the initial ascent");
            Travel(4.05f);Wait(15);Tick(Vector2.right,true);Hold(Vector2.right,14);Wait(35);
            Check(body.position.y>7.7f,"gray reaches the lowered landing with an ordinary directional jump");
            Travel(5.1f);Wait(15);Tick(Vector2.right,true);Hold(Vector2.right,14);Wait(35);Travel(7.4f);Wait(10);Switch();
            Check(player.Mode==PlayerMode.Grid,"gray bridge grants access to far island operating side");
        }
        void Transport()
        {Move(1,6);Walk(1,0,12);Check(Carrier()==14,"carrier passes the former support column and low passage");}
        void Finish()
        {
            Move(13,6);Switch();Wait(20);Tick(Vector2.right,true);Hold(Vector2.right,14);Wait(40);Travel(14.1f);Wait(15);
            Tick(Vector2.right,true);Hold(Vector2.right,20);Wait(30);Travel(15);Tick();
        }
        var reach=new HashSet<Vector2Int>{new Vector2Int(0,7)};var queue=new Queue<Vector2Int>();queue.Enqueue(new Vector2Int(0,7));
        while(queue.Count>0)
        {
            var at=queue.Dequeue();foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
            {var next=at+d;if(reach.Contains(next)||!FreeCell(next)||PullEdge(at,d)||PushEdge(at,d))continue;reach.Add(next);queue.Enqueue(next);}
        }
        Check(!reach.Contains(new Vector2Int(5,6)),"initial work sides are not connected by bare grid walking");
        Check(StoneHeight()==7&&(int)PaperGet("Extension")==4,"authored initial state contains raised paper and real gray material");
        Move(1,6);Walk(1,0,12);Check(Carrier()==3,"pushing the final step early is blocked by the paper support");Reset();
        Move(3,6);Check(!(bool)PaperCall("TryShiftStrip",new Vector2Int(3,6),Vector2Int.down,(LayerMask)1,player.GetComponent<Collider>(),false),"near-side deformation collides with the shoulder rather than lowering the remote support");Reset();
        Mount();Move(4,4);EditStrip(-1);
        var lowerState=PaperCall("Capture");var lowerOffsets=(IDictionary)lowerState.GetType().GetField("Offsets").GetValue(lowerState);
        Check((int)lowerOffsets[3]==0&&(int)lowerOffsets[4]==0,"under-paper pull targets the same column instead of an equally close side strip");
        Check(StoneHeight()==7&&FreeCell(new Vector2Int(4,6)),"paper moves first while gray is paused and transport appears clear");
        Move(7,6);Switch();Wait(45);Switch();
        Check(StoneHeight()==6&&!FreeCell(new Vector2Int(4,6)),"premature continuation drops gray into the carrier transport row");
        Move(6,3);Move(4,3);Check(FreeCell(new Vector2Int(4,2)),"lower work platform supports the next edit and retreat");
        EditStrip(-1);Check(grid.position.z==2,"under-paper edit keeps the actor on the new platform");
        Check(StoneHeight()==6,"further shaping does not teleport the paused gray");
        Move(7,6);Switch();Wait(45);Switch();Check(StoneHeight()==5&&FreeCell(new Vector2Int(4,6)),"second support change and resumed fall permanently clear the transport row");
        // The far workshop cannot substitute for the carrier's final height.
        Move(13,6);Switch();Wait(20);Tick(Vector2.right,true);Hold(Vector2.right,20);Wait(40);
        Check(!(bool)Get("levelComplete"),"high exit cannot be jumped from the bare final approach");Switch();
        Check(player.Mode==PlayerMode.Grid,"failed exit attempt can return to the workshop without resetting material");
        Transport();Finish();Check((bool)Get("levelComplete"),"recovering from the wrong-time drop completes through the lower support route");
        Reset();Check(StoneHeight()==7&&Carrier()==2,"reset restores stone, paper and carrier together");
        // Alternative: keep the intermediate gray paused until the carrier has passed.
        Mount();Move(5,6);EditStrip(-1);Transport();
        Check(StoneHeight()==7,"timing route transports carrier before allowing the second fall");Finish();
        Check(StoneHeight()==6,"later gray drop stays behind the transported carrier");
    }
    public static void ValidateSketchFive(PrototypePlayer activePlayer)
    {
        mirror=false;player=activePlayer;player.enabled=false;if(Get("platformBody")==null)Call("Start");body=(Rigidbody2D)Get("platformBody");grid=player.GetComponent<Rigidbody>();Physics2D.simulationMode=SimulationMode2D.Script;Physics.SyncTransforms();SketchFive();
    }
    static void CaptureSketchPreview()
    {
        var camera=Camera.main;typeof(PrototypeCamera).GetMethod("LateUpdate",Flags).Invoke(camera.GetComponent<PrototypeCamera>(),null);
        var previous=RenderTexture.active;var target=new RenderTexture(1600,1000,24);camera.targetTexture=target;camera.Render();RenderTexture.active=target;
        var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"Level05-Sketch-Start.png"),image.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);
    }
    static void SketchFive()
    {
        var water=player.GetComponent<PrototypeWaterLevel>();var gate=(PrototypePressureGate)Get("exitGate");
        bool Stone(int x,int z){foreach(var c in water.Simulation.StoneCells)if(c==new Vector2Int(x,z))return true;return false;}
        void Release(int ticks=200)
        {
            Switch();Wait(15);Travel(15);SwimTo(new Vector2(15,11));SwimTo(new Vector2(14.2f,11));Switch();
            Check(player.Mode==PlayerMode.Grid,"right blue column reaches upper workshop");
            Move(11,11);Walk(-1,0,5);Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(7,11),"upper flower opens over row of red spikes");
            Switch();Wait(ticks);Switch();Check(player.Mode==PlayerMode.Grid,"upper left shoulder permits pausing");
            Debug.Log("REDRAW_STONES "+string.Join(",",water.Simulation.StoneCells));
        }
        void Finish(bool throughBlue=false)
        {
            Check(gate.IsOpen,"both material switches open horizontal green door");
            if(throughBlue)
            {
                Switch();Wait(10);SwimTo(new Vector2(7,2));SwimTo(new Vector2(4,2));Tick(Vector2.up,true);Hold(Vector2.up,12);Switch();
                Check(player.Mode==PlayerMode.Grid&&gate.IsOpen,"blue passage returns to left aisle while preserving both contacts");
            }
            Move(1,10);Tick();Check((bool)Get("levelComplete"),"redrawn level reaches upper-left exit");
        }
        Release(45);Check(water.Simulation.TotalSpent>=4&&Count(water.Simulation.StoneCells)>=4,"upper blue reacts with multiple red spikes");
        Check(Stone(10,7)||Stone(10,6),"gray falls without lower flower");
        int height=0;foreach(var c in water.Simulation.StoneCells)if(c.x==10)height=c.y;
        Move(10,height-1);Walk(0,1);Check(Stone(10,height+1),"new airborne gray can be pushed before anything catches it");
        Set("undoRequested",true);Tick();Check(Stone(10,height),"undo restores paused airborne gray");Reset();
        // Route A: move one reacted gray through the lower corridor, use paper on lower contact.
        Release();Check(Stone(10,3),"gray descends onto authored bottom bank without paper catcher");
        Move(11,3);Walk(-1,0,5);Check(Stone(5,3)&&!gate.IsOpen,"gray occupies upper switch, door stays closed with one contact");
        Set("undoRequested",true);Tick();Check(Stone(6,3),"gray push undo keeps material identity");Walk(-1,0);
        Move(3,1);Walk(1,0,6);Check((Vector2Int)PaperGet("EndCell",1)==new Vector2Int(8,1),"lower flower extends to lower-contact column");
        Move(8,3);Walk(0,-1);Finish(true);Reset();
        // Route B: lower gray via the open left aisle; raise paper to the upper contact.
        Release();Move(11,3);Walk(-1,0,5);Move(5,4);Walk(0,-1,3);Check(Stone(5,0),"gray can descend through left working aisle");
        Move(4,0);Walk(1,0,3);Check(Stone(8,0)&&!gate.IsOpen,"gray occupies lower contact");
        Move(3,1);Walk(1,0,3);Check((Vector2Int)PaperGet("EndCell",1)==new Vector2Int(5,1),"lower flower positioned for upper contact");
        Move(5,3);EditStrip(1,1);EditStrip(1,1);Finish();
    }
    static void Test()
    {
        try
        {
            int stage=SessionState.GetInt("LearningNextTest",6);if(SceneManager.GetActiveScene().name!=$"Learning{stage:00}"){EditorApplication.delayCall+=Test;return;}
            mirror=false;player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();player.enabled=false;if(Get("platformBody")==null)Call("Start");body=(Rigidbody2D)Get("platformBody");grid=player.GetComponent<Rigidbody>();Physics2D.simulationMode=SimulationMode2D.Script;Physics.SyncTransforms();
            if(stage==5){if(SessionState.GetBool("SketchFivePreview",false)){SessionState.SetBool("SketchFivePreview",false);CaptureSketchPreview();}SketchFive();Debug.Log("LEARNING_FIVE_SKETCH_PASSED");SessionState.SetInt("LearningNextTest",0);EditorApplication.Exit(0);return;}
            Check(stage==7?Get("exitGate")!=null:!(bool)Get("requireAllGatesAtExit")&&Get("exitGate")==null,"exit contract "+stage);Check(((Array)Get("flowers")).Length>0,"flower is present "+stage);Check(((PrototypeFallingBlock[])Get("fallingBlocks")).Length==(stage==7||stage==9||stage==10?1:0),"authored blue sources "+stage);
            if(stage==6){Shortcuts(stage);Challenge(stage);Debug.Log("LEARNING_R2_REFERENCE_MECHANISM_RUNS "+stage+" "+(stage==6?6:7));}
            if(stage==7)Conflict();
            if(stage==8)BorrowRoute();
            if(stage==9)KeepRed();
            if(stage==10)Handoff();
            Check((bool)Get("levelComplete"),"actual revised route completes "+stage);Set("undoRequested",true);Tick();Check(!(bool)Get("levelComplete"),"completion undo "+stage);Set("resetRequested",true);Tick();Check(player.Mode==PlayerMode.Grid&&!(bool)Get("levelComplete"),"reset restores "+stage);
            if(stage==7)Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(1,-1)&&GameObject.Find("Yellow block A").transform.position.x==-6,"paper and yellow blocks reset");
            else Check((Vector2Int)PaperGet("EndCell")==new Vector2Int(stage==9?2:stage==10?4:0,4),"authored paper restored");
            Debug.Log("LEARNING_R2_STAGE_PASSED "+stage);
            if(SessionState.GetBool("OnlyTen",false)){SessionState.SetBool("OnlyTen",false);SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_TEN_PASSED");EditorApplication.Exit(0);return;}
            if(SessionState.GetBool("OnlyNine",false)){SessionState.SetBool("OnlyNine",false);SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_NINE_PASSED");EditorApplication.Exit(0);return;}
            if(SessionState.GetBool("OnlyEight",false)){SessionState.SetBool("OnlyEight",false);SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_EIGHT_PASSED");EditorApplication.Exit(0);return;}
            if(SessionState.GetBool("OnlySeven",false)){SessionState.SetBool("OnlySeven",false);SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_SEVEN_PASSED");EditorApplication.Exit(0);return;}
            if(stage<10){SessionState.SetInt("LearningNextTest",stage+1);SceneManager.LoadScene($"Learning{stage+1:00}");EditorApplication.delayCall+=Test;}
            else{SessionState.SetInt("LearningNextTest",0);Debug.Log("LEARNING_REVISION_TWO_PASSED");EditorApplication.Exit(0);}
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
