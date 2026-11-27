using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Crée l'Animator Controller modèle du lutin, avec tous les paramètres lus par LutinAnimator
// et un état par action. La créa n'a plus qu'à glisser ses clips dans les états (champ Motion).
// Menu : Lutins > Créer l'Animator Controller modèle du lutin.
public static class LutinAnimatorTemplate
{
    const string Folder = "Assets/Animations";
    const string Path = "Assets/Animations/Lutin/Lutin.controller";

    [MenuItem("Lutins/Créer l'Animator Controller modèle du lutin")]
    public static void Create()
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Path) != null)
        {
            Debug.LogWarning($"{Path} existe déjà : rien n'est écrasé. Supprime-le d'abord pour le recréer.");
            return;
        }
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Animations");
        if (!AssetDatabase.IsValidFolder(Folder + "/Lutin")) AssetDatabase.CreateFolder(Folder, "Lutin");

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(Path);
        ctrl.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Palier", AnimatorControllerParameterType.Int);
        ctrl.AddParameter("Attaque", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Interaction", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Esquive", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Roulade", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "VitesseEsquive", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        ctrl.AddParameter("Degats", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Mort", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;
        var repos = sm.AddState("Repos", new Vector3(300, 0));
        var course = sm.AddState("Course", new Vector3(300, 120));
        var attaque = sm.AddState("Attaque", new Vector3(600, -60));
        var interaction = sm.AddState("Interaction", new Vector3(600, 20));
        var roulade = sm.AddState("Roulade", new Vector3(600, 100));
        var pasDeCote = sm.AddState("PasDeCote", new Vector3(600, 180));
        var degats = sm.AddState("Degats", new Vector3(600, 260));
        var mort = sm.AddState("Mort", new Vector3(300, 300));
        sm.defaultState = repos;

        // L'esquive dure exactement le temps de l'esquive du code (selon le poids).
        foreach (var s in new[] { roulade, pasDeCote })
        {
            s.speedParameterActive = true;
            s.speedParameter = "VitesseEsquive";
        }

        // Repos <-> Course selon la vitesse
        var t = repos.AddTransition(course); Instant(t); t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Vitesse");
        t = course.AddTransition(repos); Instant(t); t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse");

        // Actions depuis n'importe quel état (sauf mort), puis retour au repos à la fin du clip
        AnyTo(sm, attaque, "Attaque");
        AnyTo(sm, interaction, "Interaction");
        AnyTo(sm, degats, "Degats");
        var r = AnyTo(sm, roulade, "Esquive"); r.AddCondition(AnimatorConditionMode.If, 0, "Roulade");
        var p = AnyTo(sm, pasDeCote, "Esquive"); p.AddCondition(AnimatorConditionMode.IfNot, 0, "Roulade");
        foreach (var s in new[] { attaque, interaction, roulade, pasDeCote, degats })
        {
            var back = s.AddTransition(repos);
            back.hasExitTime = true;
            back.exitTime = 0.95f;
            back.duration = 0.05f;
        }

        // Mort, puis retour au repos à la résurrection
        var toDeath = sm.AddAnyStateTransition(mort);
        Instant(toDeath);
        toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0, "Mort");
        var revive = mort.AddTransition(repos); Instant(revive); revive.AddCondition(AnimatorConditionMode.IfNot, 0, "Mort");

        AssetDatabase.SaveAssets();
        Debug.Log($"Animator Controller modèle créé : {Path}");
    }

    static AnimatorStateTransition AnyTo(AnimatorStateMachine sm, AnimatorState target, string trigger)
    {
        var t = sm.AddAnyStateTransition(target);
        Instant(t);
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, trigger);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "Mort");
        return t;
    }

    static void Instant(AnimatorStateTransition t)
    {
        t.hasExitTime = false;
        t.duration = 0.05f;
    }

    // Pour l'appel en ligne de commande (-executeMethod).
    public static void CreateFromCommandLine()
    {
        Create();
        EditorApplication.Exit(0);
    }
}
