using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using Badminton.Battle;

public static class BadmintonWindowsBuild
{
    [MenuItem("Badminton/Build Windows x64")]
    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        Build(args.Contains("-rebuildYMArenas"), args.Contains("-verifyTutorial"));
    }

    // For an already open editor. Uses the exact same player settings and path
    // as the command-line arena check. Run Build Windows x64 again for release.
    [MenuItem("Badminton/Art/Build Windows x64 Arena Test")]
    static void BuildArenaTest() => Build(true, true);

    static void Build(bool rebuildArenas, bool test)
    {
        if (rebuildArenas)
            YMArenaBuilder.Rebuild();
        else
            YMArenaBuilder.Validate();
        BadmintonAudioBuild.Refresh();
        GadgetAssetBuild.Refresh();
        RankSystemChecks.RefreshRegistry();
        GadgetChecks.Run();
        BattleParityChecks.Run();
        RankSystemChecks.Run();
        var registry = Resources.Load<OriginalBattleUIRegistry>("OriginalBattleUIRegistry");
        if (!registry || !registry.gameCanvasPrefab || !registry.tutorialUIPrefab ||
            !registry.matchOverScreenPrefab || !registry.inOutIndicatorPrefab ||
            !registry.swipeTutoScreenPrefab || !registry.serveCanvasPrefab || !registry.tutorialTargetPrefab)
            throw new InvalidOperationException("Battle or tutorial prefab references are missing.");
        string root = Directory.GetParent(Application.dataPath).FullName;
        string destination = root + "_Windows";
        Directory.CreateDirectory(destination);
        var mode = PlayerSettings.fullScreenMode;
        var width = PlayerSettings.defaultScreenWidth;
        var height = PlayerSettings.defaultScreenHeight;
        var resize = PlayerSettings.resizableWindow;
        try
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/Badminton/Scenes/BattleScene.unity" },
                locationPathName = Path.Combine(destination, "Badminton.exe"),
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = test ? new[] { "BADMINTON_TUTORIAL_TEST" } : Array.Empty<string>(),
                options = BuildOptions.CompressWithLz4
            });
            Debug.Log($"[Win64] {report.summary.result} test={test} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings} bytes={report.summary.totalSize}");
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Windows export failed");
        }
        finally
        {
            PlayerSettings.fullScreenMode = mode;
            PlayerSettings.defaultScreenWidth = width;
            PlayerSettings.defaultScreenHeight = height;
            PlayerSettings.resizableWindow = resize;
        }
    }
}
