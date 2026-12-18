using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Produit l'Animator Controller de la lutine, avec tous les paramètres lus par LutinAnimator,
// un état par action et les clips du modèle (Assets/Modeles/Lutin/Lutin.fbx, 18 clips nommés dans Blender).
// Menu : Lutins > (Re)créer l'Animator Controller du lutin.
// Le contrôleur existant est vidé puis refait au même endroit (même GUID : le prefab garde sa référence).
// Un clip absent du FBX laisse simplement son état vide.
public static class LutinAnimatorTemplate
{
    const string Folder = "Assets/Animations";
    const string Path = "Assets/Animations/Lutin/Lutin.controller";
    const string ModelePath = "Assets/Modeles/Lutin/Lutin.fbx";
    const float Fondu = 0.08f;

    [MenuItem("Lutins/(Re)créer l'Animator Controller du lutin")]
    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Animations");
        if (!AssetDatabase.IsValidFolder(Folder + "/Lutin")) AssetDatabase.CreateFolder(Folder, "Lutin");

        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(Path);
        Vider(ctrl);

        var clips = new Dictionary<string, AnimationClip>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ModelePath))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) clips[c.name] = c;
        if (clips.Count == 0) Debug.LogWarning($"Aucun clip trouvé dans {ModelePath} : états vides.");
        AnimationClip Clip(string nom) => clips.TryGetValue(nom, out var c) ? c : null;

        ctrl.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Palier", AnimatorControllerParameterType.Int);
        ctrl.AddParameter("Combo", AnimatorControllerParameterType.Int);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "VitesseCoup", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        ctrl.AddParameter("Attaque", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Interaction", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Esquive", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Roulade", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "VitesseEsquive", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        ctrl.AddParameter("Degats", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Mort", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Boire", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Victoire", AnimatorControllerParameterType.Trigger);

        var sm = ctrl.layers[0].stateMachine;
        sm.anyStatePosition = new Vector3(40, 140);
        sm.entryPosition = new Vector3(40, 0);
        sm.exitPosition = new Vector3(40, 380);

        var repos = sm.AddState("Repos", new Vector3(300, 0));
        repos.motion = Clip("Attente");

        // Course : marche puis course selon la vitesse (0 attente, 0,4 marche, 1 course).
        var course = sm.AddState("Course", new Vector3(300, 120));
        var arbre = new BlendTree { name = "Locomotion", blendParameter = "Vitesse", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(arbre, ctrl);
        arbre.AddChild(Clip("Attente"), 0f);
        arbre.AddChild(Clip("Marche"), 0.4f);
        arbre.AddChild(Clip("Course"), 1f);
        course.motion = arbre;

        // Trois coups : le clip dure exactement le temps du coup (VitesseCoup, rempli par LutinAnimator).
        var coups = new AnimatorState[3];
        for (int i = 0; i < 3; i++)
        {
            coups[i] = sm.AddState("Coup" + (i + 1), new Vector3(620, -120 + i * 60));
            coups[i].motion = Clip("Coup" + (i + 1));
            coups[i].speedParameterActive = true;
            coups[i].speedParameter = "VitesseCoup";
        }
        var interaction = sm.AddState("Interaction", new Vector3(620, 60));
        interaction.motion = Clip("Interagir");
        var roulade = sm.AddState("Roulade", new Vector3(620, 120));
        var pasDeCote = sm.AddState("PasDeCote", new Vector3(620, 180));
        var degats = sm.AddState("Degats", new Vector3(620, 240));
        degats.motion = Clip("Touche");
        var boire = sm.AddState("Boire", new Vector3(620, 300));
        boire.motion = Clip("Boire");
        var victoire = sm.AddState("Victoire", new Vector3(620, 360));
        victoire.motion = Clip("Victoire");
        var mort = sm.AddState("Mort", new Vector3(300, 300));
        mort.motion = Clip("Mort");
        var reveil = sm.AddState("Reveil", new Vector3(300, 400));
        reveil.motion = Clip("Reveil");
        sm.defaultState = repos;

        // L'esquive dure exactement le temps de l'esquive du code (selon le poids).
        foreach (var s in new[] { roulade, pasDeCote })
        {
            s.motion = Clip("Esquive");
            s.speedParameterActive = true;
            s.speedParameter = "VitesseEsquive";
        }

        // Repos <-> Course selon la vitesse
        var t = repos.AddTransition(course); Instant(t, 0.1f); t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Vitesse");
        t = course.AddTransition(repos); Instant(t, 0.1f); t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse");

        // Actions depuis n'importe quel état (sauf mort), puis retour au repos à la fin du clip
        for (int i = 0; i < 3; i++)
        {
            var c = AnyTo(sm, coups[i], "Attaque");
            c.AddCondition(AnimatorConditionMode.Equals, i, "Combo");
            c.canTransitionToSelf = true;
        }
        AnyTo(sm, interaction, "Interaction");
        AnyTo(sm, degats, "Degats");
        AnyTo(sm, boire, "Boire");
        AnyTo(sm, victoire, "Victoire");
        var r = AnyTo(sm, roulade, "Esquive"); r.AddCondition(AnimatorConditionMode.If, 0, "Roulade");
        var p = AnyTo(sm, pasDeCote, "Esquive"); p.AddCondition(AnimatorConditionMode.IfNot, 0, "Roulade");
        foreach (var s in new[] { coups[0], coups[1], coups[2], interaction, roulade, pasDeCote, degats, boire, victoire, reveil })
        {
            var back = s.AddTransition(repos);
            back.hasExitTime = true;
            back.exitTime = 0.95f;
            // Après un coup, la lutine revient en garde en douceur.
            back.duration = System.Array.IndexOf(coups, s) >= 0 ? 0.15f : 0.05f;
        }
        // Ramasser, boire, se relever : la joueuse qui repart au joystick coupe l'animation.
        foreach (var s in new[] { interaction, boire, reveil })
        {
            var partir = s.AddTransition(course);
            Instant(partir, 0.15f);
            partir.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Vitesse");
        }

        // Mort (clip joué une fois, la lutine reste couchée), puis réveil à la résurrection
        var toDeath = sm.AddAnyStateTransition(mort);
        Instant(toDeath);
        toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0, "Mort");
        var revive = mort.AddTransition(reveil); Instant(revive); revive.AddCondition(AnimatorConditionMode.IfNot, 0, "Mort");

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log($"Animator Controller du lutin (re)créé : {Path} ({clips.Count} clips trouvés)");
    }

    // Vide le contrôleur (paramètres, couches et sous-assets) sans le supprimer, pour garder son GUID.
    static void Vider(AnimatorController ctrl)
    {
        while (ctrl.parameters.Length > 0) ctrl.RemoveParameter(0);
        while (ctrl.layers.Length > 0) ctrl.RemoveLayer(0);
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Path))
            if (o != null && o != ctrl && !(o is AnimatorController)) Object.DestroyImmediate(o, true);
        ctrl.AddLayer("Base Layer");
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

    static void Instant(AnimatorStateTransition t, float duree = Fondu)
    {
        t.hasExitTime = false;
        t.duration = duree;
    }

    // Pour l'appel en ligne de commande (-executeMethod).
    public static void CreateFromCommandLine()
    {
        Create();
        EditorApplication.Exit(0);
    }
}
