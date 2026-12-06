using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Phone-browser test build. Compression is off so a plain web server can
/// hand the files to a phone without special gzip headers.
/// </summary>
public static class WebPhoneBuild
{
    public static void Build()
    {
        string output = null;
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-buildOutput")
            {
                output = args[i + 1];
            }
        }

        if (string.IsNullOrEmpty(output))
        {
            Debug.LogError("WebGL build failed: missing -buildOutput");
            EditorApplication.Exit(1);
            return;
        }

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.initialMemorySize = 256;

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
            .Select(scene => scene.path)
            .ToArray();

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError(
                "WebGL build failed: " + report.summary.result
                + " errors=" + report.summary.totalErrors);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("WebGL build succeeded: " + output);
        EditorApplication.Exit(0);
    }
}
