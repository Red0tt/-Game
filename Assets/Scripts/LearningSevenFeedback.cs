using UnityEngine;

// Neutral relay feedback: describes observable state, never a colour recipe.
public sealed class LearningSevenFeedback : MonoBehaviour
{
    private PrototypePressureGate gate;
    private GUIStyle style;
    void Start(){gate=FindObjectOfType<PrototypePressureGate>();}
    void OnGUI()
    {
        if(gate==null)return;
        if(style==null)style=new GUIStyle(GUI.skin.box){fontSize=18,alignment=TextAnchor.MiddleCenter};
        GUI.Box(new Rect(Screen.width*.5f-220,100,440,38),
            $"Ⅰ {(gate.PaperPressed?"●":"○")}     Ⅱ {(gate.ClosePressed?"●":"○")}     门 {(gate.IsOpen?"打开":"闭合")}",style);
    }
}
