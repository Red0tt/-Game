using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ValidateFanhuaExploration
{
    [MenuItem("Fanhua/Exploration/Validate Six Room Petal")]
    public static void Validate()
    {
        var rooms=new Dictionary<string,FanhuaExplorationRoom>();
        var links=new Dictionary<string,List<string>>();
        int locked=0,shortcuts=0,keys=0,finishes=0;
        var opened=new List<Scene>();
        var active=SceneManager.GetActiveScene();
        try
        {
        for(int i=0;i<6;i++)
        {
            string id="Petal01_"+(char)('A'+i),path="Assets/Level/Exploration/"+id+".unity";
            Require(Array.Exists(EditorBuildSettings.scenes,s=>s.enabled&&s.path==path),"Build scene missing: "+id);
            var scene=SceneManager.GetSceneByPath(path);
            if(!scene.IsValid() || !scene.isLoaded) { scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);opened.Add(scene); }
            FanhuaExplorationRoom room=null;
            foreach(var root in scene.GetRootGameObjects()) { room=root.GetComponentInChildren<FanhuaExplorationRoom>();if(room!=null) break; }
            Require(room!=null && room.roomId==id && room.player!=null,"Room config: "+id);
            rooms.Add(id,room);links.Add(id,new List<string>());
            if(room.keyVisual!=null)keys++;if(room.finishVisual!=null)finishes++;
            foreach(var exit in room.exits)
            {
                Require(FanhuaExplorationProgress.ValidRoom(exit.target),"Invalid target "+exit.target);
                Require(Mathf.Abs(exit.spawn.x)<=4 && Mathf.Abs(exit.spawn.z)<=4,"Unsafe arrival "+id);
                Require(Mathf.Abs(exit.spawn.x+2)>.4f || Mathf.Abs(exit.spawn.z-1)>.4f,"Arrival overlaps flower");
                if(exit.locked)locked++;if(exit.shortcut)shortcuts++;
                if(!exit.locked && !exit.shortcut) links[id].Add(exit.target);
            }
        }
        Require(keys==1&&finishes==1&&locked==1&&shortcuts==2,"Key/door/shortcut cardinality");
        var reached=new HashSet<string>{"Petal01_A"};var queue=new Queue<string>();queue.Enqueue("Petal01_A");
        while(queue.Count>0) foreach(var target in links[queue.Dequeue()]) if(reached.Add(target))queue.Enqueue(target);
        Require(reached.Contains("Petal01_D"),"Key unreachable before unlocking");
        Require(!reached.Contains("Petal01_E")&&!reached.Contains("Petal01_F"),"Lock bypass in room graph");
        foreach(var pair in rooms)
            foreach(var exit in pair.Value.exits)
            {
                Require(rooms.ContainsKey(exit.target),"Missing target");
                Require(Array.Exists(rooms[exit.target].exits,e=>e.target==pair.Key),"Missing reverse connection "+pair.Key);
                Require(!Array.Exists(rooms[exit.target].exits,e=>(e.position-exit.spawn).sqrMagnitude<.3f),"Arrival retriggers exit");
            }
        }
        finally
        {
            foreach(var scene in opened) if(scene.IsValid())EditorSceneManager.CloseScene(scene,true);
            if(active.IsValid()&&active.isLoaded)SceneManager.SetActiveScene(active);
        }
        Debug.Log("EXPLORATION_VALIDATED: six scenes, safe entries, reciprocal links, key reachable and finale locked");
    }
    static void Require(bool condition,string message) { if(!condition)throw new Exception(message); }
}
