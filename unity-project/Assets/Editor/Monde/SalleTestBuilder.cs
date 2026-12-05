using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Construit les prefabs provisoires des ennemis et la scène Test_Salle :
// un départ, puis 3 salles de 12 × 12 unités (6 × 6 cases du kit) enchaînées vers le haut de l'écran.
// Murs entre salles : murs bas (1 unité) avec une barrière qui descend, pour ne pas cacher les lutins.
// Menu : Monde > Construire la scène Test_Salle. Relançable (prefabs et scène recréés).
public static class SalleTestBuilder
{
    const string Dossier = "Assets/Prefabs/Monde";
    const string ScenePath = "Assets/Scenes/Test_Salle.unity";
    const float Taille = 12f;      // côté d'une salle
    const float MurHaut = 3f;
    const float MurBas = 1f;
    const float Epaisseur = 0.3f;
    const float Passage = 1.6f;    // largeur des portes

    // Étage en cours de construction : ses pièces prennent le kit de décors de la créa s'il existe (KitDecors).
    static int etageEnCours;
    static int compteurMurs, compteurMursBas, compteurPieces;
    static readonly System.Collections.Generic.HashSet<Vector3Int> piliersPoses = new System.Collections.Generic.HashSet<Vector3Int>(); // pas deux piliers au même endroit (coins) // rangs des pièces, pour alterner les variantes du kit

    [MenuItem("Monde/Construire la scène Test_Salle")]
    public static void BuildAll()
    {
        compteurMurs = compteurMursBas = compteurPieces = 0;
        piliersPoses.Clear();
        Dossiers();
        var projectile = PrefabProjectile();
        var corps = PrefabCorpsACorps();
        var distance = PrefabDistance(projectile);
        var objetPrefab = PrefabObjetAuSol();
        var objets = ObjetsDeTest();
        boss = PrefabBossProvisoire();
        // Ennemis des étages 1 à 4 (prefabs existants gardés tels quels).
        bestiaires = new[] { Etage1Builder.Creer(), Etage2Builder.Creer(), Etage3Builder.Creer(), Etage4Builder.Creer() };
        BuildScene(corps, distance, objetPrefab, objets);
        AssetDatabase.SaveAssets();
        Debug.Log("Monde : prefabs des ennemis et scène Test_Salle construits.");
    }

    public static void BuildFromCommandLine()
    {
        BuildAll();
        EditorApplication.Exit(0);
    }

    // ---------- Prefabs ----------

    static Projectile PrefabProjectile()
    {
        var go = Primitive(PrimitiveType.Sphere, "Projectile", null, Vector3.zero, Vector3.one * 0.35f);
        Teinte(go, new Color(0.95f, 0.45f, 0.15f));
        go.AddComponent<Projectile>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, Dossier + "/Projectile.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Projectile>();
    }

