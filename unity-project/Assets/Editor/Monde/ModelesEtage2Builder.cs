using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Étage 2 : branche les modèles Blender animés des gobelins sur leurs prefabs.
// Pour chaque gobelin : réglages d'import du FBX (clips nommés, boucles), matériau texturé (atlas peint par le script
// Blender, émission active pour le flash de dégâts), Animator Controller, puis le prefab : les formes provisoires sont
// retirées et remplacées par l'enfant « Modele » (FBX + Animator) et le composant AnimationsGobelin.
// Sources : blender/gobelin_epee.py, gobelin_fioles.py, gobelin_paves.py, gobelin_epines.py (+ gobelin_base.py, gobelin_rig.py) -> Assets/Modeles/Etage2/.
public static class ModelesEtage2Builder
{
    const string Dossier = "Assets/Modeles/Etage2";
    static readonly string[] Boucles = { "Attente", "Marche" };
    static readonly float[] VitesseCoups = { 0.6f, 0.6f, 0.65f };

    [MenuItem("Monde/Étage 2/Brancher le modèle du gobelin à l'épée")]
    public static void GobelinEpee()
    {
        var modele = Importer(Dossier + "/Gobelin_Epee.fbx");
        var mat = Materiau("Gobelin", Dossier + "/Gobelin_KayKit_Atlas.png");
        var ctrl = Controleur(Dossier + "/Gobelin_Epee.controller", Dossier + "/Gobelin_Epee.fbx", true);
        Brancher("Assets/Prefabs/Monde/Etage2/Gobelin_Epee.prefab", modele, mat, ctrl,
                 new[] { "Corps", "Tete", "OreilleG", "OreilleD", "Nez", "Epee" }, false, null);
    }

    [MenuItem("Monde/Étage 2/Brancher le modèle du gobelin aux fioles")]
    public static void GobelinFioles()
    {
        var modele = Importer(Dossier + "/Gobelin_Fioles.fbx");
        var mat = Materiau("Gobelin", Dossier + "/Gobelin_KayKit_Atlas.png");
        var ctrl = Controleur(Dossier + "/Gobelin_Fioles.controller", Dossier + "/Gobelin_Fioles.fbx", false);
        Brancher("Assets/Prefabs/Monde/Etage2/Gobelin_Fioles.prefab", modele, mat, ctrl,
                 new[] { "Corps", "Tete", "OreilleG", "OreilleD", "Nez", "Sacoche", "FioleEnMain" }, true, "Fiole");
    }

    [MenuItem("Monde/Étage 2/Brancher le modèle du gobelin aux épines")]
    public static void GobelinEpines()
    {
        var modele = Importer(Dossier + "/Gobelin_Epines.fbx");
        var mat = Materiau("Gobelin", Dossier + "/Gobelin_KayKit_Atlas.png");
        var ctrl = Controleur(Dossier + "/Gobelin_Epines.controller", Dossier + "/Gobelin_Epines.fbx", false);
        var provisoires = new[] { "Corps", "Tete", "OreilleG", "OreilleD", "Nez" }
            .Concat(Enumerable.Range(0, 40).Select(i => "Epine " + i)).ToArray();
        Brancher("Assets/Prefabs/Monde/Etage2/Gobelin_Epines.prefab", modele, mat, ctrl, provisoires, true, null);
    }

    [MenuItem("Monde/Étage 2/Brancher le modèle du gobelin aux pavés")]
    public static void GobelinPaves()
    {
        const string prefab = "Assets/Prefabs/Monde/Etage2/Gobelin_Paves.prefab";
        var modele = Importer(Dossier + "/Gobelin_Paves.fbx");
        var mat = Materiau("Gobelin", Dossier + "/Gobelin_KayKit_Atlas.png");
        var ctrl = Controleur(Dossier + "/Gobelin_Paves.controller", Dossier + "/Gobelin_Paves.fbx", false);
        Brancher(prefab, modele, mat, ctrl, new[] { "Corps", "Tete", "OreilleG", "OreilleD", "Nez" }, true, null);

        // Pavé tenu : le cube provisoire passe dans le poing droit du modèle ; les bras provisoires disparaissent.
        var racine = PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            var os_ = racine.transform.Find("Modele").GetComponentsInChildren<Transform>(true);
            var mainD = os_.First(t => t.name == "handslot.r");
            var avantBras = os_.First(t => t.name == "lowerarm.r");
            var ancienPave = racine.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "PaveEnMain");
            var poing = new GameObject("Main").transform;
            poing.SetParent(mainD, false);
            poing.position = mainD.position + (mainD.position - avantBras.position).normalized * 0.2f;
            if (ancienPave == null)
            {
                // Rebranchement : l'ancien pavé est parti avec l'ancien modèle ; on en refait un comme le pavé lancé.
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "PaveEnMain";
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.localScale = new Vector3(0.5f, 0.3f, 0.45f);
                var lance = new SerializedObject(racine.GetComponent<GobelinPaves>()).FindProperty("pave").objectReferenceValue as Component;
                var rl = lance != null ? lance.GetComponentInChildren<Renderer>() : null;
                if (rl != null) go.GetComponent<Renderer>().sharedMaterial = rl.sharedMaterial;
                ancienPave = go.transform;
            }
            {
                ancienPave.SetParent(poing, false);
                ancienPave.localPosition = Vector3.zero;
                ancienPave.localRotation = Quaternion.identity;
                ancienPave.gameObject.SetActive(false);
            }
            foreach (var nom in new[] { "BrasG", "BrasD" })
            {
                var t = racine.transform.Find(nom);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            var so = new SerializedObject(racine.GetComponent<GobelinPaves>());
            Champ(so, "main", poing);
            Champ(so, "paveEnMain", ancienPave);
            Champ(so, "brasGauche", null);
            Champ(so, "brasDroit", null);
            Champ(so, "animator", racine.transform.Find("Modele").GetComponent<Animator>());
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(racine, prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(racine); }
    }

