using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Boss de l'étage 2 (les quatre chefs gobelins) : importe les modèles Blender (blender/gobelin_kaykit.py chef1..chef4
// -> Assets/Modeles/Etage2/Boss/Chef_N.fbx), crée leurs matériaux et Animator Controllers, le prefab du boss (un
// enfant par phase, un seul visible à la fois) et une salle de boss provisoire (20 x 20) pour la banque de l'étage 2.
public static class BossEtage2Builder
{
    const string Dossier = "Assets/Modeles/Etage2/Boss";
    const string PrefabBoss = "Assets/Prefabs/Monde/Etage2/Boss_Etage2.prefab";
    const string SalleOrigine = "Assets/Prefabs/Salles/Etage1/Speciales/Salle_Boss.prefab";
    const string SalleBoss = "Assets/Prefabs/Salles/Etage2/Speciales/Salle_Boss_Chefs.prefab";
    const string Banque = "Assets/Data/Salles/BanqueSalles_Etage2.asset";
    static readonly string[] Boucles = { "Attente", "Marche", "Course", "Tourbillon", "Spirale", "Rayon", "Garde", "Trone" };

    [MenuItem("Monde/Boss étage 2/Brancher les chefs gobelins et la salle du boss")]
    public static void Tout()
    {
        var atlas = Materiau("Chef", Dossier + "/Chef_Atlas.png", Color.black);
        var etoile = Materiau("Chef_Etoile", null, new Color(1f, 0.75f, 0.3f) * 1.6f);
        etoile.color = new Color(1f, 0.85f, 0.45f);
        var modeles = new GameObject[4];
        var ctrls = new AnimatorController[4];
        for (int i = 0; i < 4; i++)
        {
            string fbx = Dossier + "/Chef_" + (i + 1) + ".fbx";
            var manteau = Materiau("Chef_Manteau_" + (i + 1), Dossier + "/Chef_Manteau_" + (i + 1) + ".png", Color.black);
            modeles[i] = Importer(fbx, atlas, manteau, etoile);
            ctrls[i] = Controleur(Dossier + "/Chef_" + (i + 1) + ".controller", fbx);
        }
        var boss = CreerPrefab(modeles, ctrls);
        CreerSalle(boss);
        AssetDatabase.SaveAssets();
        Debug.Log("Boss de l'étage 2 branché : " + PrefabBoss + ", salle " + SalleBoss);
    }

