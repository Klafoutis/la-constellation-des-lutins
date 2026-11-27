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

        // Trois salles vers +Z. Porte d'entrée de la salle n = porte de sortie de la salle n-1.
        const int nombre = 3;
        var salles = new Salle[nombre];
        Porte porteEntree = null;
        for (int i = 0; i < nombre; i++)
        {
            var salleT = new GameObject("Salle " + (i + 1)).transform;
            salleT.SetParent(niveau, false);
            salleT.localPosition = new Vector3(0f, 0f, i * Taille);
            Sol(salleT, new Vector3(Taille, 0.2f, Taille));
            MurDroit(salleT, new Vector3(-Taille * 0.5f, 0f, 0f), Taille, MurBas, true);  // gauche : bas
            MurDroit(salleT, new Vector3(Taille * 0.5f, 0f, 0f), Taille, MurHaut, true);  // droite : haut

            // Mur du bas (entrée) avec sa porte, créé par la salle précédente sauf pour la première.
            if (i == 0) porteEntree = MurAvecPorte(salleT, -Taille * 0.5f, "Porte entree");

            // Mur du haut : porte vers la salle suivante, ou mur haut plein pour la dernière salle.
            Porte porteSortie = null;
            if (i < nombre - 1) porteSortie = MurAvecPorte(salleT, Taille * 0.5f, "Porte sortie");
            else MurDroit(salleT, new Vector3(0f, 0f, Taille * 0.5f), Taille, MurHaut, false);

            var pointEntree = new GameObject("PointEntree").transform;
            pointEntree.SetParent(salleT, false);
            pointEntree.localPosition = new Vector3(0f, 0.1f, -Taille * 0.5f + 1.5f);

            var salle = salleT.gameObject.AddComponent<Salle>();
            Champ(salle, "pointEntree", pointEntree);
            Champ(salle, "porteEntree", porteEntree);
            Champ(salle, "porteSortie", porteSortie);
            salles[i] = salle;
            porteEntree = porteSortie;

            // Ennemis : difficulté qui monte d'une salle à l'autre.
            var ennemis = new GameObject("Ennemis").transform;
            ennemis.SetParent(salleT, false);
            switch (i)
            {
                case 0:
                    Placer(corps, ennemis, new Vector3(-2f, 0f, 2f));
                    Placer(corps, ennemis, new Vector3(2f, 0f, 2f));
                    PoserObjet(objetPrefab, salleT, new Vector3(0f, 0f, 3.5f), objets[1]);
                    break;
                case 1:
                    Placer(corps, ennemis, new Vector3(-3f, 0f, 1f));
                    Placer(corps, ennemis, new Vector3(3f, 0f, 1f));
                    Placer(distance, ennemis, new Vector3(0f, 0f, 4f));
                    PoserObjet(objetPrefab, salleT, new Vector3(-3.5f, 0f, -1f), objets[2]);
                    break;
                default:
                    Placer(corps, ennemis, new Vector3(0f, 0f, 1f));
                    Placer(distance, ennemis, new Vector3(-4f, 0f, 4f));
                    Placer(distance, ennemis, new Vector3(4f, 0f, 4f));
                    PoserObjet(objetPrefab, salleT, new Vector3(-2f, 0f, 2.5f), objets[3]);
                    PoserObjet(objetPrefab, salleT, new Vector3(2f, 0f, 2.5f), objets[4]);
                    break;
            }
        }

        var etage = niveau.gameObject.AddComponent<Etage>();
        var so = new SerializedObject(etage);
        var liste = so.FindProperty("salles");
        liste.arraySize = nombre;
        for (int i = 0; i < nombre; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = salles[i];
        so.ApplyModifiedPropertiesWithoutUndo();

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
        pl.arraySize = nombre;
        for (int i = 0; i < nombre; i++) pl.GetArrayElementAtIndex(i).objectReferenceValue = salles[i];
        pso.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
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

    // Mur bas le long de X à la position z, avec un passage au centre fermé par une barrière qui descend.
    static Porte MurAvecPorte(Transform parent, float z, string nom)
    {
        float cote = (Taille - Passage) * 0.5f;
        MurDroit(parent, new Vector3(-(Passage + cote) * 0.5f, 0f, z), cote, MurBas, false);
        MurDroit(parent, new Vector3((Passage + cote) * 0.5f, 0f, z), cote, MurBas, false);

        var porte = new GameObject(nom).transform;
        porte.SetParent(parent, false);
        porte.localPosition = new Vector3(0f, 0f, z);
        var battant = Primitive(PrimitiveType.Cube, "Barriere", porte, new Vector3(0f, MurBas * 0.5f, 0f), new Vector3(Passage, MurBas, Epaisseur * 0.8f), true);
        Teinte(battant, new Color(0.55f, 0.35f, 0.2f));
        var p = porte.gameObject.AddComponent<Porte>();
        Champ(p, "battant", battant.transform);
        Champ(p, "ouverteAuDepart", true); // la salle la ferme au démarrage (sortie) ou au début du combat (entrée)
        Champ(p, "descente", MurBas + 0.1f);
        return p;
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