    static GameObject BaseEnnemi(string nom, PrimitiveType forme, Color couleur, Vector3 echelle)
    {
        var root = new GameObject(nom);
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.4f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.7f, 0f);
        cc.stepOffset = 0.3f;
        var corps = Primitive(forme, "Corps", root.transform, new Vector3(0f, 0.7f, 0f), echelle);
        Teinte(corps, couleur);
        Primitive(PrimitiveType.Cube, "Nez", root.transform, new Vector3(0f, 1.05f, 0.4f), new Vector3(0.2f, 0.2f, 0.2f));
        return root;
    }

    static GameObject boss;
    static BestiaireEtage[] bestiaires; // index = numéro d'étage - 1

    // BOSS PROVISOIRE de l'étage 1 : un gros ennemi corps à corps, lent, avec beaucoup de vie.
    // Les vraies attaques de l'ogre sont à décider avec l'équipe ; ce prefab sera remplacé.
    static GameObject PrefabBossProvisoire()
    {
        var root = new GameObject("Boss_Etage1_Provisoire");
        var cc = root.AddComponent<CharacterController>();
        cc.height = 2.6f;
        cc.radius = 0.8f;
        cc.center = new Vector3(0f, 1.3f, 0f);
        cc.stepOffset = 0.3f;
        var corps = Primitive(PrimitiveType.Capsule, "Corps", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(1.6f, 1.3f, 1.6f));
        Teinte(corps, new Color(0.35f, 0.5f, 0.25f));
        Primitive(PrimitiveType.Cube, "Nez", root.transform, new Vector3(0f, 2f, 0.8f), new Vector3(0.35f, 0.35f, 0.35f));
        var e = root.AddComponent<EnnemiCorpsACorps>();
        Champ(e, "rendu", corps.GetComponent<Renderer>());
        Champ(e, "vieMax", 300f);
        Champ(e, "degats", 20f);
        Champ(e, "vitesse", 1.6f);
        Champ(e, "portee", 2.4f);
        Champ(e, "rayonCoup", 1.6f);
        Champ(e, "dureePreparation", 0.9f);
        Champ(e, "dureeRecuperation", 1.2f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dossier + "/Boss_Etage1_Provisoire.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject PrefabCorpsACorps()
    {
        var root = BaseEnnemi("Ennemi_CorpsACorps", PrimitiveType.Capsule, new Color(0.45f, 0.6f, 0.3f), new Vector3(0.8f, 0.7f, 0.8f));
        var e = root.AddComponent<EnnemiCorpsACorps>();
        Champ(e, "rendu", root.transform.Find("Corps").GetComponent<Renderer>());
        Champ(e, "vieMax", 40f);
        Champ(e, "degats", 10f);
        Champ(e, "vitesse", 2.5f);
        Champ(e, "portee", 1.6f);
        Champ(e, "dureePreparation", 0.6f);
        Champ(e, "dureeRecuperation", 0.8f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dossier + "/Ennemi_CorpsACorps.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject PrefabDistance(Projectile projectile)
    {
        var root = BaseEnnemi("Ennemi_Distance", PrimitiveType.Cylinder, new Color(0.55f, 0.35f, 0.65f), new Vector3(0.7f, 0.7f, 0.7f));
        var e = root.AddComponent<EnnemiDistance>();
        Champ(e, "rendu", root.transform.Find("Corps").GetComponent<Renderer>());
        Champ(e, "projectile", projectile);
        Champ(e, "vieMax", 25f);
        Champ(e, "degats", 8f);
        Champ(e, "vitesse", 2f);
        Champ(e, "portee", 7f);
        Champ(e, "distanceMin", 3.5f);
        Champ(e, "dureePreparation", 0.7f);
        Champ(e, "dureeRecuperation", 1.4f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dossier + "/Ennemi_Distance.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Objet au sol générique : la forme provisoire tourne sur elle-même, l'ItemData est réglé par instance.
    static GameObject PrefabObjetAuSol()
    {
        var root = new GameObject("ObjetAuSol");
        var sphere = root.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = 0.5f;
        sphere.center = new Vector3(0f, 0.4f, 0f);
        var forme = Primitive(PrimitiveType.Cube, "Forme", root.transform, new Vector3(0f, 0.4f, 0f), Vector3.one * 0.4f);
        forme.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
        Teinte(forme, new Color(0.95f, 0.75f, 0.2f));
        var o = root.AddComponent<ObjetAuSol>();
        Champ(o, "visuel", forme.transform);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dossier + "/ObjetAuSol.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Objets PROVISOIRES pour tester le loot, en attendant la vraie liste (T23, avec l'équipe).
    // Créés une seule fois : s'ils existent déjà, ils sont gardés tels quels.
    static ItemData[] ObjetsDeTest()
    {
        const string dossierObjets = "Assets/Data/Objets";
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(dossierObjets)) AssetDatabase.CreateFolder("Assets/Data", "Objets");
        return new[]
        {
            Objet(dossierObjets, "test_pierre_lourde", "Pierre lourde", 5f, ItemEffect.None, 0f),
            Objet(dossierObjets, "test_pomme_doree", "Pomme dorée", 2f, ItemEffect.MaxHealth, 20f),
            Objet(dossierObjets, "test_lame_affutee", "Lame affûtée", 3f, ItemEffect.AttackDamage, 10f),
            Objet(dossierObjets, "test_plume_de_vent", "Plume de vent", 1f, ItemEffect.AttackSpeed, 0.2f),
            Objet(dossierObjets, "test_bouclier_de_pierre", "Bouclier de pierre", 5f, ItemEffect.MaxHealth, 40f),
            // Objets vendus seulement par le marchand
            Objet(dossierObjets, "test_cape_legere", "Cape légère", 1f, ItemEffect.MaxHealth, 10f),
            Objet(dossierObjets, "test_marteau_de_fer", "Marteau de fer", 4f, ItemEffect.AttackDamage, 15f),
            Objet(dossierObjets, "test_gemme_rapide", "Gemme rapide", 2f, ItemEffect.AttackSpeed, 0.3f),
        };
    }

    static ItemData Objet(string dossier, string id, string nom, float poids, ItemEffect effet, float valeur)
    {
        string path = $"{dossier}/TEST_{id.Substring(5)}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item != null) return item;
        item = ScriptableObject.CreateInstance<ItemData>();
        item.id = id;
        item.displayName = nom;
        item.weight = poids;
        item.effect = effet;
        item.effectValue = valeur;
        AssetDatabase.CreateAsset(item, path);
        return item;
    }

    static void PoserObjet(GameObject prefab, Transform parent, Vector3 pos, ItemData item)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = pos;
        go.name = "Objet " + item.displayName;
        Champ(go.GetComponent<ObjetAuSol>(), "objet", item);
    }

    // ---------- Scène ----------

    // Description d'un étage : plan en cases de salle, portes, et contenu de chaque salle.
    // Étage 1 : élémentaire de feu et statues (Etage1Builder). Étage 2 : les 4 gobelins (Etage2Builder).
    // Étage 3 : les 4 lutins steampunk (Etage3Builder). Étage 4 (dernier) : mages et soldat divin (Etage4Builder).
    // Les boss des étages 2 et 3 restent à décider avec l'équipe.
    class PlanEtage
    {
        public int numero;
        public float difficulte;
        public Vector2Int[] cases;   // case de chaque salle (x vers la droite de l'écran, z vers le haut)
        public string[] noms;
        public (int, int)[] liens;   // salles reliées par une porte
        public int iBoss, iMarchand;
        public int[] corps, distance; // nombre d'ennemis de chaque type, par salle
        public int[] objet;          // objet posé dans la salle (index dans les objets de test, -1 = aucun)
        public Escouade[] escouades; // ennemis de l'étage dans chaque salle (null = aucun)
    }

    // Nombre d'ennemis de chaque type du bestiaire de l'étage dans une salle (même ordre que BestiaireEtage.types).
    // Étage 1 : feu, bouclier, deux épées, lance-pierre. Étage 2 : épée, épines, pavés, fioles.
    // Étage 3 : électrique, fusil, canon, grenades. Étage 4 : grimoire, lance, baguette, bâton.
    struct Escouade
    {
        public int[] nombres;
        public Escouade(params int[] nombres) { this.nombres = nombres; }
    }
    static Escouade E(params int[] nombres) => new Escouade(nombres);

    // Étage 1 :            Boss
    //                        |
    //                     Salle 5 ── Marchand
    //                        |
    //  Salle 3 ── Salle 4 (cul-de-sac)        (Salle 3 en (0,1), Salle 4 en (1,1))
    //     |
    //  Salle 1 ── Salle 2 (cul-de-sac)
    //     |
    //   Départ
    static PlanEtage PlanEtage1() => new PlanEtage
    {
        numero = 1, difficulte = 1f,
        cases = new[] { V(0, 0), V(1, 0), V(0, 1), V(1, 1), V(0, 2), V(0, 3), V(1, 2) },
        noms = new[] { "Salle 1", "Salle 2 (cul-de-sac)", "Salle 3", "Salle 4 (cul-de-sac)", "Salle 5", "Salle du boss", "Salle du marchand" },
        liens = new[] { (0, 1), (0, 2), (2, 3), (2, 4), (4, 5), (4, 6) },
        iBoss = 5, iMarchand = 6,
        // Bestiaire de l'étage 1 : élémentaires de feu et statues (bouclier, deux épées, lance-pierre).
        corps = new[] { 0, 0, 0, 0, 0, 0, 0 },
        distance = new[] { 0, 0, 0, 0, 0, 0, 0 },
        escouades = new[]
        {
            E(2, 0, 1, 0), // Salle 1 : découverte (boules de feu + l'épéiste)
            E(1, 0, 0, 2), // Salle 2 (cul-de-sac, objet) : premiers lance-pierres
            E(1, 1, 1, 0), // Salle 3 : premier homme au bouclier
            E(2, 0, 1, 2), // Salle 4 (cul-de-sac, objet)
            E(1, 1, 1, 1), // Salle 5 : un de chaque avant le boss
            E(0, 0, 0, 0), // boss
            E(0, 0, 0, 0), // marchand
        },
        objet = new[] { 1, 4, 2, 3, -1, -1, -1 },
    };

    // Étage 2 : Départ → Salle 1 → Salle 2, qui mène au cul-de-sac (Salle 3, à droite) ou à la Salle 4 (en haut).
    //           Salle 4 → Marchand (à gauche) ou Salle 5 (en haut) → Boss.
    static PlanEtage PlanEtage2() => new PlanEtage
    {
        numero = 2, difficulte = 1.3f,
        cases = new[] { V(0, 0), V(1, 0), V(2, 0), V(1, 1), V(1, 2), V(1, 3), V(0, 1) },
        noms = new[] { "Salle 1", "Salle 2", "Salle 3 (cul-de-sac)", "Salle 4", "Salle 5", "Salle du boss", "Salle du marchand" },
        liens = new[] { (0, 1), (1, 2), (1, 3), (3, 6), (3, 4), (4, 5) },
        iBoss = 5, iMarchand = 6,
        // Bestiaire de l'étage 2 : uniquement les gobelins (épée, épines, pavés, fioles).
        corps = new[] { 0, 0, 0, 0, 0, 0, 0 },
        distance = new[] { 0, 0, 0, 0, 0, 0, 0 },
        escouades = new[]
        {
            E(2, 0, 0, 1), // Salle 1 : découverte (épées + une fiole)
            E(1, 1, 1, 0), // Salle 2 : premier gros à épines et premier lanceur de pavés
            E(1, 0, 1, 2), // Salle 3 (cul-de-sac, objet) : beaucoup de tirs en cloche
            E(2, 1, 0, 1), // Salle 4
            E(1, 1, 1, 1), // Salle 5 : un de chaque avant le boss
            E(0, 0, 0, 0), // boss
            E(0, 0, 0, 0), // marchand
        },
        objet = new[] { -1, -1, 4, -1, -1, -1, -1 },
    };

    // Étage 3 : Départ → Salle 1 → Salle 2, qui mène au cul-de-sac (Salle 3, à gauche) ou à la Salle 4 (en haut).
    //           Salle 4 → Marchand (à gauche) ou Salle 5 (à droite) → Boss. En haut de l'escalier : victoire.
    static PlanEtage PlanEtage3() => new PlanEtage
    {
        numero = 3, difficulte = 1.6f,
        cases = new[] { V(0, 0), V(0, 1), V(-1, 1), V(0, 2), V(1, 2), V(1, 3), V(-1, 2) },
        noms = new[] { "Salle 1", "Salle 2", "Salle 3 (cul-de-sac)", "Salle 4", "Salle 5", "Salle du boss", "Salle du marchand" },
        liens = new[] { (0, 1), (1, 2), (1, 3), (3, 4), (3, 6), (4, 5) },
        iBoss = 5, iMarchand = 6,
        // Bestiaire de l'étage 3 : uniquement les lutins steampunk (électrique, fusil, canon, grenades).
        corps = new[] { 0, 0, 0, 0, 0, 0, 0 },
        distance = new[] { 0, 0, 0, 0, 0, 0, 0 },
        escouades = new[]
        {
            E(2, 1, 0, 0), // Salle 1 : électriques + un fusil
            E(1, 1, 1, 0), // Salle 2 : premier canon
            E(1, 0, 1, 2), // Salle 3 (cul-de-sac, objet) : grenades et canon
            E(2, 1, 0, 1), // Salle 4
            E(1, 1, 1, 1), // Salle 5 : un de chaque avant le boss
            E(0, 0, 0, 0), // boss
            E(0, 0, 0, 0), // marchand
        },
        objet = new[] { -1, -1, 1, -1, -1, -1, -1 },
    };

    // Étage 4 (dernier) : Départ → Salle 1 → Salle 2, qui mène au cul-de-sac (Salle 3, à droite) ou à la Salle 4 (en haut).
    //           Salle 4 → Marchand (à droite) ou Salle 5 (à gauche) → Boss. En haut de l'escalier : victoire.
    static PlanEtage PlanEtage4() => new PlanEtage
    {
        numero = 4, difficulte = 1.9f,
        cases = new[] { V(0, 0), V(0, 1), V(1, 1), V(0, 2), V(-1, 2), V(-1, 3), V(1, 2) },
        noms = new[] { "Salle 1", "Salle 2", "Salle 3 (cul-de-sac)", "Salle 4", "Salle 5", "Salle du boss", "Salle du marchand" },
        liens = new[] { (0, 1), (1, 2), (1, 3), (3, 4), (3, 6), (4, 5) },
        iBoss = 5, iMarchand = 6,
        // Bestiaire de l'étage 4 : mages (grimoire, baguette, bâton) et soldat divin à la lance.
        corps = new[] { 0, 0, 0, 0, 0, 0, 0 },
        distance = new[] { 0, 0, 0, 0, 0, 0, 0 },
        escouades = new[]
        {
            E(1, 0, 0, 1), // Salle 1 : découverte (grimoire + bâton)
            E(1, 1, 1, 0), // Salle 2 : premier soldat et première zone astrale
            E(2, 0, 1, 0), // Salle 3 (cul-de-sac, objet) : beaucoup de sorts
            E(1, 1, 1, 1), // Salle 4
            E(2, 1, 1, 1), // Salle 5 : la plus dure avant le boss
            E(0, 0, 0, 0), // boss
            E(0, 0, 0, 0), // marchand
        },
        objet = new[] { -1, -1, 3, -1, -1, -1, -1 },
    };

    static Vector2Int V(int x, int z) => new Vector2Int(x, z);

    static void BuildScene(GameObject corps, GameObject distance, GameObject objetPrefab, ItemData[] objets)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        var camera = cam.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.09f, 0.2f);
        cam.AddComponent<AudioListener>();
        cam.AddComponent<LutinCamera>();

        // Les quatre étages, côte à côte dans la scène (aucun chemin de l'un à l'autre, sauf l'escalier).
        var plans = new[] { PlanEtage1(), PlanEtage2(), PlanEtage3(), PlanEtage4() };
        var etages = new Etage[plans.Length];
        var sallesBoss = new Transform[plans.Length];
        var toutesLesSalles = new System.Collections.Generic.List<Salle>();
        for (int e = 0; e < plans.Length; e++)
            etages[e] = ConstruireEtage(plans[e], new Vector3(e * 80f, 0f, 0f), corps, distance, objetPrefab, objets, toutesLesSalles, out sallesBoss[e]);

        // Escaliers : étage 1 → 2 → 3 → 4. En haut de l'escalier de l'étage 4 (dernier) : RunWon.
        for (int e = 0; e < plans.Length; e++)
        {
            etageEnCours = e + 1;
            var sortie = Escalier(sallesBoss[e], e + 1 < plans.Length ? etages[e + 1] : null);
            EtoileAuMur(sallesBoss[e], sortie);
        }

        // Un objet hors salle au départ de l'étage 1 : il se ramasse tout de suite (pas de combat).
        var departEtage1 = etages[0].transform.Find("Depart");
        PoserObjet(objetPrefab, departEtage1, new Vector3(1.8f, 0f, 0.5f), objets[0]);

        // Lutins (prefab et réglages de Dev A).
        var manager = new GameObject("LutinsManager").AddComponent<LutinsManager>();
        Champ(manager, "lutinPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Lutin/Lutin.prefab").GetComponent<PlayerStats>());
        Champ(manager, "settings", AssetDatabase.LoadAssetAtPath<LutinSettings>("Assets/Settings/LutinSettings.asset"));
        Champ(manager, "spawnPoint", departEtage1.Find("PointDepart"));
        var mso = new SerializedObject(manager);
        var mats = mso.FindProperty("playerMaterials");
        mats.arraySize = 2;
        mats.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Player1.mat");
        mats.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Player2.mat");
        mso.ApplyModifiedPropertiesWithoutUndo();

        // Outils de test.
        var tests = new GameObject("Tests");
        tests.AddComponent<LutinTestPanel>();
        var panneau = tests.AddComponent<SalleTestPanel>();
        var pso = new SerializedObject(panneau);
        var pl = pso.FindProperty("salles");
        pl.arraySize = toutesLesSalles.Count;
        for (int i = 0; i < toutesLesSalles.Count; i++) pl.GetArrayElementAtIndex(i).objectReferenceValue = toutesLesSalles[i];
        pso.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    // Construit un étage complet : départ, salles, murs et portes, ennemis, objets, marchand, boss.
    static Etage ConstruireEtage(PlanEtage plan, Vector3 origine, GameObject corps, GameObject distance, GameObject objetPrefab,
                                 ItemData[] objets, System.Collections.Generic.List<Salle> toutesLesSalles, out Transform salleBoss)
    {
        etageEnCours = plan.numero;
        var racine = new GameObject("Etage " + plan.numero).transform;
        racine.localPosition = origine;
        var etage = racine.gameObject.AddComponent<Etage>();
        Champ(etage, "numero", plan.numero);
        Champ(etage, "difficulte", plan.difficulte);

        int nombre = plan.cases.Length;
        float h = Taille * 0.5f;
        Vector3 Position(int i) => new Vector3(plan.cases[i].x * Taille, 0f, plan.cases[i].y * Taille);
        int Index(Vector2Int k) => System.Array.IndexOf(plan.cases, k);
        bool Relie(int a, int b) => System.Array.Exists(plan.liens, l => (l.Item1 == a && l.Item2 == b) || (l.Item1 == b && l.Item2 == a));

        // Départ (ou palier d'arrivée) sous la première salle.
        var depart = new GameObject("Depart").transform;
        depart.SetParent(racine, false);
        depart.localPosition = Position(0) + new Vector3(0f, 0f, -h - 3f);
        Sol(depart, new Vector3(6f, 0.2f, 6f));
        MurDroit(depart, new Vector3(-3f, 0f, 0f), 6f, MurBas, true);
        MurDroit(depart, new Vector3(3f, 0f, 0f), 6f, MurHaut, true);
        MurDroit(depart, new Vector3(0f, 0f, -3f), 6f, MurBas, false);
        var point = new GameObject("PointDepart").transform;
        point.SetParent(depart, false);
        point.localPosition = new Vector3(0f, 0.1f, -1f);
        Champ(etage, "pointDeDepart", point);

        var transforms = new Transform[nombre];
        var portes = new System.Collections.Generic.List<Porte>[nombre];
        for (int i = 0; i < nombre; i++)
        {
            portes[i] = new System.Collections.Generic.List<Porte>();
            var t = new GameObject(plan.noms[i]).transform;
            t.SetParent(racine, false);
            t.localPosition = Position(i);
            Sol(t, new Vector3(Taille, 0.2f, Taille), i);
            transforms[i] = t;
        }

        // Murs : chaque mur entre deux salles n'est construit qu'une fois (par la salle de gauche ou du bas).
        // Entre deux salles : mur bas, avec une porte si elles sont reliées. Bord de l'étage : mur bas du côté
        // de la caméra (gauche, bas), mur haut de l'autre côté (droite, haut).
        for (int i = 0; i < nombre; i++)
        {
            var t = transforms[i];
            var cell = plan.cases[i];

            if (Index(cell + Vector2Int.left) < 0) MurDroit(t, new Vector3(-h, 0f, 0f), Taille, MurBas, true);
            if (Index(cell + Vector2Int.down) < 0)
            {
                if (i == 0) portes[0].Add(MurAvecPorte(t, new Vector3(0f, 0f, -h), false, "Porte depart"));
                else MurDroit(t, new Vector3(0f, 0f, -h), Taille, MurBas, false);
            }

            int droite = Index(cell + Vector2Int.right);
            if (droite < 0) MurDroit(t, new Vector3(h, 0f, 0f), Taille, MurHaut, true);
            else if (Relie(i, droite)) Partager(MurAvecPorte(t, new Vector3(h, 0f, 0f), true, "Porte vers " + plan.noms[droite]), portes[i], portes[droite]);
            else MurDroit(t, new Vector3(h, 0f, 0f), Taille, MurBas, true);

            int haut = Index(cell + Vector2Int.up);
            if (haut < 0) MurDroit(t, new Vector3(0f, 0f, h), Taille, MurHaut, false);
            else if (Relie(i, haut)) Partager(MurAvecPorte(t, new Vector3(0f, 0f, h), false, "Porte vers " + plan.noms[haut]), portes[i], portes[haut]);
            else MurDroit(t, new Vector3(0f, 0f, h), Taille, MurBas, false);
        }

        // Contenu de chaque salle.
        var placesCorps = new[] { new Vector3(-3f, 0f, 1f), new Vector3(3f, 0f, 1f), new Vector3(0f, 0f, 2.5f), new Vector3(-1.5f, 0f, 3.5f) };
        var placesDistance = new[] { new Vector3(-4f, 0f, 4f), new Vector3(4f, 0f, 4f), new Vector3(0f, 0f, 4.5f) };
        for (int i = 0; i < nombre; i++)
        {
            var t = transforms[i];
            var ennemis = new GameObject("Ennemis").transform;
            ennemis.SetParent(t, false);
            for (int k = 0; k < plan.corps[i]; k++) Placer(corps, ennemis, placesCorps[k % placesCorps.Length]);
            for (int k = 0; k < plan.distance[i]; k++) Placer(distance, ennemis, placesDistance[k % placesDistance.Length]);
            var bestiaire = bestiaires != null && plan.numero - 1 < bestiaires.Length ? bestiaires[plan.numero - 1] : null;
            if (plan.escouades != null && bestiaire != null) PlacerEscouade(bestiaire, plan.escouades[i], ennemis);
            if (i == plan.iBoss) Placer(boss, ennemis, new Vector3(-1.5f, 0f, 1.5f));
            if (i == plan.iMarchand) MarchandEtEtalage(t, objets);
            if (plan.objet[i] >= 0) PoserObjet(objetPrefab, t, new Vector3(-3.5f, 0f, -3.5f), objets[plan.objet[i]]);

            var salle = t.gameObject.AddComponent<Salle>();
            var so = new SerializedObject(salle);
            var lp = so.FindProperty("portes");
            lp.arraySize = portes[i].Count;
            for (int k = 0; k < portes[i].Count; k++) lp.GetArrayElementAtIndex(k).objectReferenceValue = portes[i][k];
            // La salle du marchand n'a pas de combat : elle ne compte pas dans le score.
            if (i == plan.iMarchand) so.FindProperty("compteDansLeScore").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            toutesLesSalles.Add(salle);
        }

        // Porte du boss marquée : on sait qu'on peut encore explorer avant d'y entrer.
        foreach (var p in portes[plan.iBoss]) MarquerPorteDuBoss(p);

        salleBoss = transforms[plan.iBoss];
        return etage;
    }

    // ---------- Pour la banque de salles (BanqueSallesEtage1Builder) ----------

    // Marchand et étalage dans une salle de 12 × 12 ou plus petite (positions à ±2,5 ; 2,5).
    internal static void PoserMarchand(Transform salle)
    {
        Dossiers();
        MarchandEtEtalage(salle, ObjetsDeTest());
    }

    // Escalier (coin +x +z) et étoile au mur du fond (+z) d'une salle du boss de 12 × 12.
    // L'étage suivant de la sortie est donné à la génération (SortieEtage.DefinirEtageSuivant).
    internal static void PoserEscalierEtEtoile(Transform salle, int etage)
    {
        etageEnCours = etage;
        var sortie = Escalier(salle, null);
        EtoileAuMur(salle, sortie);
    }

    // ---------- Marchand ----------

    // Le marchand (à droite) et son étalage (à gauche), assez loin l'un de l'autre
    // pour que le bouton d'attaque vise clairement l'un ou l'autre.
    static void MarchandEtEtalage(Transform salle, ItemData[] stock)
    {
        var marchandT = new GameObject("Marchand").transform;
        marchandT.SetParent(salle, false);
        marchandT.localPosition = new Vector3(2.5f, 0f, 2.5f);
        marchandT.localRotation = Quaternion.Euler(0f, 225f, 0f);
        var corps = Primitive(PrimitiveType.Capsule, "Corps", marchandT, new Vector3(0f, 0.8f, 0f), new Vector3(0.9f, 0.8f, 0.9f));
        Teinte(corps, new Color(0.3f, 0.45f, 0.75f));
        var chapeau = Primitive(PrimitiveType.Cylinder, "Chapeau", marchandT, new Vector3(0f, 1.75f, 0f), new Vector3(0.7f, 0.15f, 0.7f));
        Teinte(chapeau, new Color(0.55f, 0.35f, 0.2f));
        var cap = marchandT.gameObject.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 0.8f, 0f);
        cap.height = 1.6f;
        cap.radius = 0.45f;
        marchandT.gameObject.AddComponent<Marchand>();

        var etalageT = new GameObject("Etalage").transform;
        etalageT.SetParent(salle, false);
        etalageT.localPosition = new Vector3(-2.5f, 0f, 2.5f);
        var table = Primitive(PrimitiveType.Cube, "Table", etalageT, new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.9f, 1f), true);
        Teinte(table, new Color(0.55f, 0.35f, 0.2f));
        for (int k = 0; k < 3; k++)
        {
            var objet = Primitive(PrimitiveType.Cube, "Objet expose", etalageT, new Vector3(-0.7f + 0.7f * k, 1.05f, 0f), Vector3.one * 0.3f);
            objet.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            Teinte(objet, new Color(0.95f, 0.75f, 0.2f));
        }
        var zone = etalageT.gameObject.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.center = new Vector3(0f, 0.6f, 0f);
        zone.size = new Vector3(2.8f, 1.2f, 1.6f);
        var etalage = etalageT.gameObject.AddComponent<Etalage>();
        stock = StockEtalage(stock);
        var so = new SerializedObject(etalage);
        var liste = so.FindProperty("stock");
        liste.arraySize = stock.Length;
        for (int i = 0; i < stock.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = stock[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Stock de l'étalage : les objets bonus non consommables de la table de tirage
    // (Assets/Data/Bonus/TableDeBonus.asset). Si la table est introuvable ou vide : les objets de test.
    static ItemData[] StockEtalage(ItemData[] secours)
    {
        var table = AssetDatabase.LoadAssetAtPath<TableDeBonus>("Assets/Data/Bonus/TableDeBonus.asset");
        if (table == null || table.objets == null) return secours;
        var liste = new System.Collections.Generic.List<ItemData>();
        foreach (var it in table.objets)
            if (it != null && !it.consommable && !liste.Contains(it)) liste.Add(it);
        return liste.Count > 0 ? liste.ToArray() : secours;
    }

    // Porte du boss : barrière rouge et panneau « Boss » au-dessus (provisoire, en attendant la créa).
    static void MarquerPorteDuBoss(Porte porte)
    {
        var barriere = porte.transform.Find("Barriere");
        if (barriere != null)
        {
            Teinte(barriere.gameObject, new Color(0.75f, 0.2f, 0.2f));
            Kit(barriere.gameObject, KitDecors.Barriere(etageEnCours, 0, new Color(1f, 0.55f, 0.55f))); // kit : barrière teintée de rouge
        }

        var panneau = new GameObject("Panneau boss");
        panneau.transform.SetParent(porte.transform, false);
        panneau.transform.localPosition = new Vector3(0f, 2f, 0f);
        panneau.transform.rotation = Quaternion.Euler(40f, 45f, 0f); // face à la caméra isométrique
        var texte = panneau.AddComponent<TMPro.TextMeshPro>();
        texte.text = "BOSS";
        texte.fontSize = 6f;
        texte.fontStyle = TMPro.FontStyles.Bold;
        texte.alignment = TMPro.TextAlignmentOptions.Center;
        texte.color = new Color(1f, 0.35f, 0.3f);
        texte.outlineWidth = 0.2f;
        texte.outlineColor = new Color32(30, 10, 10, 255);
        texte.rectTransform.sizeDelta = new Vector2(4f, 1.5f);
    }

    // ---------- Salle du boss et étage 2 ----------

    // Escalier dans le coin de la salle du boss : 4 marches de 0,25 vers une plateforme de 1 de haut.
    // Une barrière le bloque jusqu'à ce que l'étoile soit prise ; en haut, on passe à l'étage suivant.
    static SortieEtage Escalier(Transform salle, Etage etageSuivant)
    {
        var plateforme = Primitive(PrimitiveType.Cube, "Plateforme escalier", salle, new Vector3(4.5f, 0.5f, 4.5f), new Vector3(2f, 1f, 2f), true);
        Teinte(plateforme, new Color(0.6f, 0.55f, 0.45f));
        Kit(plateforme, KitDecors.Plateforme(etageEnCours));
        // Les marches sont seulement visuelles : le lutin marche sur une rampe invisible posée dessus
        // (le CharacterController accroche sur des marches étroites ; une pente de 27° passe sans problème).
        for (int k = 0; k < 4; k++)
        {
            float hauteur = 0.25f * (k + 1);
            var marche = Primitive(PrimitiveType.Cube, "Marche", salle, new Vector3(1.75f + 0.5f * k, hauteur * 0.5f, 4.5f), new Vector3(0.5f, hauteur, 2f));
            Teinte(marche, new Color(0.6f, 0.55f, 0.45f));
            Kit(marche, KitDecors.Marche(etageEnCours, hauteur, k));
        }
        var rampe = new GameObject("Rampe escalier (collision)").transform;
        rampe.SetParent(salle, false);
        rampe.localPosition = new Vector3(2.5f, 0.5f, 4.5f);
        rampe.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(1f, 2f) * Mathf.Rad2Deg);
        var col = rampe.gameObject.AddComponent<BoxCollider>();
        col.size = new Vector3(Mathf.Sqrt(5f), 0.05f, 2f);
        // Rambarde sur le côté ouvert des marches (on ne contourne pas la barrière).
        var rambarde = Primitive(PrimitiveType.Cube, "Rambarde", salle, new Vector3(2.5f, 0.6f, 3.42f), new Vector3(2.2f, 1.2f, 0.15f), true);
        Teinte(rambarde, new Color(0.5f, 0.5f, 0.56f));
        Kit(rambarde, KitDecors.Bord(etageEnCours, 2.2f, 1.2f, compteurPieces++));

        var porteT = new GameObject("Barriere escalier").transform;
        porteT.SetParent(salle, false);
        porteT.localPosition = new Vector3(1.3f, 0f, 4.5f);
        var battant = Primitive(PrimitiveType.Cube, "Barriere", porteT, new Vector3(0f, 0.5f, 0f), new Vector3(0.24f, 1f, 2f), true);
        Teinte(battant, new Color(0.55f, 0.35f, 0.2f));
        Kit(battant, KitDecors.Barriere(etageEnCours, compteurPieces++));
        var porte = porteT.gameObject.AddComponent<Porte>();
        Champ(porte, "battant", battant.transform);
        Champ(porte, "descente", 1.1f);

        var sortieT = new GameObject("Sortie etage").transform;
        sortieT.SetParent(salle, false);
        sortieT.localPosition = new Vector3(4.5f, 0f, 4.5f);
        var sortie = sortieT.gameObject.AddComponent<SortieEtage>();
        Champ(sortie, "barriere", porte);
        Champ(sortie, "etageSuivant", etageSuivant);
        return sortie;
    }

    // Étoile au mur du fond de la salle du boss. Visuel provisoire : deux losanges dorés superposés.
    static void EtoileAuMur(Transform salle, SortieEtage sortie)
    {
        var etoileT = new GameObject("Etoile").transform;
        etoileT.SetParent(salle, false);
        etoileT.localPosition = new Vector3(0f, 1.8f, Taille * 0.5f - 0.35f);
        var sphere = etoileT.gameObject.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = 1f;

        var visuel = new GameObject("Visuel").transform;
        visuel.SetParent(etoileT, false);
        for (int k = 0; k < 2; k++)
        {
            var branche = Primitive(PrimitiveType.Cube, "Branche", visuel, Vector3.zero, new Vector3(0.6f, 0.6f, 0.1f));
            branche.transform.localRotation = Quaternion.Euler(0f, 0f, 45f * k);
            Teinte(branche, new Color(1f, 0.85f, 0.3f));
        }
        var etoile = etoileT.gameObject.AddComponent<Etoile>();
        Champ(etoile, "sortie", sortie);
        Champ(etoile, "visuel", visuel);
    }

    // ---------- Pièces du kit (provisoires) ----------

    // salle : numéro de la salle dans l'étage (sol et dalles décoratives du kit), -1 pour un palier.
    static void Sol(Transform parent, Vector3 taille, int salle = -1)
    {
        var sol = Primitive(PrimitiveType.Cube, "Sol", parent, new Vector3(0f, -taille.y * 0.5f, 0f), taille, true);
        Teinte(sol, new Color(0.42f, 0.47f, 0.4f));
        Kit(sol, KitDecors.Sol(etageEnCours, taille.x, taille.z, salle));
        if (salle < 0) return;

        // Dalles uniques du kit (trappe, flaque, grande étoile…) : posées à plat juste au-dessus du sol, sans collision.
        foreach (var d in KitDecors.DallesDeSalle(etageEnCours, salle, taille.x))
        {
            var dalle = Primitive(PrimitiveType.Quad, "Dalle", parent, new Vector3(d.position.x, d.auDessus ? 0.018f : 0.012f, d.position.y), new Vector3(2f, 2f, 1f));
            dalle.transform.localRotation = Quaternion.Euler(90f, d.tournee ? 90f : 0f, 0f);
            var r = dalle.GetComponent<Renderer>();
            r.sharedMaterial = d.materiau;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // Mur plein. le long de Z si alongZ, sinon le long de X.
    static void MurDroit(Transform parent, Vector3 centreBas, float longueur, float hauteur, bool alongZ)
    {
        var taille = alongZ ? new Vector3(Epaisseur, hauteur, longueur) : new Vector3(longueur, hauteur, Epaisseur);
        var mur = Primitive(PrimitiveType.Cube, hauteur > MurBas ? "Mur" : "MurBas", parent, centreBas + Vector3.up * hauteur * 0.5f, taille, true);
        Teinte(mur, hauteur > MurBas ? new Color(0.5f, 0.5f, 0.56f) : new Color(0.58f, 0.58f, 0.62f));

        // Kit de la créa : texture vue de face, et un chaperon de couleur unie sur le dessus
        // (le dessus du cube répéterait la texture, très serrée sur 0,3 d'épaisseur).
        // Le mur est découpé en segments d'environ 2 unités, chacun sa variante ; le cube d'origine reste
        // pour la collision, sans rendu.
        bool haut = hauteur > MurBas;
        var segments = KitDecors.SegmentsDeMur(etageEnCours, longueur, haut, haut ? compteurMurs++ : compteurMursBas++);
        if (segments.Count == 0 || segments[0] == null) return;
        mur.GetComponent<Renderer>().enabled = false;
        Vector3 axe = alongZ ? Vector3.forward : Vector3.right;
        float pas = longueur / segments.Count;
        for (int k = 0; k < segments.Count; k++)
        {
            var tailleSeg = alongZ ? new Vector3(Epaisseur, hauteur, pas) : new Vector3(pas, hauteur, Epaisseur);
            var seg = Primitive(PrimitiveType.Cube, "Segment", mur.transform.parent, centreBas + axe * (-longueur * 0.5f + pas * (k + 0.5f)) + Vector3.up * hauteur * 0.5f, tailleSeg);
            Kit(seg, segments[k]);
        }

        // Murs hauts : un pilier aux deux bouts et tous les deux segments, comme sur la maquette de la créa,
        // un peu plus épais que le mur et coiffé d'un chapiteau de la couleur du chaperon. Sans collision.
        if (haut)
            for (int k = 0; k <= segments.Count; k++)
                if (k % 2 == 0 || k == segments.Count) // tous les deux segments, et toujours aux deux bouts
                    PoserPilier(mur.transform.parent, centreBas + axe * (-longueur * 0.5f + pas * k), hauteur, alongZ);
        var couleur = KitDecors.CouleurChaperon(etageEnCours);
        if (couleur == null) return;
        var tailleChaperon = alongZ ? new Vector3(Epaisseur + 0.04f, 0.06f, longueur) : new Vector3(longueur, 0.06f, Epaisseur + 0.04f);
        var chaperon = Primitive(PrimitiveType.Cube, "Chaperon", parent, centreBas + Vector3.up * (hauteur + 0.03f), tailleChaperon);
        Teinte(chaperon, couleur.Value);
    }

    static void PoserPilier(Transform parent, Vector3 piedLocal, float hauteur, bool alongZ)
    {
        var monde = parent.TransformPoint(piedLocal);
        var cle = new Vector3Int(Mathf.RoundToInt(monde.x * 20f), Mathf.RoundToInt(monde.y * 20f), Mathf.RoundToInt(monde.z * 20f));
        if (!piliersPoses.Add(cle)) return;
        var materiau = KitDecors.Pilier(etageEnCours, hauteur, compteurPieces++);
        if (materiau == null) return;
        // LISEZMOI de la créa : 0,5 de large, engagé dans le mur, 0,125 de saillie de chaque côté.
        const float cote = 0.5f;
        float profondeur = Epaisseur + 0.25f;
        var taillePilier = alongZ ? new Vector3(profondeur, hauteur, cote) : new Vector3(cote, hauteur, profondeur);
        var pilier = Primitive(PrimitiveType.Cube, "Pilier", parent, piedLocal + Vector3.up * hauteur * 0.5f, taillePilier);
        Kit(pilier, materiau);
        var couleur = KitDecors.CouleurChaperon(etageEnCours);
        if (couleur == null) return;
        var chapiteau = Primitive(PrimitiveType.Cube, "Chapiteau", parent, piedLocal + Vector3.up * (hauteur + 0.06f), taillePilier + new Vector3(0.1f, 0f, 0.1f) - Vector3.up * (hauteur - 0.12f));
        Teinte(chapiteau, couleur.Value);
    }

    // Mur bas centré sur « centre » (le long de Z si alongZ, sinon le long de X), avec un passage
    // au milieu fermé par une barrière qui descend dans le sol.
    static Porte MurAvecPorte(Transform parent, Vector3 centre, bool alongZ, string nom)
    {
        float cote = (Taille - Passage) * 0.5f;
        Vector3 axe = alongZ ? Vector3.forward : Vector3.right;
        MurDroit(parent, centre - axe * (Passage + cote) * 0.5f, cote, MurBas, alongZ);
        MurDroit(parent, centre + axe * (Passage + cote) * 0.5f, cote, MurBas, alongZ);

        var porte = new GameObject(nom).transform;
        porte.SetParent(parent, false);
        porte.localPosition = centre;
        var taille = alongZ ? new Vector3(Epaisseur * 0.8f, MurBas, Passage) : new Vector3(Passage, MurBas, Epaisseur * 0.8f);
        var battant = Primitive(PrimitiveType.Cube, "Barriere", porte, new Vector3(0f, MurBas * 0.5f, 0f), taille, true);
        Teinte(battant, new Color(0.55f, 0.35f, 0.2f));
        Kit(battant, KitDecors.Barriere(etageEnCours, compteurPieces++));
        var p = porte.gameObject.AddComponent<Porte>();
        Champ(p, "battant", battant.transform);
        Champ(p, "descente", MurBas + 0.1f);
        return p;
    }

    // Une porte entre deux salles appartient aux deux : elle se ferme pendant le combat de l'une ou de l'autre.
    static void Partager(Porte porte, System.Collections.Generic.List<Porte> a, System.Collections.Generic.List<Porte> b)
    {
        a.Add(porte);
        b.Add(porte);
    }

    // Ennemis d'un étage dans une salle, chaque type à ses places (voir Etage2Builder / Etage3Builder).
    static void PlacerEscouade(BestiaireEtage bestiaire, Escouade escouade, Transform ennemis)
    {
        for (int type = 0; type < escouade.nombres.Length && type < bestiaire.types.Length; type++)
        {
            var places = bestiaire.places[type];
            for (int k = 0; k < escouade.nombres[type]; k++) Placer(bestiaire.types[type], ennemis, places[k % places.Length]);
        }
    }

    static void Placer(GameObject prefab, Transform parent, Vector3 pos)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // tourné vers l'entrée
    }

    // ---------- Utilitaires ----------

    static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // Matériau du kit de décors, s'il existe pour cet étage (sinon la couleur provisoire reste).
    // Les pièces en cube prennent le cube du kit : sur le cube de Unity, la texture est à l'envers sur
    // certaines faces latérales (un mur vu d'un côté avait ses motifs tête en bas).
    static void Kit(GameObject go, Material materiau)
    {
        if (materiau == null) return;
        go.GetComponent<Renderer>().sharedMaterial = materiau;
        var filtre = go.GetComponent<MeshFilter>();
        if (filtre != null && filtre.sharedMesh != null && filtre.sharedMesh.name == "Cube") filtre.sharedMesh = KitDecors.CubeKit();
    }

    static void Teinte(GameObject go, Color couleur)
    {
        string path = "Assets/Materials/Monde/Provisoire_" + ColorUtility.ToHtmlStringRGB(couleur) + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard")) { color = couleur };
            AssetDatabase.CreateAsset(mat, path);
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void Champ(Object cible, string champ, object valeur)
    {
        var so = new SerializedObject(cible);
        var prop = so.FindProperty(champ);
        if (prop == null) { Debug.LogError($"Champ {champ} introuvable sur {cible}"); return; }
        switch (valeur)
        {
            case Object o: prop.objectReferenceValue = o; break;
            case float f: prop.floatValue = f; break;
            case int n: prop.intValue = n; break;
            case bool b: prop.boolValue = b; break;
            case null: prop.objectReferenceValue = null; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Dossiers()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Prefabs", "Monde");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Monde")) AssetDatabase.CreateFolder("Assets/Materials", "Monde");
    }
}
