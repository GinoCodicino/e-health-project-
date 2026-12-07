using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Builds the flashback video of level 3 (menu Tools > Flashback > Rebuild video).
/// The same camera moves are rendered in Level3_grandpa (today) and in Level3Snow (grandpa's time);
/// each shot shows today for its first half and cuts to the snowy past in the middle of the move.
/// Then comes the Mer de Glace timelapse, and ffmpeg writes Assets/Video/Flashback.mp4.
/// Nothing is added to the scenes: a temporary camera is created and destroyed, and the player and
/// the quest pages are hidden only while rendering. Needs ffmpeg installed (e.g. brew install ffmpeg).
/// </summary>
public static class FlashbackShotRenderer
{
    public const int Width = 1920, Height = 1080, Fps = 30;

    const string TodayScene = "Assets/Scenes/Level3_grandpa.unity";
    const string PastScene = "Assets/Scenes/Level3Snow.unity";
    const string Timelapse = "Assets/Scenes/Level3_Data/merdeglacetimelapseEN.mp4";
    const string Output = "Assets/Video/Flashback.mp4";
    // hidden while rendering (only exist in today's scene)
    static readonly string[] HiddenWhileRendering = { "main_character", "LeoSheetQuest" };

    [MenuItem("Tools/Flashback/Rebuild video")]
    public static void RebuildVideo()
    {
        string ffmpeg = FindFfmpeg();
        if (ffmpeg == null)
        {
            EditorUtility.DisplayDialog("Flashback", "ffmpeg was not found. Install it (brew install ffmpeg) and try again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string previous = EditorSceneManager.GetActiveScene().path;
        string work = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/Flashback"));
        if (Directory.Exists(work)) Directory.Delete(work, true);

        try
        {
            RenderScene(TodayScene, Path.Combine(work, "today"), 0f);
            RenderScene(PastScene, Path.Combine(work, "past"), 0.5f);

            // today for the first half of each shot, the past for the second half
            string seq = Path.Combine(work, "seq");
            Directory.CreateDirectory(seq);
            int n = 0;
            foreach (var shot in Shots)
            {
                int frames = Mathf.RoundToInt(shot.seconds * Fps), half = frames / 2;
                for (int i = 0; i < frames; i++)
                {
                    string from = Path.Combine(work, i < half ? "today" : "past", shot.name, $"frame_{i:0000}.png");
                    File.Copy(from, Path.Combine(seq, $"f_{n++:0000}.png"));
                }
            }

            EditorUtility.DisplayProgressBar("Flashback", "Encoding the video (ffmpeg)...", 0.95f);
            float shotsLength = n / (float)Fps;
            string output = Path.GetFullPath(Output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            string args =
                $"-v error -y -framerate {Fps} -i \"{Path.Combine(seq, "f_%04d.png")}\" -i \"{Path.GetFullPath(Timelapse)}\" " +
                $"-filter_complex \"[0:v]fps={Fps},scale={Width}:{Height},setsar=1,format=yuv420p,fade=t=out:st={shotsLength - 0.3f:0.###}:d=0.3[a];" +
                $"[1:v]fps={Fps},scale={Width}:{Height},setsar=1,format=yuv420p[b];[a][b]concat=n=2:v=1:a=0[v]\" " +
                $"-map \"[v]\" -an -c:v libx264 -preset slow -crf 20 -pix_fmt yuv420p -movflags +faststart \"{output}\"";
            var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ffmpeg, args)
            {
                UseShellExecute = false, RedirectStandardError = true, CreateNoWindow = true
            });
            string errors = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new System.Exception("ffmpeg failed: " + errors);
            AssetDatabase.ImportAsset(Output);
            Debug.Log($"Flashback video rebuilt: {Output}");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Flashback video: " + e.Message);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }
    }

    // Opens the scene, renders every shot (hiding the player and the pages), never saves it.
    static void RenderScene(string scenePath, string folder, float progress)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var hidden = new List<GameObject>();
        foreach (var name in HiddenWhileRendering)
        {
            var go = GameObject.Find(name);
            if (go != null && go.activeSelf) { go.SetActive(false); hidden.Add(go); }
        }
        try
        {
            for (int i = 0; i < Shots.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Flashback", $"{Path.GetFileNameWithoutExtension(scenePath)}: {Shots[i].name}", progress + 0.45f * i / Shots.Length);
                RenderShot(Shots[i], folder);
            }
        }
        finally
        {
            foreach (var go in hidden) go.SetActive(true);
        }
    }

    static string FindFfmpeg()
    {
        foreach (var path in new[] { "/opt/homebrew/bin/ffmpeg", "/usr/local/bin/ffmpeg", "/usr/bin/ffmpeg", "C:/ffmpeg/bin/ffmpeg.exe" })
            if (File.Exists(path)) return path;
        return null;
    }

    /// <summary>A slow camera move: from one pose to another, always looking at a target.</summary>
    public struct Shot
    {
        public string name;
        public Vector3 fromPos, toPos, fromTarget, toTarget;
        public float seconds, fov;
    }

    public static readonly Shot[] Shots =
    {
        new Shot { name = "1_valley", fromPos = new Vector3(-2f, 5f, -8f), toPos = new Vector3(2f, 5.6f, -3f),
                   fromTarget = new Vector3(110f, 75f, 125f), toTarget = new Vector3(110f, 78f, 125f), seconds = 3f, fov = 50f },
        new Shot { name = "2_slope", fromPos = new Vector3(40f, 15f, 40f), toPos = new Vector3(43f, 16.5f, 42f),
                   fromTarget = new Vector3(125f, 104f, 140f), toTarget = new Vector3(125f, 116f, 140f), seconds = 3f, fov = 50f },
        new Shot { name = "3_camp", fromPos = new Vector3(-3f, 3.2f, 20f), toPos = new Vector3(-0.5f, 3.2f, 17.5f),
                   fromTarget = new Vector3(22f, 1.5f, 4f), toTarget = new Vector3(24f, 1.5f, 6f), seconds = 3f, fov = 50f },
    };

    /// <summary>Renders one shot of the open scene into folder/&lt;shot name&gt;/frame_0000.png ...</summary>
    public static int RenderShot(Shot shot, string folder)
    {
        string dir = Path.Combine(folder, shot.name);
        Directory.CreateDirectory(dir);

        var go = new GameObject("TEMP_FlashbackCamera") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = shot.fov;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 3000f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        int frames = Mathf.RoundToInt(shot.seconds * Fps);
        try
        {
            for (int i = 0; i < frames; i++)
            {
                float t = frames > 1 ? Mathf.SmoothStep(0f, 1f, i / (float)(frames - 1)) : 0f;
                Vector3 pos = Vector3.Lerp(shot.fromPos, shot.toPos, t);
                Vector3 target = Vector3.Lerp(shot.fromTarget, shot.toTarget, t);
                go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"frame_{i:0000}.png"), tex.EncodeToPNG());
            }
        }
        finally
        {
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
        return frames;
    }
}