    // ---------- Import du FBX : clips renommés (« Armature|Attente » -> « Attente »), boucles ----------
    static GameObject Importer(string chemin)
    {
        AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceSynchronousImport);
        var imp = (ModelImporter)AssetImporter.GetAtPath(chemin);
        imp.globalScale = 1f;
        imp.bakeAxisConversion = true;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false; imp.importLights = false;
        imp.isReadable = true; // le dortoir lit le maillage pour trouver les yeux (paupières des dormeurs)
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
            c.loopTime = Boucles.Contains(c.name);
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
    }

    // ---------- Matériau : copie de PaletteEnnemi (mat, émission prête pour le flash) avec l'atlas ----------
    static Material Materiau(string nom, string texture)
    {
        var tex = (TextureImporter)AssetImporter.GetAtPath(texture);
        if (tex != null) { tex.maxTextureSize = 1024; tex.mipmapEnabled = true; tex.SaveAndReimport(); }
        string chemin = Dossier + "/" + nom + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null)
        {
            var base_ = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/PaletteEnnemi.mat");
            mat = base_ != null ? new Material(base_) : new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, chemin);
        }
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
        mat.color = Color.white;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- Animator : attente / marche, annonce, combo de 3 coups, coup reçu, mort ----------
    static AnimatorController Controleur(string chemin, string fbx, bool combo)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
        AssetDatabase.DeleteAsset(chemin);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(chemin);
        ac.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
        ac.AddParameter("Annonce", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Attaque", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Combo", AnimatorControllerParameterType.Int);
        ac.AddParameter("Mode", AnimatorControllerParameterType.Int);     // gobelin aux pavés : 0 = lancer, 1 = balayage
        ac.AddParameter("Touche", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Mort", AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;

        AnimatorState Etat(string nom, Vector3 pos)
        {
            var e = sm.AddState(nom, pos);
            if (clips.TryGetValue(nom, out var c)) e.motion = c;
            return e;
        }
        var attente = Etat("Attente", new Vector3(300, 0));
        var marche = Etat("Marche", new Vector3(300, 120));
        bool modes = clips.ContainsKey("AnnonceBalayage");
        var annonce = Etat(modes ? "AnnonceLancer" : "Annonce", new Vector3(560, -120));
        var touche = Etat("Touche", new Vector3(560, 240));
        var mort = Etat("Mort", new Vector3(60, 300));
        sm.defaultState = attente;
        marche.speedParameterActive = true; marche.speedParameter = "Vitesse";

        // Mort en premier : prioritaire sur tout le reste.
        var tm = sm.AddAnyStateTransition(mort);
        tm.AddCondition(AnimatorConditionMode.If, 0, "Mort");
        tm.duration = 0.08f; tm.canTransitionToSelf = false;

        var t = attente.AddTransition(marche); t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Vitesse"); t.hasExitTime = false; t.duration = 0.15f;
        t = marche.AddTransition(attente); t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse"); t.hasExitTime = false; t.duration = 0.2f;

        if (combo)
        {
            for (int i = 0; i < 3; i++)
            {
                var a = Etat("Attaque" + (i + 1), new Vector3(820, -120 + i * 110));
                a.speed = VitesseCoups[i];   // calé sur le combo : coups du lutin x lenteur 2,5 (frappe vers 0,2-0,45 s)
                var ta = sm.AddAnyStateTransition(a);
                ta.AddCondition(AnimatorConditionMode.If, 0, "Attaque");
                ta.AddCondition(AnimatorConditionMode.Equals, i, "Combo");
                ta.duration = 0.06f; ta.canTransitionToSelf = true;
                var tr = a.AddTransition(attente); tr.hasExitTime = true; tr.exitTime = 0.95f; tr.duration = 0.15f;
            }
        }
        else
        {
            // Une seule attaque (lancer) : le clip commence au moment où l'attaque part.
            var noms = modes ? new[] { "Attaque", "AttaqueBalayage" } : new[] { "Attaque" };
            for (int i = 0; i < noms.Length; i++)
            {
                var a = Etat(noms[i], new Vector3(820, i * 110));
                var ta = sm.AddAnyStateTransition(a);
                ta.AddCondition(AnimatorConditionMode.If, 0, "Attaque");
                if (modes) ta.AddCondition(AnimatorConditionMode.Equals, i, "Mode");
                ta.duration = 0.04f; ta.canTransitionToSelf = true;
                var tr = a.AddTransition(attente); tr.hasExitTime = true; tr.exitTime = 0.95f; tr.duration = 0.15f;
            }
        }
        var annonces = new System.Collections.Generic.List<AnimatorState> { annonce };
        if (modes) annonces.Add(Etat("AnnonceBalayage", new Vector3(560, -240)));
        for (int i = 0; i < annonces.Count; i++)
        {
            var tan = sm.AddAnyStateTransition(annonces[i]);
            tan.AddCondition(AnimatorConditionMode.If, 0, "Annonce");
            if (modes) tan.AddCondition(AnimatorConditionMode.Equals, i, "Mode");
            tan.duration = 0.1f; tan.canTransitionToSelf = false;
            t = annonces[i].AddTransition(attente); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Annonce"); t.hasExitTime = false; t.duration = 0.15f;
        }

        var tt = sm.AddAnyStateTransition(touche);
        tt.AddCondition(AnimatorConditionMode.If, 0, "Touche");
        tt.duration = 0.05f; tt.canTransitionToSelf = true;
        t = touche.AddTransition(attente); t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.12f;

        AssetDatabase.SaveAssets();
        return ac;
    }

    // ---------- Prefab : formes provisoires -> modèle animé ----------
    static void Brancher(string cheminPrefab, GameObject modele, Material mat, AnimatorController ctrl, string[] provisoires,
                         bool declencherAttaque, string objetLance)
    {
        var racine = PrefabUtility.LoadPrefabContents(cheminPrefab);
        try
        {
            foreach (var nom in provisoires)
            {
                var t = racine.transform.Find(nom);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            var ancien = racine.transform.Find("Modele");
            if (ancien != null) Object.DestroyImmediate(ancien.gameObject);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(modele, racine.transform);
            go.name = "Modele";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // modèles KayKit (gobelin_kaykit.py) : face vers -z à l'import
            go.transform.localScale = Vector3.one;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();   // pas de ?? : les objets Unity détruits ne sont pas null pour C#
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var ennemi = racine.GetComponent<Ennemi>();
            var so = new SerializedObject(ennemi);
            var corps = go.GetComponentInChildren<SkinnedMeshRenderer>();
            Champ(so, "rendu", corps);
            Champ(so, "epee", null);
            Champ(so, "animator", anim);
            var style = so.FindProperty("styleMort"); if (style != null) style.enumValueIndex = 2;   // Personnalisee
            var duree = so.FindProperty("dureeMort"); if (duree != null) duree.floatValue = 2.1f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var ag = racine.GetComponent<AnimationsGobelin>();
            if (ag == null) ag = racine.AddComponent<AnimationsGobelin>();
            var sa = new SerializedObject(ag);
            Champ(sa, "animator", anim);
            Champ(sa, "materiauFumee", MateriauFumee());
            var da = sa.FindProperty("declencherAttaque"); if (da != null) da.boolValue = declencherAttaque;
            Transform lance = null;
            if (objetLance != null)
                lance = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == objetLance);
            Champ(sa, "objetLance", lance != null ? lance.gameObject : null);
            sa.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(racine, cheminPrefab);
            Debug.Log("Gobelin branché : " + cheminPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(racine); }
    }

    // ---------- Nuage de disparition : copie du matériau de brume (volute douce), teinte neutre ----------
    static Material MateriauFumee()
    {
        string chemin = "Assets/Materials/Monde/FumeeMort.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Monde/Brume.mat"));
            AssetDatabase.CreateAsset(mat, chemin);
        }
        if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Champ(SerializedObject so, string nom, Object valeur)
    {
        var p = so.FindProperty(nom);
        if (p != null) p.objectReferenceValue = valeur;
    }
}
