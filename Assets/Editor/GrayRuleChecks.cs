using UnityEngine;
public static class GrayRuleChecks {
 public static void Run() {
  var sim=new Unit02WaterSimulation(new RectInt(-3,-4,7,10),new[]{new Vector2Int(0,2)});
  sim.AddFire(new Vector2Int(0,1)); sim.SetSolids(new[]{new Vector2Int(0,-2)});
  sim.Step(); var saved=sim.Capture();
  Require(sim.Cooled(new Vector2Int(0,1)),"red consumed");
  Require(Mathf.Abs(sim.TotalSpent-1)<.0001f && sim.TotalWater<.0001f,"one unit consumed");
  Require(saved.Stones.Count==1 && saved.Stones[new Vector2Int(0,1)]==new Vector2Int(0,0),"one falling solid");
  Require(sim.TryMoveStone(new Vector2Int(0,0),new Vector2Int(1,0)),"airborne paused gray can be pushed without a catcher");
  Require(sim.Capture().Stones[new Vector2Int(0,1)]==new Vector2Int(1,0),"airborne push preserves reaction identity");
  sim.Restore(saved);
  sim.Step(); sim.Step(); Require(sim.Capture().Stones[new Vector2Int(0,1)]==new Vector2Int(0,-1),"lands on floor");
  var landed=sim.Capture();
  Require(sim.IsStoneSettled(new Vector2Int(0,-1)),"settled state recorded");
  Require(sim.TryMoveStone(new Vector2Int(0,-1),new Vector2Int(1,-1)),"settled gray moves one cell");
  Require(sim.Capture().Stones[new Vector2Int(0,1)]==new Vector2Int(1,-1)&&sim.TotalSpent==1,"pushing preserves reaction identity and consumed material");
  Require(!sim.TryMoveStone(new Vector2Int(1,-1),new Vector2Int(3,-1)),"gray cannot teleport");
  sim.Step();Require(!sim.IsStoneSettled(new Vector2Int(1,-2)),"gray resumes falling without support after push");
  sim.Restore(landed);Require(sim.IsStoneSettled(new Vector2Int(0,-1)),"undo restores settled state");
  sim.Restore(saved); Require(sim.Capture().Stones[new Vector2Int(0,1)]==new Vector2Int(0,0),"undo position");
  Require(saved.Stones[new Vector2Int(0,1)]==new Vector2Int(0,0),"snapshot independent");
  var anchors=new Vector2Int[10];for(int i=0;i<10;i++)anchors[i]=new Vector2Int(i,6);
  var drain=new Unit02WaterSimulation(new RectInt(-2,0,15,9),anchors);
  var ledge=new System.Collections.Generic.List<Vector2Int>();for(int x=0;x<10;x++)ledge.Add(new Vector2Int(x,2));
  drain.SetSolids(ledge);
  for(int i=0;i<2000;i++)drain.Step();
  Require(drain.TotalWater==0f,"ten-cell open ledge drains completely");
  Require(Mathf.Abs(drain.TotalLost-10)<.0005f,"drained water budget conserved");
  var pool=new Unit02WaterSimulation(new RectInt(-3,0,7,9),new[]{new Vector2Int(0,5)});
  pool.SetSolids(new[]{new Vector2Int(0,1),new Vector2Int(-1,2),new Vector2Int(1,2)});
  for(int i=0;i<300;i++)pool.Step();
  Require(Mathf.Abs(pool.TotalWater-1)<.0001f,"sealed basin retains normal water");
  var shelf=new Unit02WaterSimulation(new RectInt(-20,0,41,8),new[]{new Vector2Int(0,4)});
  var wide=new System.Collections.Generic.List<Vector2Int>();for(int x=-20;x<=20;x++)wide.Add(new Vector2Int(x,1));shelf.SetSolids(wide);
  for(int i=0;i<80;i++)shelf.Step();Require(shelf.TotalWater==0,"wide continuous floor drains through open ends");
  var displaced=new Unit02WaterSimulation(new RectInt(-3,0,7,8),new[]{new Vector2Int(0,3)});
  displaced.SetSolids(new[]{new Vector2Int(0,3)});Require(displaced.Depth(new Vector2Int(0,3))==0&&Mathf.Abs(displaced.TotalWater-1)<.0001f,"paper edit displaces water without overlap or deletion");
  var blue=new Unit02WaterSimulation(new RectInt(-20,0,41,8),new[]{new Vector2Int(0,5)},true);blue.SetSolids(wide);
  for(int i=0;i<80;i++)blue.Step();Require(blue.Depth(new Vector2Int(0,2))==1&&blue.TotalWater==1&&blue.TotalLost==0,"cohesive blue falls whole and does not spread on open floor");
  // Vertical physical support is distinct from horizontal ribbon links.
  var stack=new Unit02WaterSimulation(new RectInt(-3,0,7,8),new[]{new Vector2Int(0,3),new Vector2Int(0,4),new Vector2Int(0,5)},true);
  stack.SetSolids(new[]{new Vector2Int(0,2)});
  for(int i=0;i<12;i++)stack.Step();
  for(int y=3;y<=5;y++)Require(stack.Depth(new Vector2Int(0,y))==1,"supported vertical blue stack");
  Require(stack.TotalWater==3&&stack.TotalLost==0,"stack conserves blue");
  stack.SetSolids(new Vector2Int[0]);
  stack.Step();
  for(int y=2;y<=4;y++)Require(stack.Depth(new Vector2Int(0,y))==1,"unsupported vertical stack falls");
  var blueSaved=blue.Capture();blue.Restore(blueSaved);Require(blue.CohesiveBlue,"cohesive mode snapshot lost");
  var soft=new Unit02WaterSimulation(new RectInt(-3,0,9,8),new[]{new Vector2Int(0,5),new Vector2Int(1,5),new Vector2Int(2,5)},true);
  soft.SetSolids(new[]{new Vector2Int(0,4)});soft.SetCohesiveLinks(new[]{new Vector2Int(0,1),new Vector2Int(1,2)});
  // Links alone cannot suspend an unsupported neighbour.
  for(int tick=1;tick<=20;tick++){
   soft.Step();
   Require(soft.AmountFrom(new Vector2Int(0,5),0)==1,"supported end moved");
   Require(soft.TotalWater+soft.TotalLost==3,"unaccounted blue loss");
   if(tick<=5)for(int i=1;i<=2;i++)
    Require(soft.AmountFrom(new Vector2Int(i,5-tick),i)==1,"linked free ends must fall together without spreading");
  }
  Require(soft.TotalWater==1&&soft.TotalLost==2,"only unsupported ends leave the grid");
  typeof(ValidateWaterLevel).GetMethod("SolverTests",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);
  Debug.Log("GRAY_RULE_CHECKS_PASSED");
 }
 static void Require(bool value,string message){if(!value)throw new System.Exception(message);}
}
