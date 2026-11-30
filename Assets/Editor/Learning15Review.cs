using System.IO;
using UnityEditor;
using UnityEngine;

// Review entry deliberately does not present reference rooms as finished new levels.
public sealed class Learning15Review : EditorWindow
{
    Vector2 scroll;
    string plan;
    [MenuItem("Fanhua/Learning 15/Open Design Review")]
    public static void Open() { GetWindow<Learning15Review>("15关设计审阅"); }
    void OnEnable() { var path=Path.Combine(Application.dataPath,"../Design/Learning15/PLAN.md"); plan=File.Exists(path)?File.ReadAllText(path):"设计文件缺失"; }
    void OnGUI()
    {
        EditorGUILayout.HelpBox("第05关已按重画图施工，可在Fanhua关卡画板中涂画；第07关为两黄块运输与翻花承托，第08关为借路改路；第09关为局部保红成石，第10关为支撑交接，第06关保留构形题，第11—15关仍为设计稿。",MessageType.Warning);
        if(GUILayout.Button("打开前5关试玩入口")) BuildLearningFive.Open();
        if(GUILayout.Button("打开第6—10关试玩入口")) BuildLearningNextFive.Open();
        if(GUILayout.Button("打开15关关系总图")) Application.OpenURL(new System.Uri(Path.GetFullPath(Path.Combine(Application.dataPath,"../Design/Learning15/Learning15.svg"))).AbsoluteUri);
        if(GUILayout.Button("打开现有主线入口")) UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Level/try/FanhuaWorldMap.unity");
        scroll=EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField(plan??"",new GUIStyle(EditorStyles.wordWrappedLabel),GUILayout.Height(6500));
        EditorGUILayout.EndScrollView();
    }
}