    static GameObject Importer(string chemin, Material atlas, Material manteau, Material etoile)
    {
        AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceSynchronousImport);
        var imp = (ModelImporter)AssetImporter.GetAtPath(chemin);
        imp.globalScale = 1f;
        imp.bakeAxisConversion = true;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        imp.importCameras = false; imp.importLights = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Gobelin"), atlas);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Manteau"), manteau);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Etoile"), etoile);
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

    // Copie de PaletteEnnemi (émission prête pour le flash de dégâts) avec sa texture.
    static Material Materiau(string nom, string texture, Color emission)
    {
        string chemin = Dossier + "/" + nom + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null)
        {
            var base_ = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/PaletteEnnemi.mat");
            mat = base_ != null ? new Material(base_) : new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, chemin);
        }
        if (texture != null)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(texture);
            if (ti != null) { ti.maxTextureSize = 1024; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            mat.color = Color.white;
        }
        else mat.mainTexture = null;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Attente par défaut, Marche / Course selon « Vitesse » ; chaque autre clip a son déclencheur du même nom
    // (depuis n'importe quel état), puis revient à l'attente, sauf la mort qui reste figée.
    static AnimatorController Controleur(string chemin, string fbx)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
        AssetDatabase.DeleteAsset(chemin);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(chemin);
        ac.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
        var sm = ac.layers[0].stateMachine;
        var attente = sm.AddState("Attente", new Vector3(300, 0));
        if (clips.TryGetValue("Attente", out var ca)) attente.motion = ca;
        sm.defaultState = attente;
        string dep = clips.ContainsKey("Marche") ? "Marche" : "Course";
        if (clips.ContainsKey(dep))
        {
            var m = sm.AddState(dep, new Vector3(300, 120)); m.motion = clips[dep];
            var t = attente.AddTransition(m); t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Vitesse"); t.hasExitTime = false; t.duration = 0.2f;
            t = m.AddTransition(attente); t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse"); t.hasExitTime = false; t.duration = 0.25f;
        }
        int i = 0;
        foreach (var kv in clips)
        {
            if (kv.Key == "Attente" || kv.Key == dep) continue;
            ac.AddParameter(kv.Key, AnimatorControllerParameterType.Trigger);
            var e = sm.AddState(kv.Key, new Vector3(620, -200 + i++ * 70)); e.motion = kv.Value;
            var ta = sm.AddAnyStateTransition(e);
            ta.AddCondition(AnimatorConditionMode.If, 0, kv.Key);
            ta.duration = 0.12f; ta.canTransitionToSelf = false;
            if (kv.Key == "Mort" || kv.Key == "Trone") continue;   // figé : la mort ; en boucle jusqu'au « Lever » : le trône
            var tr = e.AddTransition(attente);
            tr.hasExitTime = true; tr.exitTime = Boucles.Contains(kv.Key) ? 3f : 0.92f; tr.duration = 0.2f;
        }
        AssetDatabase.SaveAssets();
        return ac;
    }

    static GameObject CreerPrefab(GameObject[] modeles, AnimatorController[] ctrls)
    {
        var existant = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBoss);
        var racine = existant != null ? PrefabUtility.LoadPrefabContents(PrefabBoss) : new GameObject("Boss étage 2");
        try
        {
            if (racine.GetComponent<CharacterController>() == null) racine.AddComponent<CharacterController>();
            var boss = racine.GetComponent<BossEtage2>();
            bool neuf = boss == null;
            if (neuf) boss = racine.AddComponent<BossEtage2>();
            var so = new SerializedObject(boss);
            var chefs = so.FindProperty("chefs");
            chefs.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var ancien = racine.transform.Find("Chef_" + (i + 1));
                if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(modeles[i], racine.transform);
                go.name = "Chef_" + (i + 1);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // le modèle Blender regarde vers -y
                var anim = go.GetComponent<Animator>();
                if (anim == null) anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrls[i];
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
                go.SetActive(i == 0);
                chefs.GetArrayElementAtIndex(i).objectReferenceValue = go;
            }
            so.FindProperty("plomb").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monde/Projectile.prefab")?.GetComponent<Projectile>();
            var fioles = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monde/Etage2/Gobelin_Fioles.prefab")?.GetComponent<GobelinFioles>();
            if (fioles != null) so.FindProperty("grenade").objectReferenceValue = new SerializedObject(fioles).FindProperty("fiole").objectReferenceValue;
            so.FindProperty("materiauOrbe").objectReferenceValue = Materiau("Chef_Orbe", null, new Color(0.5f, 1.4f, 0.6f));
            if (neuf)
            {
                so.FindProperty("vieMax").floatValue = 1200f;
                so.FindProperty("degats").floatValue = 20f;
                so.FindProperty("vitesse").floatValue = 2.6f;
                so.FindProperty("forceRecul").floatValue = 0f;
                so.FindProperty("dureeEtourdi").floatValue = 0f;
                so.FindProperty("styleMort").enumValueIndex = 2;   // Personnalisee : fumée, étoile, victoire
                so.FindProperty("dureeMort").floatValue = 8f;
                so.FindProperty("nomAffiche").stringValue = "Les quatre chefs gobelins";
                Lignes(so.FindProperty("repliquesDebut"), new[,] {
                    { "Le chef du haut", "(Texte provisoire) Des lutins ? Dans NOTRE salle du trône ?" },
                    { "Les chefs d'en dessous", "(Texte provisoire) Tiens-toi droit, on te porte, nous !" } });
                Lignes(so.FindProperty("repliquesDerniere"), new[,] {
                    { "Le dernier chef", "(Texte provisoire) Plus personne pour me porter... Tant pis, la couronne est à moi !" } });
                Lignes(so.FindProperty("repliquesMort"), new[,] {
                    { "Le dernier chef", "(Texte provisoire) Elle brillait si fort, cette étoile... Prenez-la." } });
            }
            // Bibliothèque des gnomes (16/12) : début du combat au saut du trône. Remplacé seulement si le texte est
            // encore le provisoire de Claude (Roman écrira les siens).
            var debut = so.FindProperty("repliquesDebut");
            if (debut.arraySize == 0 || debut.GetArrayElementAtIndex(0).FindPropertyRelative("texte").stringValue.StartsWith("(Texte provisoire) Des lutins"))
                Lignes(debut, new[,] {
                    { "Le chef du haut", "(Texte provisoire) Chut ! Je lis ! ... Bon. Ces gribouillis de gnomes, ça se lit dans quel sens ?" },
                    { "Les chefs d'en dessous", "(Texte provisoire) Chef ! Des lutins ! Ils cherchent l'escalier secret !" },
                    { "Le chef du haut", "(Texte provisoire) Personne ne monte dans la tour. Personne ! Le marteau, vite !" } });
            so.ApplyModifiedPropertiesWithoutUndo();
            var cc = racine.GetComponent<CharacterController>();
            cc.radius = 0.85f; cc.height = 3.2f; cc.center = new Vector3(0f, 1.6f + cc.skinWidth, 0f);
            return PrefabUtility.SaveAsPrefabAsset(racine, PrefabBoss);
        }
        finally
        {
            if (existant != null) PrefabUtility.UnloadPrefabContents(racine); else Object.DestroyImmediate(racine);
        }
    }

    static void Lignes(SerializedProperty p, string[,] lignes)
    {
        p.arraySize = lignes.GetLength(0);
        for (int i = 0; i < p.arraySize; i++)
        {
            var e = p.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("nom").stringValue = lignes[i, 0];
            e.FindPropertyRelative("texte").stringValue = lignes[i, 1];
        }
    }

    // Salle du boss : la bibliothèque des gnomes (Roman, 16/12 ; SalleBibliothequeBuilder), 24 x 22 m, construite sur
    // la salle de boss de base : dalles sur toute la surface, les chefs assis sur le trône de livres au fond.
    static void CreerSalle(GameObject boss)
    {
        var racine = PrefabUtility.LoadPrefabContents(SalleOrigine);
        try
        {
            racine.name = "Salle du boss (bibliothèque des gnomes)";
            int lx = SalleBibliothequeBuilder.LX, lz = SalleBibliothequeBuilder.LZ;
            var sol = racine.transform.Find("Sol");
            if (sol != null) sol.localScale = new Vector3(lx, 0.2f, lz);
            var dalles = racine.transform.Find("Dalles");
            if (dalles != null)
            {
                var modeles = dalles.Cast<Transform>().ToArray();
                var alea = new System.Random(12);
                for (int x = -lx / 2 + 1; x < lx / 2; x += 2)
                    for (int z = -lz / 2 + 1; z < lz / 2; z += 2)
                    {
                        if (Mathf.Abs(x) <= 5 && Mathf.Abs(z) <= 5) continue;
                        var d = Object.Instantiate(modeles[alea.Next(modeles.Length)].gameObject, dalles);
                        d.name = "Dalle";
                        d.transform.localPosition = new Vector3(x, 0f, z);
                    }
            }
            var ennemis = racine.transform.Find("Ennemis");
            foreach (Transform e in ennemis.Cast<Transform>().ToArray()) Object.DestroyImmediate(e.gameObject);
            var b = (GameObject)PrefabUtility.InstantiatePrefab(boss, ennemis);
            b.transform.localPosition = new Vector3(0f, 0f, 4.1f);   // au départ du combat, il est replacé sur le trône
            b.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            SalleBibliothequeBuilder.Habiller(racine);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SalleBoss));
            var prefab = PrefabUtility.SaveAsPrefabAsset(racine, SalleBoss);

            var banque = AssetDatabase.LoadAssetAtPath<BanqueSalles>(Banque);
            if (banque != null)
            {
                banque.salleBoss = prefab.GetComponent<ModeleSalle>();
                EditorUtility.SetDirty(banque);
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(racine); }
    }
}
