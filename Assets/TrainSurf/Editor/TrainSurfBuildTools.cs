using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class TrainSurfBuildTools
{
    private const string ScenePath = "Assets/TrainSurf/Scenes/TrainSurfPrototype.unity";
    private const string BuildFolder = "Builds/Windows";
    private const string ExecutableName = "TrainSurfPrototype.exe";

    [MenuItem("Train Surf/3. Build Windows x64 (.exe)")]
    public static void BuildWindowsMenu()
    {
        BuildWindows(true);
    }

    public static void BuildWindowsBatch()
    {
        BuildWindows(false);
    }

    private static void BuildWindows(bool showDialogs)
    {
        if (!File.Exists(ScenePath))
        {
            if (!TrainSurfSceneBuilder.BuildPrototypeSceneInternal(false))
            {
                Fail("Не удалось автоматически собрать сцену перед билдом.", showDialogs);
                return;
            }
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string buildDirectory = Path.Combine(projectRoot, BuildFolder);
        Directory.CreateDirectory(buildDirectory);

        string executablePath = Path.Combine(buildDirectory, ExecutableName);
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new string[] { ScenePath },
            locationPathName = executablePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        bool success = report.summary.result == BuildResult.Succeeded;

        if (!success)
        {
            Fail("Сборка не удалась: " + report.summary.result + ", ошибок: " + report.summary.totalErrors, showDialogs);
            return;
        }

        string message = "Готово! EXE: " + executablePath;
        Debug.Log("Train Surf: " + message);

        if (showDialogs)
        {
            EditorUtility.DisplayDialog("Train Surf", message, "OK");
        }
    }

    private static void Fail(string message, bool showDialogs)
    {
        Debug.LogError("Train Surf: " + message);

        if (showDialogs)
        {
            EditorUtility.DisplayDialog("Train Surf", message, "OK");
        }
        else if (Application.isBatchMode)
        {
            EditorApplication.Exit(1);
        }
    }
}
