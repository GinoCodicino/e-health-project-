using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the flashback video of level 3 (menu Tools > Flashback > Rebuild video): photos of the
/// Mer de Glace timelapse put together by FlashbackMontage, written to Assets/Video/Flashback.mp4.
/// Needs ffmpeg installed (e.g. brew install ffmpeg).
/// </summary>
public static class FlashbackVideoBuilder
{
    const string Timelapse = "Assets/Scenes/Level3_Data/merdeglacetimelapseEN.mp4";
    const string Font = "Assets/Resources/ClimbGame/HudFont.ttf";
    const string Output = "Assets/Video/Flashback.mp4";

    [MenuItem("Tools/Flashback/Rebuild video")]
    public static void RebuildVideo()
    {
        string ffmpeg = FindFfmpeg();
        if (ffmpeg == null)
        {
            EditorUtility.DisplayDialog("Flashback", "ffmpeg was not found. Install it (brew install ffmpeg) and try again.", "OK");
            return;
        }
        string work = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/Flashback"));
        if (Directory.Exists(work)) Directory.Delete(work, true);
        Directory.CreateDirectory(work);

        try
        {
            for (int i = 0; i < FlashbackMontage.Stills.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Flashback", $"Photo {FlashbackMontage.Stills[i].year}", 0.5f * i / FlashbackMontage.Stills.Length);
                Run(ffmpeg, FlashbackMontage.ExtractArgs(i, Path.GetFullPath(Timelapse)), work);
            }

            // ffmpeg runs in the work folder: no paths (with spaces) inside the filter graph
            File.Copy(Path.GetFullPath(Font), Path.Combine(work, "font.ttf"), true);
            File.WriteAllText(Path.Combine(work, "graph.txt"), FlashbackMontage.Graph());

            EditorUtility.DisplayProgressBar("Flashback", "Encoding the video (ffmpeg)...", 0.6f);
            string output = Path.GetFullPath(Output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            Run(ffmpeg, FlashbackMontage.EncodeArgs(output), work);

            AssetDatabase.ImportAsset(Output);
            UnityEngine.Debug.Log($"Flashback video rebuilt: {Output}");
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError("Flashback video: " + e.Message);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static void Run(string ffmpeg, string args, string workingDirectory)
    {
        var process = Process.Start(new ProcessStartInfo(ffmpeg, args)
        {
            UseShellExecute = false, RedirectStandardError = true, CreateNoWindow = true,
            WorkingDirectory = workingDirectory
        });
        string errors = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new System.Exception("ffmpeg failed: " + errors);
    }

    static string FindFfmpeg()
    {
        foreach (var path in new[] { "/opt/homebrew/bin/ffmpeg", "/usr/local/bin/ffmpeg", "/usr/bin/ffmpeg", "C:/ffmpeg/bin/ffmpeg.exe" })
            if (File.Exists(path)) return path;
        return null;
    }
}
