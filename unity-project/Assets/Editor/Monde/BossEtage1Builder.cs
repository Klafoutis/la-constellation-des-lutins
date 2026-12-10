using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Boss de l'étage 1 (dragon de pierre puis magicien) :
//  - importe blender/dragon.py -> Assets/Modeles/Etage1/Boss_Dragon.fbx (clips, matériaux : pierre = PaletteEnnemi,
//    yeux et étoile = Yeux, fissures = FissureFeu), crée son Animator ;
//  - crée le prefab Prefabs/Monde/Etage1/Boss_Etage1.prefab (BossEtage1, dragon, magicien) ;
//  - crée la grande salle de test Salle_Boss_Dragon (32 x 32, copie de Salle_Boss agrandie) et la branche sur la banque
//    de l'étage 1. La salle d'origine (Salle_Boss) n'est pas modifiée.
// Menu : Monde > Boss étage 1 > Brancher le dragon et la salle de test. Relançable.
public static class BossEtage1Builder
{
    const string Fbx = "Assets/Modeles/Etage1/Boss_Dragon.fbx";
    const string FbxMagicien = "Assets/Modeles/Etage1/Boss_Magicien.fbx";
    const string Controleur_ = "Assets/Modeles/Etage1/Boss_Dragon.controller";
    const string ControleurMagicien = "Assets/Modeles/Etage1/Boss_Magicien.controller";
    const string PrefabBoss = "Assets/Prefabs/Monde/Etage1/Boss_Etage1.prefab";
    const string SalleOrigine = "Assets/Prefabs/Salles/Etage1/Speciales/Salle_Boss.prefab";
    const string SalleTest = "Assets/Prefabs/Salles/Etage1/Speciales/Salle_Boss_Dragon.prefab";
    const string Banque = "Assets/Data/Salles/BanqueSalles_Etage1.asset";
    const int Cote = 32;
    const float EchelleDragon = 0.75f;

    static readonly string[] Boucles = { "Attente", "Marche", "Course" };
    // Combo du magicien : trois clips KayKit enchaînés et accélérés (coups vers 0,30 / 0,64 / 1,22 s, fin vers 1,7 s).
    static readonly (string clip, float sortie)[] ComboDague = { ("Dague1", 0.65f), ("Dague2", 0.6f), ("Dague3", 0.7f) };
    const float VitesseDague = 1.4f;
    // Le magicien se relève des débris (2,3 s) avant que le dialogue s'ouvre (1,5 s).
    static readonly Dictionary<string, float> Vitesses = new Dictionary<string, float> { { "Apparition", 1.6f } };

    [MenuItem("Monde/Boss étage 1/Brancher le dragon et la salle de test")]
    public static void Tout()
    {
        var dragon = Importer(Fbx, true);
        var ctrl = Controleur(Controleur_, Fbx, "Marche", new[] { ("Rugissement", "Rugir"), ("Souffle", "Souffle"), ("SouffleCiel", "Ciel"), ("Queue", "Queue"), ("Brisure", "Brisure") }, "Brisure");
        bool aMagicien = AssetDatabase.LoadAssetAtPath<GameObject>(FbxMagicien) != null;
        var mage = aMagicien ? Importer(FbxMagicien, false) : null;
        var ctrlMage = aMagicien ? Controleur(ControleurMagicien, FbxMagicien, "Course", new[] { ("Sol", "Sol"), ("Invocation", "Invocation"), ("Dague1", "Dague"), ("Apparition", "Apparition"), ("Mort", "Mort") }, "Mort", ComboDague) : null;
        var boss = CreerPrefab(dragon, ctrl, mage, ctrlMage);
        CreerSalle(boss);
        AssetDatabase.SaveAssets();
        Debug.Log("Boss de l'étage 1 branché : " + PrefabBoss + ", salle de test " + SalleTest);
    }

