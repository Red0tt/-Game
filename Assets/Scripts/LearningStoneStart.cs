using UnityEngine;

// Author a physical gray state through the ordinary material simulation, then snapshot it.
[DefaultExecutionOrder(200)]
public sealed class LearningStoneStart : MonoBehaviour
{
    public float preparationSeconds=1f;
    void Start(){if(!GetComponent<PrototypePlayer>().PrepareLearningSimulation(preparationSeconds))Debug.LogError("Invalid authored stone state",this);}
}
