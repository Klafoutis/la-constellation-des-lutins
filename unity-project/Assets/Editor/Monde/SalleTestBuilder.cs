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

    [MenuItem("Monde/Construire la scène Test_Salle")]
    public static void BuildAll()
    {
        Dossiers();
        var projectile = PrefabProjectile();
        var corps = PrefabCorpsACorps();
        var distance = PrefabDistance(projectile);
        var objetPrefab = PrefabObjetAuSol();
        var objets = ObjetsDeTest();
        boss = PrefabBossProvisoire();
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

    static void BuildScene(GameObject corps, GameObject distance, GameObject objetPrefab, ItemData[] objets)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        var c = cam.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.09f, 0.2f);
        cam.AddComponent<AudioListener>();
        cam.AddComponent<LutinCamera>();

        var niveau = new GameObject("Etage 1").transform;

        // Départ : une petite zone avant la première salle.
        var depart = new GameObject("Depart").transform;
        depart.SetParent(niveau, false);
        depart.localPosition = new Vector3(0f, 0f, -Taille * 0.5f - 3f);
        Sol(depart, new Vector3(6f, 0.2f, 6f));
        MurDroit(depart, new Vector3(-3f, 0f, 0f), 6f, MurBas, true);   // gauche (côté caméra)
        MurDroit(depart, new Vector3(3f, 0f, 0f), 6f, MurHaut, true);   // droite
        MurDroit(depart, new Vector3(0f, 0f, -3f), 6f, MurBas, false);  // bas (côté caméra)
        var spawn = new GameObject("PointDepart").transform;
        spawn.SetParent(depart, false);
        spawn.localPosition = new Vector3(0f, 0.1f, -1f);
        // Un objet hors salle : il se ramasse tout de suite (pas de combat).
        PoserObjet(objetPrefab, depart, new Vector3(1.8f, 0f, 0.5f), objets[0]);

        niveau.gameObject.AddComponent<Etage>();

        // Plan de l'étage, en cases de salle (x vers la droite de l'écran, z vers le haut) :
        //   (0,2) Salle 5
        //     |
        //   (0,1) Salle 3 ── (1,1) Salle 4, cul-de-sac
        //     |
        //   (0,0) Salle 1 ── (1,0) Salle 2, cul-de-sac
        //     |
        //   Départ
        // Dans les salles 1 et 3, le joueur a le choix entre deux portes.
        // Au bout : la salle du boss (0,3), avec l'étoile au mur et l'escalier vers l'étage 2.
        // Depuis la salle 5 : la porte marquée du boss (en haut) ou la salle du marchand (à droite).
        // Le marchand est dans une branche : on peut le rater, d'où la porte du boss marquée.
        var plan = new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(0, 2), new Vector2Int(0, 3), new Vector2Int(1, 2) };
        string[] noms = { "Salle 1", "Salle 2 (cul-de-sac)", "Salle 3", "Salle 4 (cul-de-sac)", "Salle 5", "Salle du boss", "Salle du marchand" };
        var liens = new[] { (0, 1), (0, 2), (2, 3), (2, 4), (4, 5), (4, 6) };
        const int iBoss = 5, iMarchand = 6;
        int nombre = plan.Length;

        var salles = new Salle[nombre];
        var portes = new System.Collections.Generic.List<Porte>[nombre];
        var transforms = new Transform[nombre];
        for (int i = 0; i < nombre; i++)
        {
            portes[i] = new System.Collections.Generic.List<Porte>();
            var t = new GameObject(noms[i]).transform;
            t.SetParent(niveau, false);
            t.localPosition = new Vector3(plan[i].x * Taille, 0f, plan[i].y * Taille);
            Sol(t, new Vector3(Taille, 0.2f, Taille));
            transforms[i] = t;
        }

        int Index(Vector2Int k) => System.Array.IndexOf(plan, k);
        bool Relie(int a, int b) => System.Array.Exists(liens, l => (l.Item1 == a && l.Item2 == b) || (l.Item1 == b && l.Item2 == a));

        // Murs : chaque mur entre deux salles n'est construit qu'une fois (par la salle de gauche ou du bas).
        // Entre deux salles : mur bas, avec une porte si elles sont reliées. Bord de l'étage : mur bas du côté
        // de la caméra (gauche, bas), mur haut de l'autre côté (droite, haut).
        float h = Taille * 0.5f;
        for (int i = 0; i < nombre; i++)
        {
            var t = transforms[i];
            var cell = plan[i];

            if (Index(cell + Vector2Int.left) < 0) MurDroit(t, new Vector3(-h, 0f, 0f), Taille, MurBas, true);
            if (Index(cell + Vector2Int.down) < 0)
            {
                if (i == 0) portes[0].Add(MurAvecPorte(t, new Vector3(0f, 0f, -h), false, "Porte depart"));
                else MurDroit(t, new Vector3(0f, 0f, -h), Taille, MurBas, false);
            }

            int droite = Index(cell + Vector2Int.right);
            if (droite < 0) MurDroit(t, new Vector3(h, 0f, 0f), Taille, MurHaut, true);
            else if (Relie(i, droite)) Partager(MurAvecPorte(t, new Vector3(h, 0f, 0f), true, "Porte vers " + noms[droite]), portes[i], portes[droite]);
            else MurDroit(t, new Vector3(h, 0f, 0f), Taille, MurBas, true);

            int haut = Index(cell + Vector2Int.up);
            if (haut < 0) MurDroit(t, new Vector3(0f, 0f, h), Taille, MurHaut, false);
            else if (Relie(i, haut)) Partager(MurAvecPorte(t, new Vector3(0f, 0f, h), false, "Porte vers " + noms[haut]), portes[i], portes[haut]);
            else MurDroit(t, new Vector3(0f, 0f, h), Taille, MurBas, false);
        }

        // Ennemis et objets : les culs-de-sac coûtent un combat mais gardent un objet.
        for (int i = 0; i < nombre; i++)
        {
            var t = transforms[i];
            var ennemis = new GameObject("Ennemis").transform;
            ennemis.SetParent(t, false);
            switch (i)
            {
                case 0:
                    Placer(corps, ennemis, new Vector3(-2f, 0f, 2f));
                    Placer(corps, ennemis, new Vector3(2f, 0f, 2f));
                    PoserObjet(objetPrefab, t, new Vector3(-3f, 0f, -3f), objets[1]);
                    break;
                case 1:
                    Placer(corps, ennemis, new Vector3(0f, 0f, 1f));
                    Placer(distance, ennemis, new Vector3(3f, 0f, 3f));
                    PoserObjet(objetPrefab, t, new Vector3(3.5f, 0f, -3.5f), objets[4]);
                    break;
                case 2:
                    Placer(corps, ennemis, new Vector3(-3f, 0f, 1f));
                    Placer(corps, ennemis, new Vector3(3f, 0f, 1f));
                    Placer(distance, ennemis, new Vector3(0f, 0f, 4f));
                    PoserObjet(objetPrefab, t, new Vector3(-3.5f, 0f, -2f), objets[2]);
                    break;
                case 3:
                    Placer(distance, ennemis, new Vector3(-3f, 0f, 3f));
                    Placer(distance, ennemis, new Vector3(3f, 0f, 3f));
                    PoserObjet(objetPrefab, t, new Vector3(3.5f, 0f, 3.5f), objets[3]);
                    break;
                case 4:
                    Placer(corps, ennemis, new Vector3(0f, 0f, 1f));
                    Placer(distance, ennemis, new Vector3(-4f, 0f, 4f));
                    Placer(distance, ennemis, new Vector3(4f, 0f, 4f));
                    break;
                case iBoss:
                    Placer(boss, ennemis, new Vector3(-1.5f, 0f, 1.5f));
                    break;
                case iMarchand:
                    MarchandEtEtalage(t, objets);
                    break;
            }

            var salle = t.gameObject.AddComponent<Salle>();
            var so = new SerializedObject(salle);
            var lp = so.FindProperty("portes");
            lp.arraySize = portes[i].Count;
            for (int k = 0; k < portes[i].Count; k++) lp.GetArrayElementAtIndex(k).objectReferenceValue = portes[i][k];
            so.ApplyModifiedPropertiesWithoutUndo();
            salles[i] = salle;
        }

        // Salle du boss : étoile au mur du fond, escalier vers l'étage 2 fermé tant que l'étoile n'est pas prise.
        Champ(niveau.GetComponent<Etage>(), "pointDeDepart", spawn);
        var salleEtage2 = ConstruireEtage2(corps, out var etage2);
        var sortie = Escalier(transforms[iBoss], etage2);
        EtoileAuMur(transforms[iBoss], sortie);

        // Salle du marchand : pas de combat, ne compte pas dans le score.
        var smso = new SerializedObject(salles[iMarchand]);
        smso.FindProperty("compteDansLeScore").boolValue = false;
        smso.ApplyModifiedPropertiesWithoutUndo();

        // Porte du boss marquée : on sait qu'on peut encore explorer avant d'y entrer.
        foreach (var p in portes[iBoss]) MarquerPorteDuBoss(p);

        var toutesLesSalles = new System.Collections.Generic.List<Salle>(salles) { salleEtage2 };

        // Lutins (prefab et réglages de Dev A).
        var manager = new GameObject("LutinsManager").AddComponent<LutinsManager>();
        Champ(manager, "lutinPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Lutin/Lutin.prefab").GetComponent<PlayerStats>());
        Champ(manager, "settings", AssetDatabase.LoadAssetAtPath<LutinSettings>("Assets/Settings/LutinSettings.asset"));
        Champ(manager, "spawnPoint", spawn);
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
        var so = new SerializedObject(etalage);
        var liste = so.FindProperty("stock");
        liste.arraySize = stock.Length;
        for (int i = 0; i < stock.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = stock[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Porte du boss : barrière rouge et panneau « Boss » au-dessus (provisoire, en attendant la créa).
    static void MarquerPorteDuBoss(Porte porte)
    {
        var barriere = porte.transform.Find("Barriere");
        if (barriere != null) Teinte(barriere.gameObject, new Color(0.75f, 0.2f, 0.2f));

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
        // Les marches sont seulement visuelles : le lutin marche sur une rampe invisible posée dessus
        // (le CharacterController accroche sur des marches étroites ; une pente de 27° passe sans problème).
        for (int k = 0; k < 4; k++)
        {
            float hauteur = 0.25f * (k + 1);
            var marche = Primitive(PrimitiveType.Cube, "Marche", salle, new Vector3(1.75f + 0.5f * k, hauteur * 0.5f, 4.5f), new Vector3(0.5f, hauteur, 2f));
            Teinte(marche, new Color(0.6f, 0.55f, 0.45f));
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

        var porteT = new GameObject("Barriere escalier").transform;
        porteT.SetParent(salle, false);
        porteT.localPosition = new Vector3(1.3f, 0f, 4.5f);
        var battant = Primitive(PrimitiveType.Cube, "Barriere", porteT, new Vector3(0f, 0.5f, 0f), new Vector3(0.24f, 1f, 2f), true);
        Teinte(battant, new Color(0.55f, 0.35f, 0.2f));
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

    // Petit étage 2 de test, à l'écart : un palier d'arrivée, puis une salle avec deux ennemis.
    // Pas de chemin vers l'étage 1 : on ne peut pas redescendre.
    static Salle ConstruireEtage2(GameObject corps, out Etage etage)
    {
        var racine = new GameObject("Etage 2").transform;
        racine.localPosition = new Vector3(60f, 0f, 0f);
        etage = racine.gameObject.AddComponent<Etage>();
        Champ(etage, "numero", 2);

        var palier = new GameObject("Arrivee").transform;
        palier.SetParent(racine, false);
        palier.localPosition = new Vector3(0f, 0f, -Taille * 0.5f - 3f);
        Sol(palier, new Vector3(6f, 0.2f, 6f));
        MurDroit(palier, new Vector3(-3f, 0f, 0f), 6f, MurBas, true);
        MurDroit(palier, new Vector3(3f, 0f, 0f), 6f, MurHaut, true);
        MurDroit(palier, new Vector3(0f, 0f, -3f), 6f, MurBas, false);
        var arrivee = new GameObject("PointArrivee").transform;
        arrivee.SetParent(palier, false);
        arrivee.localPosition = new Vector3(0f, 0.1f, -0.5f);
        Champ(etage, "pointDeDepart", arrivee);

        var t = new GameObject("Etage 2 - Salle 1").transform;
        t.SetParent(racine, false);
        Sol(t, new Vector3(Taille, 0.2f, Taille));
        float h = Taille * 0.5f;
        MurDroit(t, new Vector3(-h, 0f, 0f), Taille, MurBas, true);
        MurDroit(t, new Vector3(h, 0f, 0f), Taille, MurHaut, true);
        MurDroit(t, new Vector3(0f, 0f, h), Taille, MurHaut, false);
        var porte = MurAvecPorte(t, new Vector3(0f, 0f, -h), false, "Porte arrivee");
        var ennemis = new GameObject("Ennemis").transform;
        ennemis.SetParent(t, false);
        Placer(corps, ennemis, new Vector3(-2f, 0f, 2f));
        Placer(corps, ennemis, new Vector3(2f, 0f, 2f));

        var salle = t.gameObject.AddComponent<Salle>();
        var so = new SerializedObject(salle);
        var lp = so.FindProperty("portes");
        lp.arraySize = 1;
        lp.GetArrayElementAtIndex(0).objectReferenceValue = porte;
        so.ApplyModifiedPropertiesWithoutUndo();
        return salle;
    }

    // ---------- Pièces du kit (provisoires) ----------

    static void Sol(Transform parent, Vector3 taille)
    {
        var sol = Primitive(PrimitiveType.Cube, "Sol", parent, new Vector3(0f, -taille.y * 0.5f, 0f), taille, true);
        Teinte(sol, new Color(0.42f, 0.47f, 0.4f));
    }

    // Mur plein. le long de Z si alongZ, sinon le long de X.
    static void MurDroit(Transform parent, Vector3 centreBas, float longueur, float hauteur, bool alongZ)
    {
        var taille = alongZ ? new Vector3(Epaisseur, hauteur, longueur) : new Vector3(longueur, hauteur, Epaisseur);
        var mur = Primitive(PrimitiveType.Cube, hauteur > MurBas ? "Mur" : "MurBas", parent, centreBas + Vector3.up * hauteur * 0.5f, taille, true);
        Teinte(mur, hauteur > MurBas ? new Color(0.5f, 0.5f, 0.56f) : new Color(0.58f, 0.58f, 0.62f));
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
