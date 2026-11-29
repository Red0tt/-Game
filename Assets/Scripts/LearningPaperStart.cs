using UnityEngine;

// Authored starting geometry, not a task flag. Reset/undo use the ordinary player snapshot.
[DefaultExecutionOrder(100)]
public sealed class LearningPaperStart : MonoBehaviour
{
    public Vector2Int end;
    void Start()
    {
        if(!GetComponent<PrototypePlayer>().PrepareLearningPaper(end))
            Debug.LogError("Invalid authored learning paper configuration",this);
    }
}