    // ---------- Import ----------
    static GameObject Importer(string chemin, bool dragon)
    {
        AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceSynchronousImport);
        var imp = (ModelImporter)AssetImporter.GetAtPath(chemin);
        imp.globalScale = 1f;
        imp.bakeAxisConversion = true;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        imp.importCameras = false; imp.importLights = false;
        if (!dragon)
        {
            imp.materialImportMode = ModelImporterMaterialImportMode.None;   // atlas posé par Brancher
            imp.isReadable = false;
        }
        else
        {
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
        var pierre = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/PaletteEnnemi.mat");
        var yeux = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Yeux.mat");
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "texture"), pierre);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "yeux"), yeux);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "feu"), FissureFeu());
        }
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

    // Feu des fissures : orange vif émissif (il ne dépend pas de la palette, les fissures n'ont pas d'UV utiles).
    static Material FissureFeu()
    {
        const string chemin = "Assets/Modeles/Materiaux/FissureFeu.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, chemin);
        }
        mat.color = new Color(1f, 0.45f, 0.1f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(1f, 0.42f, 0.08f) * 2.6f);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- Animator : attente / déplacement (Vitesse), attaques en Any State (déclencheurs) ----------
    static AnimatorController Controleur(string chemin, string fbx, string deplacement, (string, string)[] attaques, string fige, (string clip, float sortie)[] combo = null)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
        AssetDatabase.DeleteAsset(chemin);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(chemin);
        ac.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
        foreach (var p in attaques.Select(a => a.Item2)) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;
        AnimatorState Etat(string nom, Vector3 pos)
        {
            var e = sm.AddState(nom, pos);
            if (clips.TryGetValue(nom, out var c)) e.motion = c; else Debug.LogWarning("Clip absent : " + nom);
            if (Vitesses.TryGetValue(nom, out var v)) e.speed = v;
            return e;
        }
        var attente = Etat("Attente", new Vector3(300, 0));
        var marche = Etat(deplacement, new Vector3(300, 120));
        sm.defaultState = attente;
        var t = attente.AddTransition(marche); t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Vitesse"); t.hasExitTime = false; t.duration = 0.25f;
        t = marche.AddTransition(attente); t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse"); t.hasExitTime = false; t.duration = 0.3f;
        for (int i = 0; i < attaques.Length; i++)
        {
            var (etat, declencheur) = attaques[i];
            var e = Etat(etat, new Vector3(620, -120 + i * 90));
            var ta = sm.AddAnyStateTransition(e);
            ta.AddCondition(AnimatorConditionMode.If, 0, declencheur);
            ta.duration = 0.15f; ta.canTransitionToSelf = false;
            if (etat == fige) continue;   // reste figé dans sa dernière pose (brisure du dragon, mort du magicien)
            if (combo != null && etat == combo[0].clip)
            {
                // le premier clip du combo enchaîne sur les suivants avant de revenir à l'attente
                var cur = e; cur.speed = VitesseDague;
                for (int k = 1; k < combo.Length; k++)
                {
                    var suiv = Etat(combo[k].clip, new Vector3(880 + k * 200, -120 + i * 90));
                    suiv.speed = VitesseDague;
                    var tc = cur.AddTransition(suiv); tc.hasExitTime = true; tc.exitTime = combo[k - 1].sortie; tc.duration = 0.08f;
                    cur = suiv;
                }
                var tf = cur.AddTransition(attente); tf.hasExitTime = true; tf.exitTime = combo[combo.Length - 1].sortie; tf.duration = 0.25f;
                continue;
            }
            var tr = e.AddTransition(attente); tr.hasExitTime = true; tr.exitTime = 0.95f; tr.duration = 0.2f;
        }
        AssetDatabase.SaveAssets();
        return ac;
    }

    // ---------- Prefab du boss ----------
    static GameObject CreerPrefab(GameObject modele, AnimatorController ctrl, GameObject mage, AnimatorController ctrlMage)
    {
        var existant = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBoss);
        var racine = existant != null ? PrefabUtility.LoadPrefabContents(PrefabBoss) : new GameObject("Boss étage 1");
        try
        {
            var cc = racine.GetComponent<CharacterController>();
            if (cc == null) cc = racine.AddComponent<CharacterController>();
            var boss = racine.GetComponent<BossEtage1>();
            bool neuf = boss == null;
            if (neuf) boss = racine.AddComponent<BossEtage1>();

            var ancien = racine.transform.Find("Dragon");
            if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modele, racine.transform);
            go.name = "Dragon";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * EchelleDragon;   // Roman : un peu moins gros que le modèle
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var rendus = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in rendus)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.updateWhenOffscreen = true;    // grandes poses (queue levée, cou tendu)
            }
            var os_ = go.GetComponentsInChildren<Transform>(true);

            var magicien = racine.transform.Find("Magicien");
            if (mage != null && magicien != null) { Object.DestroyImmediate(magicien.gameObject); magicien = null; }
            if (magicien == null) magicien = mage != null ? BrancherMagicien(racine.transform, mage, ctrlMage) : MagicienProvisoire(racine.transform);

            var so = new SerializedObject(boss);
            so.FindProperty("rayonDragon").floatValue = 2.4f * EchelleDragon;
            so.FindProperty("hauteurDragon").floatValue = 7f * EchelleDragon;
            so.FindProperty("porteeSouffle").floatValue = 11f * EchelleDragon + 1f;
            so.FindProperty("rayonQueue").floatValue = 3.2f * EchelleDragon + 0.2f;
            Champ(so, "dragon", go);
            Champ(so, "animDragon", anim);
            Champ(so, "corpsNeuf", rendus.FirstOrDefault(r => r.name == "Corps"));
            Champ(so, "corpsAbime", rendus.FirstOrDefault(r => r.name == "Corps_Abime"));
            Champ(so, "rendu", rendus.FirstOrDefault(r => r.name == "Corps"));
            Champ(so, "teteDragon", os_.FirstOrDefault(t => t.name == "Tete"));
            Champ(so, "masseQueue", os_.FirstOrDefault(t => t.name == "Queue5"));
            Champ(so, "milieuQueue", os_.FirstOrDefault(t => t.name == "Queue3"));
            Champ(so, "elementaire", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monde/Etage1/Elementaire_Feu.prefab")?.GetComponent<Ennemi>());
            Champ(so, "materiauFeu", AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Feu.mat"));
            Champ(so, "magicien", magicien.gameObject);
            var rendusMage = magicien.GetComponentsInChildren<Renderer>(true);
            Champ(so, "corpsMagicien", rendusMage.FirstOrDefault(r => r.name == "Mage_Body") ?? rendusMage.FirstOrDefault());
            Champ(so, "animMagicien", magicien.GetComponent<Animator>());
            Champ(so, "dague", magicien.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Dague")?.gameObject);
            if (mage != null) { so.FindProperty("hauteurMagicien").floatValue = 1.55f; so.FindProperty("rayonMagicien").floatValue = 0.33f; }
            var statues = so.FindProperty("statues");
            var noms = new[] { "Statue_Bouclier", "Statue_DeuxEpees", "Statue_LancePierre" };
            statues.arraySize = noms.Length;
            for (int i = 0; i < noms.Length; i++)
                statues.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monde/Etage1/" + noms[i] + ".prefab")?.GetComponent<Ennemi>();
            if (neuf)
            {
                so.FindProperty("vieMax").floatValue = 1000f;
                so.FindProperty("degats").floatValue = 20f;
                so.FindProperty("forceRecul").floatValue = 0f;
                so.FindProperty("dureeEtourdi").floatValue = 0f;
                so.FindProperty("styleMort").enumValueIndex = 2;   // Personnalisee : le magicien disparaît en fumée
                so.FindProperty("dureeMort").floatValue = 2.2f;
                so.FindProperty("nomAffiche").stringValue = "Le dragon de pierre";
                var rep = so.FindProperty("repliques");
                string[,] lignes =
                {
                    { "???", "(Texte provisoire) Mon dragon... Vous avez brisé mon plus beau gardien." },
                    { "Le magicien", "(Texte provisoire) Ma sœur m'a confié cette étoile. Vous ne la lui reprendrez pas !" },
                };
                rep.arraySize = lignes.GetLength(0);
                for (int i = 0; i < rep.arraySize; i++)
                {
                    var e = rep.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("nom").stringValue = lignes[i, 0];
                    e.FindPropertyRelative("texte").stringValue = lignes[i, 1];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(racine, PrefabBoss);
            return prefab;
        }
        finally
        {
            if (existant != null) PrefabUtility.UnloadPrefabContents(racine); else Object.DestroyImmediate(racine);
        }
    }

    // Magicien (blender/magicien.py) : atlas peint (copie de PaletteEnnemi pour le flash de coup), étoile lumineuse
    // qui flotte au-dessus de la main gauche, dague cachée hors du combo.
    static Transform BrancherMagicien(Transform parent, GameObject modele, AnimatorController ctrl)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(modele, parent);
        go.name = "Magicien";
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // le modèle KayKit regarde vers -z
        var anim = go.GetComponent<Animator>();
        if (anim == null) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        const string atlas = "Assets/Modeles/Etage1/Magicien_Atlas.png";
        var tex = (TextureImporter)AssetImporter.GetAtPath(atlas);
        if (tex != null) { tex.maxTextureSize = 1024; tex.mipmapEnabled = true; tex.SaveAndReimport(); }
        const string cheminMat = "Assets/Modeles/Etage1/Magicien.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(cheminMat);
        if (mat == null)
        {
            var base_ = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/PaletteEnnemi.mat");
            mat = base_ != null ? new Material(base_) : new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, cheminMat);
        }
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(atlas);
        mat.color = Color.white;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);

        var lumiere = Couleur("Etoile_Magicien", new Color(1f, 0.92f, 0.6f));
        lumiere.EnableKeyword("_EMISSION");
        lumiere.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.45f) * 2.2f);
        lumiere.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(lumiere);

        var os_ = go.GetComponentsInChildren<Transform>(true);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterial = r.name == "Etoile" ? lumiere : mat;
            r.shadowCastingMode = r.name == "Etoile" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }
        var etoile = os_.FirstOrDefault(t => t.name == "Etoile");
        if (etoile != null)
        {
            var e = etoile.gameObject.AddComponent<EtoileMagicien>();
            e.main = os_.FirstOrDefault(t => t.name == "hand.l");
        }
        return go.transform;
    }

    // En attendant le modèle : capsule bleu nuit avec une capuche.
    static Transform MagicienProvisoire(Transform parent)
    {
        var m = new GameObject("Magicien").transform;
        m.SetParent(parent, false);
        var corps = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        corps.name = "Corps";
        Object.DestroyImmediate(corps.GetComponent<Collider>());
        corps.transform.SetParent(m, false);
        corps.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        corps.transform.localScale = new Vector3(0.8f, 0.95f, 0.8f);
        corps.GetComponent<Renderer>().sharedMaterial = Couleur("Magicien_Provisoire", new Color(0.12f, 0.16f, 0.38f));
        return m;
    }

    static Material Couleur(string nom, Color c)
    {
        string chemin = "Assets/Materials/Monde/" + nom + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null) { mat = new Material(Shader.Find("Standard")) { color = c }; AssetDatabase.CreateAsset(mat, chemin); }
        return mat;
    }

    // ---------- Grande salle de test : copie de Salle_Boss, 32 x 32 ----------
    static void CreerSalle(GameObject boss)
    {
        var racine = PrefabUtility.LoadPrefabContents(SalleOrigine);
        try
        {
            racine.name = "Salle du boss (dragon)";
            float dz = Cote / 2f - 6f;   // le fond de la salle recule : escalier, sortie et étoile suivent
            foreach (Transform c in racine.transform)
            {
                if (c.name == "Sol") { c.localScale = new Vector3(Cote, 0.2f, Cote); continue; }
                if (c.name == "Ennemis" || c.name == "Dalles") continue;
                c.localPosition += new Vector3(0f, 0f, dz);
            }
            // Dalles : grille de 2 m sur toute la salle, variantes reprises des dalles existantes.
            var dalles = racine.transform.Find("Dalles");
            var modeles = dalles.Cast<Transform>().ToArray();
            var alea = new System.Random(11);
            for (int x = -Cote / 2 + 1; x < Cote / 2; x += 2)
                for (int z = -Cote / 2 + 1; z < Cote / 2; z += 2)
                {
                    if (Mathf.Abs(x) <= 5 && Mathf.Abs(z) <= 5) continue;   // déjà posées
                    var d = Object.Instantiate(modeles[alea.Next(modeles.Length)].gameObject, dalles);
                    d.name = "Dalle";
                    d.transform.localPosition = new Vector3(x, 0f, z);
                }
            // Boss : le dragon au centre, face à l'entrée.
            var ennemis = racine.transform.Find("Ennemis");
            foreach (Transform e in ennemis.Cast<Transform>().ToArray()) Object.DestroyImmediate(e.gameObject);
            var b = (GameObject)PrefabUtility.InstantiatePrefab(boss, ennemis);
            b.transform.localPosition = new Vector3(0f, 0f, -1f);
            b.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var modele = racine.GetComponent<ModeleSalle>();
            int h = Cote / 2;
            modele.Definir("Salle du boss", ModeleSalle.Forme.Speciale, new[] { new RectInt(-h, -h, Cote, Cote) },
                new[] { new RectInt(1, 3 + (int)dz, 5, 3) }, Vector3.zero, true);
            var prefab = PrefabUtility.SaveAsPrefabAsset(racine, SalleTest);

            var banque = AssetDatabase.LoadAssetAtPath<BanqueSalles>(Banque);
            if (banque != null)
            {
                banque.salleBoss = prefab.GetComponent<ModeleSalle>();
                EditorUtility.SetDirty(banque);
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(racine); }
    }

    static void Champ(SerializedObject so, string nom, Object valeur)
    {
        var p = so.FindProperty(nom);
        if (p != null) p.objectReferenceValue = valeur; else Debug.LogWarning("Champ absent : " + nom);
    }
}
