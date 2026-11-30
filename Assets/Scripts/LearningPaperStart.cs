using UnityEngine;

// Authored starting geometry, not a task flag. Reset/undo use the ordinary player snapshot.
[DefaultExecutionOrder(100)]
public sealed class LearningPaperStart : MonoBehaviour
{
    public Vector2Int end;
    public int endRise;
    public Vector2Int[] additionalEnds=System.Array.Empty<Vector2Int>();
    void Start()
    {
        if(!GetComponent<PrototypePlayer>().PrepareLearningPaper(end))
            Debug.LogError("Invalid authored learning paper configuration",this);
        if(endRise>0&&!GetComponent<PrototypePlayer>().PrepareLearningEndRise(endRise))Debug.LogError("Invalid authored paper rise",this);
        for(int i=0;i<additionalEnds.Length;i++)if(!GetComponent<PrototypePlayer>().PrepareLearningPaper(additionalEnds[i],i+1))Debug.LogError("Invalid additional learning paper",this);
    }
}
