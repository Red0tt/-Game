using System;
using System.Collections.Generic;
using UnityEngine;

public enum FanhuaCellKind { Floor, Yellow, Blue, RedUp, RedDown, RedLeft, RedRight, PushYellow, Flower, Switch, Door, Exit, Spawn }

// Editable source of a room. Runtime uses generated ordinary game objects.
public sealed class FanhuaLevelLayout : MonoBehaviour
{
    [Serializable] public struct Cell
    {
        public Vector2Int position;
        public FanhuaCellKind kind;
        public Cell(Vector2Int position,FanhuaCellKind kind){this.position=position;this.kind=kind;}
    }
    [Min(0)] public int reviewStage;
    public Vector2Int origin=new Vector2Int(-2,-2);
    public Vector2Int size=new Vector2Int(22,19);
    [Min(.05f)] public float fallInterval=.4f;
    [Range(0,3)] public int palette;
    public bool requireOneStoneAndOnePaper=true;
    public List<Cell> cells=new List<Cell>();

#if UNITY_EDITOR
    [Serializable] public struct SceneCell
    {
        public GameObject sceneObject;
        public Cell cell;
    }
    [HideInInspector] public List<SceneCell> sceneCells=new List<SceneCell>();

    [Serializable] public sealed class SceneSettings
    {
        public Vector2Int origin, size;
        public int palette;
        public float fallInterval;
        public bool pairMaterials;
        public Vector2Int[] anchors;
    }
    [HideInInspector] public SceneSettings sceneSettings;
    [HideInInspector] public List<GameObject> appliedObjects=new List<GameObject>();
#endif

    // Scene objects can also be duplicated/moved manually in the Unity editor.
    // Derive runtime registration from those objects, without rebuilding the layout.
    public void CollectSceneMaterials(out BoxCollider[] walls,out PrototypeFallingBlock[] blue)
    {
        var result=new List<BoxCollider>();
        foreach(var shape in GetComponentsInChildren<BoxCollider>())
        {
            if(shape.isTrigger || shape.GetComponent<PrototypeFallingBlock>()!=null ||
               shape.GetComponent<PrototypePushBox>()!=null || shape.GetComponent<Unit02FireTile>()!=null)continue;
            // Thin deck tiles end at Y=0 and are background in the 2D view.
            if(shape.bounds.max.y<=.05f)continue;
            result.Add(shape);
        }
        walls=result.ToArray();blue=GetComponentsInChildren<PrototypeFallingBlock>();
    }
}
