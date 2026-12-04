using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Export saved scenes as-is. Never invoke room builders: preserve manual level edits.
public static class BuildProgressPackage
{
    public static readonly string[] Scenes=CampaignFlow.Paths.Concat(new[] {
        "Assets/Level/try/FanhuaWorldMap.unity",
        "Assets/Level/TeachingScroll/FanhuaTeachingScroll.unity",
        "Assets/Level/try/Route01.unity",
        "Assets/Level/try/Route02.unity",
        "Assets/Level/try/Route03.unity",
        "Assets/Level/try/Route04.unity",
        "Assets/Level/try/Route05.unity",
        "Assets/Level/try/Route06.unity",
        "Assets/Level/try/Route07.unity",
        "Assets/Level/Exploration/Petal01_A.unity",
        "Assets/Level/Exploration/Petal01_B.unity",
        "Assets/Level/Exploration/Petal01_C.unity",
        "Assets/Level/Exploration/Petal01_D.unity",
        "Assets/Level/Exploration/Petal01_E.unity",
        "Assets/Level/Exploration/Petal01_F.unity",
    }).ToArray();
    static string Output=>Environment.GetEnvironmentVariable("FANHUA_PROGRESS_OUTPUT")??Path.GetFullPath("Build/Campaign-2026-12-04");
    [MenuItem("Fanhua/导出阶段试玩/Windows 64位")]
    public static void Windows(){Build(BuildTarget.StandaloneWindows64,"Windows/FanHua_Progress.exe");}
    [MenuItem("Fanhua/导出阶段试玩/Mac 通用版")]
    public static void Mac(){Build(BuildTarget.StandaloneOSX,"Mac/FanHua_Progress.app");}
    static void Build(BuildTarget target,string relative)
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("请先退出Play模式。");
        foreach(var scene in Scenes)if(!File.Exists(scene))throw new FileNotFoundException(scene);
        EditorBuildSettings.scenes=Scenes.Select(s=>new EditorBuildSettingsScene(s,true)).ToArray();
        PlayerSettings.productName="翻花 · 阶段试玩";PlayerSettings.companyName="FanHua";PlayerSettings.bundleVersion="0.2.20261130";
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=800;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=false;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone,"com.fanhua.progress");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
        if(target==BuildTarget.StandaloneOSX)PlayerSettings.SetArchitecture(BuildTargetGroup.Standalone,2); // Intel + Apple Silicon.
        string path=Path.Combine(Output,relative);Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,locationPathName=path,target=target,options=BuildOptions.StrictMode});
        var summary=report.summary;
        File.WriteAllText(Path.Combine(Output,target+"-Build.txt"),$"Target: {target}\nResult: {summary.result}\nErrors: {summary.totalErrors}\nWarnings: {summary.totalWarnings}\nBytes: {summary.totalSize}\nScenes:\n"+string.Join("\n",Scenes));
        if(summary.result!=BuildResult.Succeeded)throw new Exception("Progress build failed: "+summary.result);
        Debug.Log("FANHUA_PROGRESS_BUILD_PASSED "+target+" "+path);
    }
}
