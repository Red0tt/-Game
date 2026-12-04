using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CampaignFlow : MonoBehaviour
{
    public static readonly string[] Paths = {
        "Assets/StartMenu.unity",
        "Assets/Level/Level01.unity",
        "Assets/Level/Level02.unity",
        "Assets/Level/Level03.unity",
        "Assets/Level/Fanhua/Fanhua01.unity",
        "Assets/Level/Fanhua/Fanhua02.unity",
        "Assets/Level/Fanhua/Fanhua03.unity",
        "Assets/Level/Fanhua/Fanhua08Jump.unity",
        "Assets/Level/Learning15/Learning04.unity",
        "Assets/Level/Learning15/Learning07.unity",
        "Assets/Level/Learning15/Learning08.unity",
        "Assets/Level/Learning15/Learning10.unity",
        "Assets/Level/Learning15/Learning05.unity",
        "Assets/Level/Learning15/Learning11.unity",
    };
    public static CampaignFlow Instance { get; private set; }
    public bool Moving { get; private set; }
    Texture2D previous, next;
    Font navigationFont;
    GUIStyle returnButton;
    float progress;
    int direction;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        if (Instance != null) return;
        Instance = new GameObject("Campaign navigation").AddComponent<CampaignFlow>();
        DontDestroyOnLoad(Instance.gameObject);
    }
    public int Room => System.Array.IndexOf(Paths, SceneManager.GetActiveScene().path);
    public void Travel(int step)
    {
        int target = Room + step;
        if (!Moving && Room > 0 && target > 0 && target < Paths.Length)
            StartCoroutine(Slide(target, step));
    }
    void Update()
    {
        if (Room > 1 && Input.GetKeyDown(KeyCode.LeftBracket)) Travel(-1);
    }
    IEnumerator Slide(int target, int step)
    {
        Moving = true;
        direction = step;
        progress = 0;
        yield return new WaitForEndOfFrame();
        previous = ScreenCapture.CaptureScreenshotAsTexture();
        yield return SceneManager.LoadSceneAsync(Paths[target]);
        yield return null;
        // Render the incoming room behind the outgoing frame.
        var camera = Camera.main;
        if (camera != null) {
            var rt = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var active = RenderTexture.active;
            var original = camera.targetTexture;
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            next = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            next.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            next.Apply();
            camera.targetTexture = original;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
        }
        while (progress < 1) {
            progress = Mathf.Min(1, progress + Time.unscaledDeltaTime / .48f);
            yield return null;
        }
        Destroy(previous);
        if (next != null) Destroy(next);
        previous = next = null;
        Moving = false;
    }
    void OnGUI()
    {
        if (!Moving && Room != 0)
        {
            if (returnButton == null)
            {
                navigationFont = PrototypePlayer.CreateChineseHudFont(16);
                returnButton = new GUIStyle(GUI.skin.button) { font = navigationFont, fontSize = 16 };
            }
            GUI.depth = -100;
            if (GUI.Button(new Rect(Screen.width - 112, Screen.height - 42, 104, 34), "返回选关", returnButton))
            {
                PrototypeStartMenu.DemoPage = Room < 0;
                SceneManager.LoadScene("StartMenu");
            }
        }
        if (!Moving || previous == null) return;
        GUI.depth = -1000;
        float offset = direction * Screen.width * Mathf.SmoothStep(0,1,progress);
        GUI.DrawTexture(new Rect(-offset,0,Screen.width,Screen.height),previous);
        if (next != null) GUI.DrawTexture(new Rect(direction*Screen.width-offset,0,Screen.width,Screen.height),next);
    }
}
