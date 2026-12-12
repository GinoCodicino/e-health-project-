using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor-only, read-only audit. Nothing is deleted, moved, or edited.
public static class Level02CleanupAudit
{
    static readonly HashSet<string> OldScripts = new HashSet<string>(StringComparer.Ordinal)
    {
        "RiverFishingGame.cs", "RescueDressingDrag.cs",
        "ForestBucketArt.cs", "IngressoBaitaGenerator.cs"
    };

    static readonly HashSet<string> TextExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".json", ".txt", ".xml", ".uxml", ".uss", ".shader", ".hlsl",
        ".asmdef", ".asmref", ".inputactions", ".yaml", ".yml", ".csv"
    };

    [MenuItem("Tools/Cleanup/Audit Level 02 and Peter")]
    public static void Audit()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Cleanup] Esci da Play Mode.");
            return;
        }

        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("[Cleanup] Salva tutte le scene prima di eseguire il controllo.");
                return;
            }

        string[] paths = AssetDatabase.GetAllAssetPaths()
            .Where(p => (p.StartsWith("Assets/") || p.StartsWith("Packages/"))
                     && !AssetDatabase.IsValidFolder(p)).ToArray();

        string[] candidates = paths.Where(p =>
            (p.StartsWith("Assets/", StringComparison.Ordinal) &&
             OldScripts.Contains(Path.GetFileName(p))) ||
            (p.StartsWith("Assets/PeterAgeGenerated/", StringComparison.Ordinal) &&
             (p.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) ||
              p.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))))
            .OrderBy(p => p).ToArray();

        var refs = candidates.ToDictionary(p => p, p => new HashSet<string>());
        var needles = candidates.ToDictionary(p => p, p =>
            new Regex(@"\b" + Regex.Escape(Path.GetFileNameWithoutExtension(p)) + @"\b",
                      RegexOptions.CultureInvariant));
        var guid = candidates.ToDictionary(p => p, p => AssetDatabase.AssetPathToGUID(p));
        var issues = new List<string>();
        var cancelled = false;

        try
        {
            for (int i = 0; i < paths.Length; i++)
            {
                string p = paths[i];
                if (i % 40 == 0 &&
                    EditorUtility.DisplayCancelableProgressBar("Audit pulizia (sola lettura)",
                        p, (float)i / Math.Max(1, paths.Length)))
                {
                    cancelled = true;
                    break;
                }

                // Unity's imported dependency index also covers binary serialized assets.
                try
                {
                    foreach (string d in AssetDatabase.GetDependencies(p, false))
                        if (d != p && refs.TryGetValue(d, out var set))
                            set.Add(p + " [dipendenza Unity]");
                }
                catch (Exception ex) { issues.Add(p + ": " + ex.Message); }

                // Search for references in source and data, including dynamic string use.
                string ext = Path.GetExtension(p);
                if (!TextExtensions.Contains(ext) ||
                    Path.GetFileName(p) == "Level02CleanupAudit.cs") continue;

                try
                {
                    string actualPath = p;
                    if (p.StartsWith("Packages/"))
                    {
                        var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(p);
                        if (pkg != null && p.StartsWith(pkg.assetPath + "/"))
                            actualPath = Path.Combine(pkg.resolvedPath, p.Substring(pkg.assetPath.Length + 1));
                    }
                    if (!File.Exists(actualPath))
                    {
                        issues.Add(p + ": testo non accessibile");
                        continue;
                    }
                    string content = File.ReadAllText(actualPath);
                    foreach (string c in candidates)
                    {
                        if (c == p) continue;
                        if (needles[c].IsMatch(content) ||
                            content.IndexOf(c, StringComparison.Ordinal) >= 0 ||
                            (!string.IsNullOrEmpty(guid[c]) &&
                             content.IndexOf(guid[c], StringComparison.OrdinalIgnoreCase) >= 0))
                            refs[c].Add(p + " [testo]");
                    }
                }
                catch (Exception ex) { issues.Add(p + ": " + ex.Message); }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        var report = new StringBuilder();
        report.AppendLine("=== AUDIT PULIZIA LEVEL 02 / PETER ===");
        report.AppendLine(cancelled ? "ANNULLATO - NON USARE PER ELIMINARE" :
            issues.Count > 0 ? "INCOMPLETO - controlli non riusciti: " + issues.Count :
            "Scansione terminata.");
        report.AppendLine("Nessuna modifica effettuata. Riferimenti trovati:");
        foreach (string p in candidates)
        {
            report.AppendLine();
            report.AppendLine(p);
            report.AppendLine(refs[p].Count == 0
                ? "  0 riferimenti rilevati - candidato, non eliminazione automatica."
                : "  CONSERVARE / verificare (" + refs[p].Count + " riferimenti)");
            foreach (string r in refs[p].OrderBy(x => x)) report.AppendLine("    " + r);
        }
        foreach (string name in OldScripts.OrderBy(x => x))
            if (!candidates.Any(p => Path.GetFileName(p) == name))
                report.AppendLine(name + ": non presente");
        foreach (string issue in issues.Take(15)) report.AppendLine("AVVISO: " + issue);
        report.AppendLine();
        report.AppendLine("Prima di cancellare: verificare eventuali usi dinamici e testare le quest.");
        Debug.Log(report.ToString());
    }
}
