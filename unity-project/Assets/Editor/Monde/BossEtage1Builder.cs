using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Boss de l'étage 1 (dragon de pierre puis magicien) :
//  - importe blender/dragon.py -> Assets/Modeles/Etage1/Boss_Dragon.fbx (clips, matériaux : pierre = PaletteEnnemi,
//    yeux et étoile = Yeux, fissures = FissureFeu), crée son Animator ;
//  - crée le prefab Prefabs/Monde/Etage1/Boss_Etage1.prefab (BossEtage1, dragon, magicien) ;
//  - crée la salle de test Salle_Boss_Dragon (24 x 24, copie de Salle_Boss agrandie) et la branche sur la banque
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
    const int Cote = 24;   // Roman (11/12) : salle réduite (32 auparavant)
    const float EchelleDragon = 0.75f;

    static readonly string[] Boucles = { "Attente", "Marche", "Course", "Cote", "Dort" };
    const string FbxEtoile = "Assets/Modeles/Etage1/Etoile_Magique.fbx";
    // Combo du magicien : trois clips KayKit enchaînés et accélérés (coups vers 0,30 / 0,64 / 1,22 s, fin vers 1,7 s).
    static readonly (string clip, float sortie)[] ComboDague = { ("Dague1", 0.65f), ("Dague2", 0.6f), ("Dague3", 0.7f) };
    const float VitesseDague = 1.4f;
    // Le magicien se relève des débris (2,3 s) avant que le dialogue s'ouvre (1,5 s).
    static readonly Dictionary<string, float> Vitesses = new Dictionary<string, float> { { "Apparition", 1.6f } };

    [MenuItem("Monde/Boss étage 1/Brancher le dragon et la salle de test")]
    public static void Tout()
    {
        var dragon = Importer(Fbx, true);
        var ctrl = Controleur(Controleur_, Fbx, "Marche", new[] { ("Rugissement", "Rugir"), ("Souffle", "Souffle"), ("SouffleCiel", "Ciel"), ("Queue", "Queue"),
            ("Charge", "Charge"), ("Pietinement", "Pietinement"), ("Grogne", "Grogne"), ("Brisure", "Brisure") }, "Brisure");
        Endormir(ctrl);
        FeuAdditif();
        bool aMagicien = AssetDatabase.LoadAssetAtPath<GameObject>(FbxMagicien) != null;
        var mage = aMagicien ? Importer(FbxMagicien, false) : null;
        var ctrlMage = aMagicien ? Controleur(ControleurMagicien, FbxMagicien, "Course", new[] { ("Sol", "Sol"), ("Invocation", "Invocation"), ("Dague1", "Dague"), ("Apparition", "Apparition"), ("Mort", "Mort") }, "Mort", ComboDague) : null;
        var boss = CreerPrefab(dragon, ctrl, mage, ctrlMage);
        CreerSalle(boss);
        AssetDatabase.SaveAssets();
        Debug.Log("Boss de l'étage 1 branché : " + PrefabBoss + ", salle de test " + SalleTest);
    }

    // Salle du trésor : le dragon commence endormi (Dort, en boucle) ; le déclencheur Reveil le relève et le fait
    // rugir (clip Reveil), puis il passe à l'attente.
    static void Endormir(AnimatorController ac)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().ToDictionary(c => c.name);
        if (!clips.ContainsKey("Dort") || !clips.ContainsKey("Reveil")) { Debug.LogWarning("Clips Dort / Reveil absents"); return; }
        ac.AddParameter("Reveil", AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;
        var attente = sm.defaultState;
        var dort = sm.AddState("Dort", new Vector3(40, -120)); dort.motion = clips["Dort"];
        var reveil = sm.AddState("Reveil", new Vector3(300, -120)); reveil.motion = clips["Reveil"];
        sm.defaultState = dort;
        var t = dort.AddTransition(reveil); t.AddCondition(AnimatorConditionMode.If, 0, "Reveil"); t.hasExitTime = false; t.duration = 0.2f;
        t = reveil.AddTransition(attente); t.hasExitTime = true; t.exitTime = 0.95f; t.duration = 0.2f;
        EditorUtility.SetDirty(ac);
    }

    // Matériau additif du souffle (cœur et braises, EffetsBoss.Souffle) : texture de la volute, dans Resources.
    static void FeuAdditif()
    {
        const string chemin = "Assets/Resources/Effets/FeuAdditif.mat";
        var volute = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Effets/Volute.mat");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null) { mat = new Material(Shader.Find("Legacy Shaders/Particles/Additive")); AssetDatabase.CreateAsset(mat, chemin); }
        if (volute != null) mat.mainTexture = volute.mainTexture;
        mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        EditorUtility.SetDirty(mat);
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
        var pierre = PierreStatue();
        var yeux = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Yeux.mat");
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "texture"), pierre);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "yeux"), yeux);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "feu"), FissureFeu());
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "veines"), Emissif("Assets/Modeles/Materiaux/VeinesEtoile.mat", new Color(1f, 0.78f, 0.35f), 2.4f));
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

    // Pierre du dragon (Roman : « il fait clay ») : palette des ennemis + grain de pierre (shader Monde/Pierre statue,
    // 2e UV posée par dragon.py). La texture de grain, tuilable, est générée ici une fois.
    static Material PierreStatue()
    {
        const string cheminMat = "Assets/Modeles/Materiaux/Dragon_Pierre.mat";
        const string cheminTex = "Assets/Modeles/Materiaux/Grain_Pierre.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex) == null)
        {
            System.IO.File.WriteAllBytes(cheminTex, GrainPierre(256).EncodeToPNG());
            AssetDatabase.ImportAsset(cheminTex, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(cheminTex);
            ti.sRGBTexture = false; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(cheminMat);
        if (mat == null)
        {
            var base_ = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/PaletteEnnemi.mat");
            mat = new Material(base_);
            AssetDatabase.CreateAsset(mat, cheminMat);
            mat.SetFloat("_ForceGrain", 0.35f);   // Roman : rester dans le ton KayKit (aplats, peu de détail)
            mat.SetFloat("_Relief", 0f);
            mat.SetTextureScale("_Grain", new Vector2(0.35f, 0.35f)); // grandes taches douces (~4 m)
            mat.SetFloat("_Glossiness", 0.12f);
        }
        var shader = Shader.Find("Monde/Pierre statue");
        if (shader != null && mat.shader != shader)
        {
            int file = mat.renderQueue;
            mat.shader = shader;
            mat.renderQueue = file;
        }
        mat.SetTexture("_Grain", AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Grain tuilable (gris moyen = neutre) : marbrures douces, piqûres sombres, éclats clairs et fines fissures.
    static Texture2D GrainPierre(int n)
    {
        var alea = new System.Random(7);
        float[,] Bruit(int cases)
        {
            var g = new float[cases, cases];
            for (int i = 0; i < cases; i++) for (int j = 0; j < cases; j++) g[i, j] = (float)alea.NextDouble();
            var r = new float[n, n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = x * cases / (float)n, fy = y * cases / (float)n;
                    int x0 = (int)fx, y0 = (int)fy; float tx = fx - x0, ty = fy - y0;
                    tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
                    float a = Mathf.Lerp(g[x0 % cases, y0 % cases], g[(x0 + 1) % cases, y0 % cases], tx);
                    float b = Mathf.Lerp(g[x0 % cases, (y0 + 1) % cases], g[(x0 + 1) % cases, (y0 + 1) % cases], tx);
                    r[x, y] = Mathf.Lerp(a, b, ty);
                }
            return r;
        }
        var b4 = Bruit(4); var b8 = Bruit(8); var b16 = Bruit(16); var b32 = Bruit(32); var b64 = Bruit(64);
        // fissures : lignes de crête d'un bruit (|b - 0,5| petit)
        var f1 = Bruit(6); var f2 = Bruit(12);
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = 0.5f + (b4[x, y] - 0.5f) * 0.35f + (b8[x, y] - 0.5f) * 0.25f + (b16[x, y] - 0.5f) * 0.18f
                          + (b32[x, y] - 0.5f) * 0.14f + (b64[x, y] - 0.5f) * 0.12f;
                float p = b64[x, y];
                if (p < 0.12f) v -= (0.12f - p) * 1.6f;          // piqûres
                if (p > 0.9f) v += (p - 0.9f) * 1.2f;            // éclats clairs
                float c = Mathf.Abs(f1[x, y] + (f2[x, y] - 0.5f) * 0.3f - 0.5f);
                if (c < 0.018f) v -= (0.018f - c) / 0.018f * 0.28f; // fissures fines
                v = Mathf.Clamp01(v);
                tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        tex.Apply();
        return tex;
    }

    static Material Emissif(string chemin, Color c, float force)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, chemin);
        }
        mat.color = c;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", c * force);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- Animator : attente / déplacement (Vitesse), attaques en Any State (déclencheurs) ----------
    // Dragon : pas chassés (booléen Lateral, clip Cote) et course de la charge (Vitesse > 1,5, clip Course).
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
        sm.defaultState = attente;
        AnimatorStateTransition t;
        bool course = deplacement != "Course" && clips.ContainsKey("Course");
        if (course)
        {
            var c = Etat("Course", new Vector3(60, 120));
            t = attente.AddTransition(c); t.AddCondition(AnimatorConditionMode.Greater, 1.5f, "Vitesse"); t.hasExitTime = false; t.duration = 0.15f;
            t = c.AddTransition(attente); t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse"); t.hasExitTime = false; t.duration = 0.3f;
        }
        var marche = Etat(deplacement, new Vector3(300, 120));
        t = attente.AddTransition(marche); t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Vitesse"); t.hasExitTime = false; t.duration = 0.25f;
        if (course) t.AddCondition(AnimatorConditionMode.Less, 1.5f, "Vitesse");
        t = marche.AddTransition(attente); t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse"); t.hasExitTime = false; t.duration = 0.3f;
        if (clips.ContainsKey("Cote"))
        {
            ac.AddParameter("Lateral", AnimatorControllerParameterType.Bool);
            var cote = Etat("Cote", new Vector3(560, 120));
            t = attente.AddTransition(cote); t.AddCondition(AnimatorConditionMode.If, 0, "Lateral"); t.hasExitTime = false; t.duration = 0.25f;
            t = cote.AddTransition(attente); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Lateral"); t.hasExitTime = false; t.duration = 0.25f;
            t = cote.AddTransition(marche); t.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Vitesse"); t.hasExitTime = false; t.duration = 0.25f;
        }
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
            var etoile = Etoile(os_.FirstOrDefault(t => t.name == "Etoile"));
            var mainMage = magicien.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "hand.l");
            // L'ancienne étoile du modèle du magicien est remplacée par l'étoile modélisée (etoile_magique.py).
            var ancienne = magicien.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Etoile");
            if (ancienne != null && etoile != null) ancienne.gameObject.SetActive(false);

            var so = new SerializedObject(boss);
            so.FindProperty("rayonDragon").floatValue = 2.4f * EchelleDragon;
            so.FindProperty("hauteurDragon").floatValue = 6.2f * EchelleDragon;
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
            // Boules de feu qui tombent : orange uni émissif (Feu.mat, en palette, sortait vert sur une sphère).
            Champ(so, "materiauFeu", FissureFeu());
            Champ(so, "magicien", magicien.gameObject);
            var rendusMage = magicien.GetComponentsInChildren<Renderer>(true);
            Champ(so, "corpsMagicien", rendusMage.FirstOrDefault(r => r.name == "Mage_Body") ?? rendusMage.FirstOrDefault());
            Champ(so, "animMagicien", magicien.GetComponent<Animator>());
            Champ(so, "dague", magicien.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Dague")?.gameObject);
            if (mage != null) { so.FindProperty("hauteurMagicien").floatValue = 1.55f; so.FindProperty("rayonMagicien").floatValue = 0.33f; }
            Champ(so, "etoile", etoile);
            Champ(so, "mainMagicien", mainMage);
            so.FindProperty("dureeMort").floatValue = 6f;   // dernières paroles (partie en pause), fumée, étoile aux lutins, victoire
            var mort = so.FindProperty("repliquesMort");
            if (mort.arraySize == 0)
            {
                string[,] lignes =
                {
                    { "Le magicien", "(Texte provisoire) Non... L'étoile... elle m'avait choisi, moi..." },
                    { "Le magicien", "(Texte provisoire) Dites à ma sœur... qu'elle avait raison. Elle a toujours eu raison." },
                };
                mort.arraySize = lignes.GetLength(0);
                for (int i = 0; i < mort.arraySize; i++)
                {
                    var e = mort.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("nom").stringValue = lignes[i, 0];
                    e.FindPropertyRelative("texte").stringValue = lignes[i, 1];
                }
            }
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
                so.FindProperty("dureeMort").floatValue = 3f;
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

    // L'étoile (blender/etoile_magique.py) : cristal qui tourne sur lui-même, anneaux de runes, halo et étincelles.
    // Elle est sertie dans le thorax du dragon (os « Etoile ») ; le boss la fait voler jusqu'à la main du magicien.
    static EtoileMagicien Etoile(Transform os)
    {
        var modele = AssetDatabase.LoadAssetAtPath<GameObject>(FbxEtoile);
        if (modele == null || os == null) { Debug.LogWarning("Étoile : modèle ou os « Etoile » absent"); return null; }
        var imp = (ModelImporter)AssetImporter.GetAtPath(FbxEtoile);
        imp.globalScale = 1f; imp.bakeAxisConversion = true;
        imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false; imp.importLights = false;
        imp.SaveAndReimport();
        modele = AssetDatabase.LoadAssetAtPath<GameObject>(FbxEtoile);

        var go = (GameObject)PrefabUtility.InstantiatePrefab(modele, os);
        go.name = "Etoile magique";
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // face (+z du modèle) le long de l'os, vers l'avant
        var cristal = Emissif("Assets/Materials/Monde/Etoile_Magicien.mat", new Color(1f, 0.85f, 0.45f), 2.2f);
        var anneau = Emissif("Assets/Modeles/Materiaux/AnneauMagique.mat", new Color(1f, 0.9f, 0.62f), 1.6f);
        Transform tCristal = null;
        var anneaux = new List<Transform>();
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            bool estCristal = r.name == "Etoile";
            r.sharedMaterial = estCristal ? cristal : anneau;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (estCristal) tCristal = r.transform; else anneaux.Add(r.transform);
        }
        var e = go.AddComponent<EtoileMagicien>();
        e.cristal = tCristal;
        e.anneaux = anneaux.OrderBy(a => a.name).ToArray();
        e.materiauHalo = Halo();
        e.taille = 1.5f;        // sertie : grande, à la mesure du dragon
        e.hauteur = 0.28f;      // au-dessus de la main du magicien (phase 2)
        e.tailleHalo = 1.6f;
        e.intensite = 2.2f;
        e.portee = 6f;
        return e;
    }

    // Halo : dégradé radial doré, additif (texture générée une fois).
    static Material Halo()
    {
        const string cheminTex = "Assets/Modeles/Etage1/Halo_Etoile.png";
        const string cheminMat = "Assets/Modeles/Etage1/Halo_Etoile.mat";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex) == null)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (0.6f + 0.4f * a);                         // cœur vif, bord très doux
                    float rayons = Mathf.Pow(Mathf.Abs(Mathf.Cos(Mathf.Atan2(y - n / 2f, x - n / 2f) * 2.5f)), 12f) * Mathf.Clamp01(1f - d * 1.1f) * 0.35f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a + rayons)));
                }
            System.IO.File.WriteAllBytes(cheminTex, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(cheminTex, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(cheminTex);
            ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(cheminMat);
        if (mat == null)
        {
            var shader = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Particles/Standard Unlit");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, cheminMat);
        }
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex);
        if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", new Color(1f, 0.78f, 0.4f, 0.55f));
        EditorUtility.SetDirty(mat);
        return mat;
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

    // ---------- Salle de test : copie de Salle_Boss, Cote x Cote ----------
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

            // Salle du trésor (Roman, 14/12) : alcôve, grande porte, escalier, trésor, lit d'or, chandeliers, ossements.
            SalleTresorBuilder.Habiller(racine, Cote);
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
