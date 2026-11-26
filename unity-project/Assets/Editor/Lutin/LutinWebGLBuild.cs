using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Build WebGL de la scène Test_Lutin, directement dans le dossier du jeu sur le serveur Anatidae local.
// Ne modifie pas les Build Settings de l'équipe (la scène est passée seulement pour ce build).
// Menu : Lutins > Build WebGL de Test_Lutin (Anatidae local).
public static class LutinWebGLBuild
{
    const string ScenePath = "Assets/Scenes/Test_Lutin.unity";
    // Dossier du jeu dans anatidae-arcade : son nom doit rester celui de HighscoreManager.GameName.
    const string OutputFolder = "../anatidae-arcade/public/tourdesetoiles";

    [MenuItem("Lutins/Build WebGL de Test_Lutin (Anatidae local)")]
    public static void Build()
    {
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputFolder));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
            Debug.Log($"Build WebGL réussi : {output} ({summary.totalSize / (1024 * 1024)} Mo, {summary.totalTime.TotalSeconds:0} s)");
        else
            Debug.LogError($"Build WebGL échoué : {summary.result}, {summary.totalErrors} erreur(s)");
    }

    // Pour l'appel en ligne de commande (-executeMethod) : code de sortie 1 si le build échoue.
    public static void BuildFromCommandLine()
    {
        Build();
        bool ok = File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputFolder, "index.html")));
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
