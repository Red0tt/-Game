using UnityEngine;
using UnityEngine.SceneManagement;

// Review navigation is available from any room; it does not unlock gameplay exits.
public sealed class LearningFiveNavigation : MonoBehaviour
{
    public int stage=1;
    Font font; GUIStyle label,button;
    static readonly string[] Titles={"换一个方向","纸能碰到远处","路由自己铺","绕过纸背","看得见的深处"};
    void OnGUI()
    {
        if(font==null){font=PrototypePlayer.CreateChineseHudFont(18);label=new GUIStyle(GUI.skin.label){font=font,fontSize=18,alignment=TextAnchor.MiddleCenter};button=new GUIStyle(GUI.skin.button){font=font,fontSize=16};label.normal.textColor=new Color(.15f,.13f,.2f);}
        GUI.Label(new Rect(0,Screen.height-83,Screen.width,28),$"前五关验收 · {stage:00} {Titles[Mathf.Clamp(stage-1,0,4)]}",label);
        for(int i=1;i<=5;i++)if(GUI.Button(new Rect(Screen.width*.5f-180+(i-1)*72,Screen.height-48,68,32),$"{i:00}",button))SceneManager.LoadScene($"Learning{i:00}");
    }
    void OnDestroy(){if(font!=null)Destroy(font);}
}
