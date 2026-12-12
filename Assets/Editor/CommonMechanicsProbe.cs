using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CommonMechanicsProbe
{
    const string Key="CommonMechanicsProbe.Active";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static int room=1, failures;
    static bool pending;
    static System.Collections.IEnumerator active;
    static CommonMechanicsProbe(){EditorApplication.update+=Tick;}
    public static void Run(){
        if(!Application.isBatchMode)throw new Exception("Batch only");
        EditorSceneManager.OpenScene(CampaignFlow.Paths[1]);
        SessionState.SetBool(Key,true);
        EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string label){
        if(!ok){failures++;Debug.LogError("FAIL "+room+" "+label);}
    }
    static void Tick(){
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying||EditorApplication.isCompiling)return;
        if(SceneManager.GetActiveScene().path!=CampaignFlow.Paths[room])return;
        if(!pending){pending=true;return;}
        try{
            if(room==1){
                Blue();
                try{typeof(ValidateWaterLevel).GetMethod("SolverTests",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);Debug.Log("SOLVER OK");}
                catch(Exception ex){failures++;Debug.LogException(ex);}
            }
            if(active==null){
                var player=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();
                if(player==null || typeof(PrototypePlayer).GetField("body",Flags).GetValue(player)==null)return;
                active=Test(player);
            }
            if(active.MoveNext())return;
        }catch(Exception e){failures++;Debug.LogException(e);}
        active=null;
        pending=false;
        if(++room<CampaignFlow.Paths.Length)SceneManager.LoadScene(CampaignFlow.Paths[room]);
        else{
            SessionState.SetBool(Key,false);
            Debug.Log("RESULT failures="+failures);
            EditorApplication.Exit(failures==0?0:1);
        }
    }
    static void Blue(){
        foreach(int mode in new[]{0,1,2}){
            var a=new[]{new Vector2Int(0,5),new Vector2Int(1,5),new Vector2Int(2,5)};
            var sim=new Unit02WaterSimulation(new RectInt(-3,0,9,8),a,true);
            sim.SetSolids(mode==1?a.Select(v=>v+Vector2Int.down).ToArray():new[]{new Vector2Int(0,4)});
            sim.SetCohesiveLinks(new[]{new Vector2Int(0,1),new Vector2Int(1,2)});
            if(mode==2)sim.SetBondedSources(new[]{1,2});
            for(int t=0;t<20;t++){
                sim.Step();
                Check(Mathf.Abs(sim.TotalWater+sim.TotalLost-3)<.001f,"blue conservation");
                for(int i=0;i<(mode==0?1:3);i++)Check(sim.AmountFrom(a[i],i)>.999f,"supported/bonded");
                if(t==1||t==19)Debug.Log($"BLUE mode={mode} step={t+1} lost={sim.TotalLost} cells={string.Join("/",sim.Cells)}");
            }
        }
    }
    static System.Collections.IEnumerator Test(PrototypePlayer p){
        p.enabled=false;
        var type=typeof(PrototypePlayer);
        object Get(string n)=>type.GetField(n,Flags).GetValue(p);
        void Set(string n,object v)=>type.GetField(n,Flags).SetValue(p,v);
        void Call(string n)=>type.GetMethod(n,Flags).Invoke(p,null);
        void Step(string key){Set(key,true);Call("FixedUpdate");Physics.SyncTransforms();Physics2D.SyncTransforms();}
        var body=p.GetComponent<Rigidbody>();
        var flowers=(object[])Get("flowers");
        var boxes=(PrototypePushBox[])Get("boxes");
        var gates=(PrototypePressureGate[])Get("gates");
        var blocks=(PrototypeFallingBlock[])Get("fallingBlocks");
        var history=(System.Collections.ICollection)Get("history");
        int next=(int)type.GetProperty("NextLevelIndex",Flags).GetValue(p);
        Check(next==(room==13?-1:room+1),"next");
        Check(history.Count==0,"history on entry");
        Step("resetRequested");
        Vector3 start=body.position;
        var b0=boxes.Select(b=>b.Position).ToArray();
        var g0=gates.Select(g=>g.IsOpen).ToArray();
        var f0=blocks.Select(b=>b.CurrentState.Position).ToArray();
        void Verify(string label){
            Check(body.position==start&&p.Mode==PlayerMode.Grid,label+" player");
            Check(boxes.Select(b=>b.Position).SequenceEqual(b0),label+" boxes");
            Check(gates.Select(g=>g.IsOpen).SequenceEqual(g0),label+" gates");
            Check(blocks.Select(b=>b.CurrentState.Position).SequenceEqual(f0),label+" blocks");
        }
        string moves="";
        foreach(var d in new[]{Vector3.forward,Vector3.left,Vector3.back,Vector3.right}){
            Set("waitForMoveRelease",false);Set("nextGridStep",0f);Set("queuedGridDirection",d);
            Call("FixedUpdate");
            if(body.position!=start){
                moves+=d==Vector3.forward?"W":d==Vector3.left?"A":d==Vector3.back?"S":"D";
                Step("undoRequested");Verify("undo");
            }
            Step("resetRequested");
        }
        void Move(char key){
            Set("waitForMoveRelease",false);Set("nextGridStep",0f);
            Set("queuedGridDirection",new[]{Vector3.forward,Vector3.left,Vector3.back,Vector3.right}["WASD".IndexOf(key)]);
            Call("FixedUpdate");Physics.SyncTransforms();
        }
        if(room==12){
            var target=flowers.Last();
            object Read(string n)=>target.GetType().GetProperty(n).GetValue(target);
            void Place(int x,int z){body.position=new Vector3(x,start.y,z);Physics.SyncTransforms();}
            void Trace(string tag){
                var blue=(System.Collections.Generic.IEnumerable<PrototypeFallingBlock>)Read("BlueBlocks");
                Debug.Log($"GAP {tag} {p.Mode} actor={body.position} len={Read("Extension")} live="+string.Join("/",blue.Where(b=>!b.CurrentState.Lost).Select(b=>b.CurrentState.Position)));
            }
            // Recreate the two Learning05 bends with controlled approach positions.
            Step("resetRequested");Place(3,1);Step("fanhuaInteractionRequested");Move('D');
            Place(3,3);Move('S');Place(4,0);
            for(int i=0;i<5;i++)Move('D');Trace("B extended");
            for(int x=8;x>=3;x--){
                Check(((Vector2Int)Read("EndCell")).x==x && body.position.x==x+1 && body.position.z==0,"B bend contact "+x);
                Move('A');
            }
            Trace("B limit");Check(((Vector2Int)Read("EndCell")).x==3 && body.position.x==4,"B fixed base boundary");
            Step("resetRequested");Place(3,1);Move('D');Move('D');Move('D');
            Place(5,0);Move('W');Place(6,2);Step("switchRequested");Step("switchRequested");Move('D');Move('D');Trace("A extended");
            for(int cycle=0;cycle<3;cycle++){
                Check(((Vector2Int)Read("EndCell")).x==7,"A wet tip");
                for(int x=5;x<=7;x++)Check((bool)target.GetType().GetMethod("OccupiesBlueGridCell").Invoke(target,new object[]{new Vector2Int(x,3)}),"A wet contact "+x);
                Step("switchRequested");Step("switchRequested");
            }
            Move('A');Move('A');Trace("A compressed");Check(((Vector2Int)Read("EndCell")).x==5,"A wet compression");
            Step("undoRequested");Check(((Vector2Int)Read("EndCell")).x==6,"A wet undo");
            foreach(int tip in new[]{6,5,8}){
                Step("resetRequested");Place(3,2);
                for(int q=0;q<3;q++)Step("fanhuaInteractionRequested");
                Move('D');Step("switchRequested");Step("switchRequested");
                for(int x=3;x<tip;x++)Move('D');
                Trace("pull");
                int straightHistory=history.Count;
                Place(tip,3);Move('S');Trace("bend1");Move('S');Trace("bend2");
                Place(tip-1,1);
                var goal=body.position+Vector3.back;
                var hits=(Collider[])type.GetMethod("GridOverlaps",Flags).Invoke(p,new object[]{goal});
                Debug.Log($"GAP query blue={type.GetMethod("IsBlueGridCell",Flags).Invoke(p,new object[]{new Vector2Int(tip-1,0)})} support={type.GetMethod("HasSupport",Flags).Invoke(p,new object[]{goal})} hits="+string.Join("/",hits.Select(h=>h.name+h.bounds.center)));
                var reds=(System.Collections.Generic.IEnumerable<GameObject>)target.GetType().GetField("red",Flags).GetValue(target);
                if(tip==6){
                    Check(hits.Any(h=>h.name=="Fanhua · barrier"),"remaining red barrier");
                    Check(reds.Any(r=>r.transform.position==new Vector3(5,.5f,0)&&r.activeInHierarchy&&r.GetComponent<Renderer>().enabled),"visible remaining red (5,0)");
                }
                Move('S');Trace("down");
                if(tip==6)Check(body.position.z==1,"solid red blocks down");
                Place(tip-1,0);Move('D');Trace("right");
                Check(body.position.x==tip-1,"tip resists outward push");
                int beforeLength=(int)Read("Extension");
                Place(tip+1,0);
                int beforeHistory=history.Count;
                var beforeActor=body.position;
                var beforeTip=Read("EndCell");
                Check(beforeLength==tip,"side pushes displaced the tip by two");
                // The original lab checks legal bent compression. This room also
                // contains material loss and obstacles; report its exact boundary.
                Move('A');Trace("bent reverse");
                int afterLength=(int)Read("Extension");
                if(afterLength<beforeLength){
                    Check(!beforeTip.Equals(Read("EndCell")),"compression moves active end");
                    Check(history.Count==beforeHistory+1,"compression records undo");
                    Step("undoRequested");
                    Check((int)Read("Extension")==beforeLength && beforeTip.Equals(Read("EndCell")),"undo bent compression");
                }else{
                    Check(body.position==beforeActor && beforeTip.Equals(Read("EndCell")) && history.Count==beforeHistory,"rejected reverse preserves state");
                    Debug.LogWarning("REVIEW bent reverse boundary tip="+tip);
                }
                // The down probe can add a walk on an unobstructed tile.
                int actions=beforeHistory-straightHistory;
                Check(actions>=2 && actions<=3,"two bends plus optional walk");
                for(int i=0;i<actions;i++)Step("undoRequested");
                Check(history.Count==straightHistory,"undo restores pre-bend history");
                Check((int)Read("Extension")==beforeLength-2,"undo bends restores straight alignment");
                Place(tip+1,2);Move('A');Trace("straight reverse");
                Check((int)Read("Extension")==beforeLength-3,"aligned strip retracts");
                Step("undoRequested");
                Check((int)Read("Extension")==beforeLength-2,"undo straight compression");
            }
            // Replay the recorded full compression after entering platform mode.
            foreach(int palette in new[]{3,1,11}){
                Step("resetRequested");Place(3,2);
                for(int i=0;i<3;i++)Step("fanhuaInteractionRequested");
                Move('D');Move('D');Step("switchRequested");Step("switchRequested");
                Move('A');Move('A');Trace("fold");
                Check((int)Read("Axis")==0,"recording full fold");
                bool vertical=palette==11;
                if(palette!=3){Step("fanhuaInteractionRequested");Step("fanhuaInteractionRequested");if(vertical)Place(1,3);else Place(3,1);}
                char pull=vertical?'W':'D';
                Move(pull);yield return null;
                var t=target.GetType();
                var views=(System.Collections.Generic.List<GameObject>)t.GetField("ribbonViews",Flags).GetValue(target);
                var colors=(System.Collections.IDictionary)t.GetField("ribbonColors",Flags).GetValue(target);
                bool shown=views.Any(v=>v.activeSelf&&colors[v].ToString()=="Blue");
                var tipCell=vertical?new Vector2Int(1,3):new Vector2Int(3,palette==1?1:2);
                var outward=vertical?Vector2Int.up:Vector2Int.right;
                bool occupied=(bool)t.GetMethod("OccupiesBlueGridCell").Invoke(target,new object[]{tipCell});
                bool edge=(bool)t.GetMethod("IsAtPullEdge").Invoke(target,new object[]{tipCell+outward,outward});
                Trace($"reopen {palette} released={t.GetField("released",Flags).GetValue(target)} shown={shown} occupied={occupied} edge={edge}");
                Check(!shown||edge,"visible blue must have pull contact");
                Check(occupied==edge,"blue occupancy agrees with contact");
                Check(shown && edge && occupied,"full fold regenerates a real blue edge");
                Move(pull);Trace("second");
                Check((int)Read("Extension")==2,"second pull after complete fold");
                Step("undoRequested");
                Check((int)Read("Extension")==1,"undo second pull");
            }
            Step("resetRequested");
        }
        if(room==12||room==4){
            var flower=flowers.Last();
            object Field(string n)=>flower.GetType().GetProperty(n).GetValue(flower);
            var anchor=(Vector2Int)Field("AnchorCell");
            for(int switched=0;switched<(room==12?5:3);switched++)
            for(int q=0;q<4;q++)
            foreach(char key in "DW")
            for(int side=0;side<2;side++){
                Step("resetRequested");
                if(switched==4){
                    body.position=new Vector3(11,start.y,11);Physics.SyncTransforms();
                    for(int i=0;i<3;i++)Step("fanhuaInteractionRequested");
                    for(int i=0;i<5;i++)Move('A');
                    Step("switchRequested");
                    for(int i=0;i<15;i++)Call("FixedUpdate");
                    Step("switchRequested");
                    Debug.Log("FIRST "+flowers[0].GetType().GetProperty("Extension").GetValue(flowers[0])+" "+p.Mode);
                    Set("pullFlower",-1);
                }
                if(switched==1){Step("switchRequested");Step("switchRequested");}
                var cell=anchor+(key=='D'?new Vector2Int(2,side):new Vector2Int(side,2));
                body.position=new Vector3(cell.x,start.y,cell.y);Physics.SyncTransforms();
                for(int i=0;i<q;i++)Step("fanhuaInteractionRequested");
                object Hud()=>type.GetMethod("HudFlower",Flags).Invoke(p,null);
                if(room==12)Check(Hud()==flower,"second HUD before pull");
                string trace="";
                for(int n=0;n<4;n++){
                    yield return null;
                    Move(key);
                    if(n==0&&(switched==2||switched==3)){
                        Step("switchRequested");
                        if(switched==3)for(int i=0;i<15;i++)Call("FixedUpdate");
                        Step("switchRequested");
                    }
                    if(room==12&&switched==0)Check((int)Field("Extension")==n+1,"unobstructed pull "+key+side+q);
                    if(room==12&&n==0)Check(Hud()==flower,"second HUD after pull");
                    trace+=$" {Field("Extension")}@{(key=='D'?body.position.x:body.position.z)}";
                }
                Debug.Log($"EDGE {room} s{switched} {key}{side} {Field("PaletteHint")} {trace} {Field("LastEditFailure")}");
            }
            Step("resetRequested");
        }
        if(room==4||room==7||room==5){
            var f=flowers[0];
            object Prop(string n)=>f.GetType().GetProperty(n).GetValue(f);
            foreach(string route in room==4?new[]{"DSS","DDSS","WAA","DDDWDD"}:room==7?new[]{"DDDSDD","DDDSSDD","DDWW"}:new[]{"AAAWAA","WDD"})
            for(int pass=0;pass<12;pass++){
                int q=pass%4;
                Step("resetRequested");
                foreach(char k in route.Substring(0,route.Length-2))Move(k);
                for(int i=0;i<q;i++)Step("fanhuaInteractionRequested");
                var dir=route.Last(); Move(dir);Move(dir);
                int length=(int)Prop("Extension");
                if(length==0){if(room==7&&pass==0)Debug.Log($"NO_PULL {route} {body.position} {Prop("LastEditFailure")}");Check(!(room==4&&route=="DDDWDD"),"known pull");continue;}
                if(pass>=4){
                    Step("switchRequested");
                    if(pass>=8){
                        var previous=Physics2D.simulationMode;
                        try{
                            Physics2D.simulationMode=SimulationMode2D.Script;
                            for(int t=0;t<12;t++){Call("FixedUpdate");Physics2D.Simulate(.02f);}
                        }finally{Physics2D.simulationMode=previous;}
                    }
                    Step("switchRequested");
                }
                var mode=p.Mode;
                if(pass>=4&&q==3)Debug.Log($"MAT room={room} pass={pass} "+string.Join("/",((System.Collections.Generic.IEnumerable<PrototypeFallingBlock>)Prop("BlueBlocks")).Select(b=>$"{b.CurrentState.Position} lost={b.CurrentState.Lost} water={b.CurrentState.Water}")));
                var at=body.position;
                var reverse="SDWA"["WASD".IndexOf(dir)];
                bool Contact(){var d=reverse=='A'?Vector2Int.left:reverse=='D'?Vector2Int.right:reverse=='W'?Vector2Int.up:Vector2Int.down;
                    return (bool)f.GetType().GetMethod("IsAtPullEdge").Invoke(f,new object[]{Vector2Int.RoundToInt(new Vector2(body.position.x,body.position.z)),-d});}
                bool firstContact=Contact();Move(reverse);int once=(int)Prop("Extension");bool secondContact=Contact();Move(reverse);
                var pos=Vector2Int.RoundToInt(new Vector2(body.position.x,body.position.z));
                var overlap=f.GetType().GetMethod("OverlapsPaper").Invoke(f,new object[]{pos});
                if(pass>=4&&(int)Prop("Extension")>0){Debug.Log($"REVIEW retraction {room} pass={pass} contact={firstContact}/{secondContact} overlap={overlap}");Check(!(bool)overlap && !secondContact,"no material at residual tip "+pass);}
                if(pass<4)Check((int)Prop("Extension")==0&&once==1,"direct retract "+route+q);
                Debug.Log($"PAPER {room} variant={pass/4} overlap={overlap} end={Prop("EndCell")} axis={Prop("Axis")} failure={Prop("LastEditFailure")}  {mode} {route} q={q} {Prop("PaletteHint")} at={at} len={length}/{once}/{Prop("Extension")} actor={body.position}");
                if((int)Prop("Extension")>0){
                    Move(dir);Move(dir);Move('W');Move(reverse);Move(reverse);
                    Debug.Log($"OTHER room={room} pass={pass} len={Prop("Extension")} actor={body.position}");
                }
            }
            Step("resetRequested");
        }
        if(room==7){
            foreach(char k in "DDDDD")Move(k);
            Debug.Log($"BOX player={body.position} box={boxes[0].Position}");
            Check(boxes[0].Position.x>b0[0].x,"box push");
            Step("undoRequested");Check(boxes[0].Position==b0[0],"undo push");
            Step("resetRequested");
        }
        foreach(var gate in gates){
            Transform Plate(string field)=>(Transform)typeof(PrototypePressureGate).GetField(field,Flags).GetValue(gate);
            var plate=Plate("plate");
            if(plate==null||boxes.Length==0||Plate("flowerPlate")||Plate("stonePlate")||Plate("closePlate"))continue;
            var oldPos=boxes[0].Position;
            boxes[0].Position=plate.position;Call("RefreshGates");
            Check(gate.IsOpen,"plate activation");Debug.Log($"PLATE room={room} open={gate.IsOpen}");
            boxes[0].Position=oldPos;Call("RefreshGates");Verify("plate release");
        }
        if(room==1){
            Step("switchRequested");
            var rb=(Rigidbody2D)Get("platformBody");
            var old=Physics2D.simulationMode;
            try{
                Physics2D.simulationMode=SimulationMode2D.Script;
                for(int i=0;i<60;i++){Call("FixedUpdate");Physics2D.Simulate(.02f);}
                Step("jumpRequested");Check(rb.velocity.y>0,"jump impulse");
                Debug.Log("JUMP "+rb.velocity);
            }finally{Physics2D.simulationMode=old;}
            Step("resetRequested");
        }
        string modes="";
        for(int i=0;i<6;i++){
            Step("switchRequested");
            Check(!(bool)Get("switchRequested"),"switch latch");
            modes+=p.Mode==PlayerMode.Grid?"G":"P";
        }
        Check(modes=="PGPGPG","spawn switches "+modes);
        Call("RespawnAfterFailure");Verify("death");
        Debug.Log($"ROOM {room} {p.gameObject.scene.name} start={start} moves={moves} modes={modes} boxes={string.Join("/",b0)} blocks={blocks.Length} gates={gates.Length} flowers={string.Join("/",flowers.Select(f=>f.GetType().GetProperty("AnchorCell").GetValue(f)))}");
    }
}