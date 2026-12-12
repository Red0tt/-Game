using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ValidateLearningFiveCollision
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static ValidateLearningFiveCollision(){EditorApplication.playModeStateChanged+=OnPlay;}
    public static void Run()
    {
        // Open the user's saved scene. Never call its builder: manual edits matter.
        EditorSceneManager.OpenScene(BuildLearningFiveSketch.Path);Physics.SyncTransforms();
        var p=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();var capsule=p.GetComponent<CapsuleCollider>();var visible=p.GetComponent<Renderer>().bounds;
        Debug.Log($"COLLISION_BEFORE visual={visible} capsule={capsule.bounds}");
        var layout=p.GetComponentInParent<FanhuaLevelLayout>();layout.CollectSceneMaterials(out var walls,out var blue);
        SessionState.SetString("AuthoredBounds",Geometry(walls));SessionState.SetInt("CollisionAuthoredWallCount",walls.Length);SessionState.SetInt("CollisionAuthoredBlueCount",blue.Length);
        var registered=(BoxCollider[])typeof(PrototypePlayer).GetField("platformSolids",Flags).GetValue(p);
        Debug.Log("COLLISION_UNREGISTERED "+string.Join("; ",walls.Where(w=>!registered.Contains(w)).Select(w=>w.name+" "+w.transform.position)));
        SessionState.SetBool("LearningFiveCollision",true);EditorApplication.isPlaying=true;
    }
    static string Geometry(BoxCollider[] walls)=>string.Join("|",walls.Select(w=>w.transform.position.ToString("F4")+w.size.ToString("F4")+w.center.ToString("F4")).OrderBy(x=>x));
    static void OnPlay(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("LearningFiveCollision",false))EditorApplication.delayCall+=Test;}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);Debug.Log("COLLISION_PASS "+message);}
    static void Test()
    {
        try
        {
            var p=UnityEngine.Object.FindObjectOfType<PrototypePlayer>();p.enabled=false;var type=typeof(PrototypePlayer);
            object Get(string n)=>type.GetField(n,Flags).GetValue(p);
            void Set(string n,object v)=>type.GetField(n,Flags).SetValue(p,v);
            object Call(string n,params object[] args)=>type.GetMethod(n,Flags).Invoke(p,args);
            if(Get("platformBody")==null)Call("Start");Physics.SyncTransforms();
            var capsule=p.GetComponent<CapsuleCollider>();var visible=p.GetComponent<Renderer>().bounds;
            Check(Vector3.Distance(visible.min,capsule.bounds.min)<.002f&&Vector3.Distance(visible.max,capsule.bounds.max)<.002f,"visible capsule exactly matches collision bounds; feet stay on floor");
            var layout=p.GetComponentInParent<FanhuaLevelLayout>();layout.CollectSceneMaterials(out var walls,out var blue);
            var registered=(BoxCollider[])Get("platformSolids");Check(registered.Length==SessionState.GetInt("CollisionAuthoredWallCount",0)&&walls.Where(w=>w.name.StartsWith("Yellow wall")).All(registered.Contains)&&Geometry(registered)==SessionState.GetString("AuthoredBounds",""),"all hand-placed walls registered without rebuilding map");
            Check(((PrototypeFallingBlock[])Get("fallingBlocks")).Length==SessionState.GetInt("CollisionAuthoredBlueCount",0),"all manually placed blue sources registered");
            var projection=(CapsuleCollider2D)Get("platformShape");Check(Mathf.Abs(projection.size.x-visible.size.x)<.002f&&Mathf.Abs(projection.size.y-visible.size.z)<.002f,"2D capsule uses the same visible footprint");
            var physicsMode=Physics2D.simulationMode;var physics3D=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;Physics2D.simulationMode=SimulationMode2D.Script;Call("SetMode",PlayerMode.Platform);Physics2D.SyncTransforms();
            var projected=(BoxCollider2D[])Get("projectedSolids");
            for(int i=0;i<registered.Length;i++)
            {
                var a=registered[i].bounds;var b=projected[i].bounds;
                Check(Mathf.Abs(a.center.x-b.center.x)<.001f&&Mathf.Abs(a.center.z-b.center.y)<.001f&&Mathf.Abs(a.size.x-b.size.x)<.001f&&Mathf.Abs(a.size.z-b.size.y)<.001f,"2D wall aligns with scene: "+registered[i].name);
            }
            var rb=(Rigidbody2D)Get("platformBody");var shape=(CapsuleCollider2D)Get("platformShape");
            var copied=registered.Single(w=>w.enabled && w.bounds.Contains(new Vector3(15,w.bounds.center.y,3)));var wall=copied.bounds;
            rb.position=new Vector2(wall.min.x-shape.size.x*.5f-.2f,wall.center.z);rb.gravityScale=0;Physics2D.SyncTransforms();
            for(int i=0;i<40;i++){rb.velocity=Vector2.right*4;Physics2D.Simulate(.02f);}
            Check(shape.IsTouching(projected[Array.IndexOf(registered,copied)]) && rb.position.x+shape.size.x*.5f<=wall.min.x+.012f,"real 2D movement cannot penetrate the registered wall");
            Call("CopyPlatformPosition");Physics.Simulate(.02f);Physics.SyncTransforms();Check(p.GetComponent<Renderer>().bounds.max.x<=wall.min.x+.012f,"visible player also stays outside registered wall");
            // The edited spawn has a yellow bank directly below it in 2D.
            rb.position=new Vector2(14,4);rb.velocity=Vector2.zero;rb.gravityScale=3;Physics2D.SyncTransforms();
            for(int i=0;i<100;i++)Physics2D.Simulate(.02f);
            Call("CopyPlatformPosition");Physics.Simulate(.02f);Physics.SyncTransforms();Check(rb.position.y>1.8f&&rb.position.y<2,"player settles on the bank rather than sinking");
            Check(p.GetComponent<Renderer>().bounds.min.z>=1.5f-.012f,"visible feet do not penetrate bank in 2D");
            Set("switchRequested",true);Set("moveInput",Vector2.zero);Call("FixedUpdate");Check(p.Mode==PlayerMode.Grid,"return to grid remains possible on edited spawn");
            Set("resetRequested",true);Call("FixedUpdate");Physics.Simulate(.02f);Physics.SyncTransforms();Check(p.Mode==PlayerMode.Grid&&p.GetComponent<Renderer>().bounds.min.y>=-.002f,"reset preserves aligned visual and physical feet");
            Physics2D.simulationMode=physicsMode;Physics.simulationMode=physics3D;SessionState.SetBool("LearningFiveCollision",false);Debug.Log("LEARNING_FIVE_COLLISION_PASSED");EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
