using UnityEngine;
using UnityEngine.SceneManagement;

// Review navigation is available from any room; it does not unlock gameplay exits.
public sealed class LearningFiveNavigation : MonoBehaviour
{
    public int stage=1;
    Font font; GUIStyle label,button;
    static readonly string[] Titles={"换一个方向","纸能碰到远处","路由自己铺","绕过纸背","落下的灰石","两次折返","先保住运输线","借路改路","先别消掉它","交出支撑"};
    void OnGUI()
    {
        if (CampaignFlow.Instance != null && CampaignFlow.Instance.Room > 0) return;
        GUI.enabled=true;
        if(font==null){font=PrototypePlayer.CreateChineseHudFont(18);label=new GUIStyle(GUI.skin.label){font=font,fontSize=18,alignment=TextAnchor.MiddleCenter,richText=true};button=new GUIStyle(GUI.skin.button){font=font,fontSize=16};label.normal.textColor=new Color(.15f,.13f,.2f);}
        GUI.Label(new Rect(0,Screen.height-83,Screen.width,28),$"关卡验收 · {stage:00} {Titles[Mathf.Clamp(stage-1,0,Titles.Length-1)]}",label);
        if(stage>=5)GUI.Label(new Rect(0,Screen.height-112,Screen.width,28),"<color=#262133>背身走：展开　E+方向：调整截面　Q：展开前换色</color>",label);
        float width=Mathf.Min(68,(Screen.width-32)/10f-4);
        float stride=width+4;
        for(int i=1;i<=Titles.Length;i++)
        {
            bool available=SceneUtility.GetBuildIndexByScenePath($"Assets/Level/Learning15/Learning{i:00}.unity")>=0;
            GUI.enabled=available;
            if(GUI.Button(new Rect(Screen.width*.5f-stride*5+(i-1)*stride,Screen.height-48,width,32),$"{i:00}",button))SceneManager.LoadScene($"Learning{i:00}");
        }
        GUI.enabled=true;
    }
    void OnDestroy(){if(font!=null)Destroy(font);}
}
