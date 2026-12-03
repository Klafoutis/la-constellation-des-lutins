using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Build WebGL d'une scène de test, directement dans le dossier du jeu sur le serveur Anatidae local.
// Ne modifie pas les Build Settings de l'équipe (la scène est passée seulement pour ce build).
// Menus : Lutins > Build WebGL de Test_Lutin, Monde > Build WebGL de Test_Salle (Anatidae local).
public static class LutinWebGLBuild
{
    const string SceneLutin = "Assets/Scenes/Test_Lutin.unity";
    const string SceneSalle = "Assets/Scenes/Test_Salle.unity";
    // Dossier du jeu dans anatidae-arcade : son nom doit rester celui de HighscoreManager.GameName.
    const string OutputFolder = "../anatidae-arcade/public/tourdesetoiles";

    [MenuItem("Lutins/Build WebGL de Test_Lutin (Anatidae local)")]
    public static void Build() => BuildScene(SceneLutin);

    [MenuItem("Monde/Build WebGL de Test_Salle (Anatidae local)")]
    public static void BuildSalle() => BuildScene(SceneSalle);

    // La démo complète (écran titre, étages, HUD) : c'est le build à tester sur la borne.
    const string SceneDemo = "Assets/Scenes/Demo_Etage1.unity";

    [MenuItem("Monde/Build WebGL de la démo (Anatidae local)")]
    public static void BuildDemo() => BuildScene(SceneDemo);

    public static void BuildDemoFromCommandLine() => Quitter(SceneDemo);

    static void BuildScene(string scene)
    {
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputFolder));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { scene },
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
            Debug.Log($"Build WebGL réussi ({Path.GetFileNameWithoutExtension(scene)}) : {output} ({summary.totalSize / (1024 * 1024)} Mo, {summary.totalTime.TotalSeconds:0} s)");
        else
            Debug.LogError($"Build WebGL échoué : {summary.result}, {summary.totalErrors} erreur(s)");
    }

    // Pour l'appel en ligne de commande (-executeMethod) : code de sortie 1 si le build échoue.
    public static void BuildFromCommandLine() => Quitter(SceneLutin);
    public static void BuildSalleFromCommandLine() => Quitter(SceneSalle);

    static void Quitter(string scene)
    {
        BuildScene(scene);
        bool ok = File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputFolder, "index.html")));
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
