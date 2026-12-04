using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PrototypeStartMenu : MonoBehaviour
{
    private const string FirstLevel = "Level01";
    private Font menuFont;
    private GUIStyle title;
    private GUIStyle startButton;
    private bool starting;
    internal static bool DemoPage;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (DemoPage) SceneManager.LoadScene("FanhuaWorldMap");
            else StartGame();
        }
    }

    private void OnGUI()
    {
        if (title == null)
        {
            menuFont = PrototypePlayer.CreateChineseHudFont(48);
            title = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                font = menuFont,
                fontSize = 48
            };
            title.normal.textColor = PrototypePlayer.HudAccent;
            startButton = PrototypePlayer.CreateHudButtonStyle(title, 24);
        }

        PrototypePlayer.DrawFill(new Rect(0, 0, Screen.width, Screen.height), PrototypePlayer.HudMint);
        float scale = Mathf.Min(Screen.width / 680f, Screen.height / 440f);
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = previousMatrix * Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        try
        {
            float width = Screen.width / scale;
            GUI.Label(new Rect(0, 10, width, 64), "翻花 · 选择起点", title);
            if (PrototypePlayer.DrawHudButton(new Rect(width*.5f-145,375,290,46),
                DemoPage ? "‹ 第一页 · 主线关卡" : "第二页 · 地图演示 ›", startButton, PrototypePlayer.HudMint))
                DemoPage = !DemoPage;
            if (DemoPage)
            {
                if (PrototypePlayer.DrawHudButton(new Rect(width*.5f-170,125,340,56),
                    "纸花群岛 · 图形选关", startButton, PrototypePlayer.HudMint))
                    SceneManager.LoadScene("FanhuaWorldMap");
                if (PrototypePlayer.DrawHudButton(new Rect(width*.5f-170,210,340,56),
                    "四房连续地图", startButton, PrototypePlayer.HudMint))
                    SceneManager.LoadScene("FanhuaTeachingScroll");
                return;
            }
            for (int i = 1; i < CampaignFlow.Paths.Length; i++)
            {
                string path = CampaignFlow.Paths[i];
                float x = width * .5f - 320 + (i-1)%3 * 215;
                float y = 85 + (i-1)/3 * 54;
                if (PrototypePlayer.DrawHudButton(new Rect(x,y,205,46),
                    System.IO.Path.GetFileNameWithoutExtension(path), startButton, PrototypePlayer.HudMint))
                    SceneManager.LoadScene(path);
            }
        }
        finally
        {
            GUI.matrix = previousMatrix;
        }
    }

    private void StartGame()
    {
        if (starting)
            return;

        starting = true;
        SceneManager.LoadScene(FirstLevel);
    }

    private void OnDestroy()
    {
        if (menuFont != null)
            Destroy(menuFont);
    }
}
