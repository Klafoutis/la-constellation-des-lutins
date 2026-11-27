using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Construit le prefab provisoire du lutin, l'asset de réglages et la scène Test_Lutin.
// Menu : Lutins > Construire le lutin et la scène Test_Lutin.
// Relançable : le prefab, les réglages et la scène sont recréés (les réglages existants sont gardés).
public static class LutinSetupBuilder
{
    const string PrefabPath = "Assets/Prefabs/Lutin/Lutin.prefab";
    const string SettingsPath = "Assets/Settings/LutinSettings.asset";
    const string ScenePath = "Assets/Scenes/Test_Lutin.unity";

    [MenuItem("Lutins/Construire le lutin et la scène Test_Lutin")]
    public static void BuildAll()
    {
        var settings = GetOrCreateSettings();
        var prefab = BuildPrefab();
        BuildScene(prefab, settings);
        AssetDatabase.SaveAssets();
        Debug.Log("Lutin : prefab, réglages et scène Test_Lutin construits.");
    }

    // Pour l'appel en ligne de commande (-executeMethod).
    public static void BuildFromCommandLine()
    {
        BuildAll();
        EditorApplication.Exit(0);
    }

    static LutinSettings GetOrCreateSettings()
    {
        var settings = AssetDatabase.LoadAssetAtPath<LutinSettings>(SettingsPath);
        if (settings != null) return settings;
        EnsureFolder("Assets/Settings");
        settings = ScriptableObject.CreateInstance<LutinSettings>();
        AssetDatabase.CreateAsset(settings, SettingsPath);
        return settings;
    }

    const string CataloguePath = "Assets/Settings/CatalogueObjetsVisibles.asset";

    // Catalogue des objets visibles : créé vide une seule fois, puis rempli à la main (jamais écrasé).
    static CatalogueObjetsVisibles GetOrCreateCatalogue()
    {
        var cat = AssetDatabase.LoadAssetAtPath<CatalogueObjetsVisibles>(CataloguePath);
        if (cat != null) return cat;
        EnsureFolder("Assets/Settings");
        cat = ScriptableObject.CreateInstance<CatalogueObjetsVisibles>();
        AssetDatabase.CreateAsset(cat, CataloguePath);
        return cat;
    }

    static GameObject BuildPrefab()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Lutin");

        var root = new GameObject("Lutin");
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.2f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.6f, 0f);
        cc.stepOffset = 0.3f;
        cc.slopeLimit = 45f;

        root.AddComponent<PlayerStats>();
        root.AddComponent<LutinInput>();
        var controller = root.AddComponent<LutinController>();
        var attack = root.AddComponent<LutinAttack>();
        var sac = root.AddComponent<LutinSacADos>();
        root.AddComponent<LutinAnimator>(); // sans Animator pour l'instant : garde les visuels provisoires
        root.AddComponent<LutinBonus>();    // effets des objets bonus (taille, compagnons, bombes…)

        // Visuel provisoire : capsule + nez (pour voir la direction) + sac + épée.
        var visual = new GameObject("Visuel").transform;
        visual.SetParent(root.transform, false);
        // Le pivot de la roulade est au centre du corps.
        visual.localPosition = new Vector3(0f, 0.6f, 0f);

        var body = Primitive(PrimitiveType.Capsule, "Corps", visual, new Vector3(0f, 0f, 0f), new Vector3(0.7f, 0.6f, 0.7f));
        body.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Player1.mat");
        Primitive(PrimitiveType.Cube, "Nez", visual, new Vector3(0f, 0.2f, 0.35f), new Vector3(0.15f, 0.15f, 0.15f));
        var backpack = Primitive(PrimitiveType.Cube, "SacADos", visual, new Vector3(0f, 0.1f, -0.4f), new Vector3(0.5f, 0.55f, 0.3f));
        Tint(backpack, new Color(0.55f, 0.35f, 0.2f));

        var swordPivot = new GameObject("Epee").transform;
        swordPivot.SetParent(visual, false);
        swordPivot.localPosition = new Vector3(0.35f, 0f, 0f);
        var blade = Primitive(PrimitiveType.Cube, "Lame", swordPivot, new Vector3(0f, 0f, 0.5f), new Vector3(0.08f, 0.08f, 0.8f));
        Tint(blade, new Color(0.85f, 0.85f, 0.9f));

        SetField(controller, "visual", visual);
        SetField(attack, "sword", swordPivot);
        SetField(sac, "backpack", backpack.transform);

        // Emplacements des objets visibles, dans l'ordre où ils se remplissent.
        var objets = root.AddComponent<LutinObjetsVisibles>();
        SetField(objets, "catalogue", GetOrCreateCatalogue());

        // Sommet du sac : enfant du sac, il monte quand le sac grossit. Les objets en trop s'y empilent.
        // Le sac provisoire est un cube de 1 mis à l'échelle : son sommet est à 0,5 en local.
        var sommet = new GameObject("SommetDuSac").transform;
        sommet.SetParent(backpack.transform, false);
        sommet.localPosition = new Vector3(0f, 0.5f, 0f);
        SetField(objets, "sommetDuSac", sommet);
        var emplacements = new (Emplacement e, Vector3 pos)[]
        {
            (Emplacement.CeintureGauche, new Vector3(-0.37f, -0.1f, 0.05f)),
            (Emplacement.CeintureDroite, new Vector3(0.37f, -0.1f, -0.15f)),
            (Emplacement.Epaule, new Vector3(-0.3f, 0.35f, 0f)),
            (Emplacement.Tete, new Vector3(0f, 0.68f, 0f)),
            (Emplacement.Dos, new Vector3(0f, -0.3f, -0.4f)), // sous le sac, qui grossit
            (Emplacement.Pieds, new Vector3(0f, -0.58f, 0.05f)),
            (Emplacement.Cou, new Vector3(0f, 0.3f, 0.3f)),
            (Emplacement.Poignet, new Vector3(0.4f, -0.05f, 0.1f)),
            (Emplacement.Visage, new Vector3(0f, 0.3f, 0.34f)),
        };
        var so = new SerializedObject(objets);
        var points = so.FindProperty("points");
        points.arraySize = emplacements.Length;
        for (int i = 0; i < emplacements.Length; i++)
        {
            var ancre = new GameObject("Emplacement_" + emplacements[i].e).transform;
            ancre.SetParent(visual, false);
            ancre.localPosition = emplacements[i].pos;
            var p = points.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("emplacement").enumValueIndex = (int)emplacements[i].e;
            p.FindPropertyRelative("ancre").objectReferenceValue = ancre;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void BuildScene(GameObject lutinPrefab, LutinSettings settings)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lumière unique (borne sans carte graphique : une seule lumière temps réel).
        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.2f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<LutinCamera>();
        camGo.transform.position = new Vector3(-12f, 14f, -12f);

        // Sol et murs
        var level = new GameObject("Niveau").transform;
        var ground = Primitive(PrimitiveType.Cube, "Sol", level, new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), keepCollider: true);
        Tint(ground, new Color(0.35f, 0.45f, 0.35f));
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f;
            var wall = Primitive(PrimitiveType.Cube, "Mur", level, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 1f, 20f), Vector3.one, keepCollider: true);
            wall.transform.localRotation = Quaternion.Euler(0f, a, 0f);
            wall.transform.localScale = new Vector3(40f, 2f, 1f);
            Tint(wall, new Color(0.5f, 0.5f, 0.55f));
        }

        // Verticalité : une rampe qui monte vers une plateforme, et des marches.
        var platform = Primitive(PrimitiveType.Cube, "Plateforme", level, new Vector3(10f, 1f, 10f), new Vector3(8f, 2f, 8f), keepCollider: true);
        Tint(platform, new Color(0.6f, 0.55f, 0.45f));
        var ramp = Primitive(PrimitiveType.Cube, "Rampe", level, new Vector3(10f, 0.95f, 3.2f), new Vector3(3f, 0.3f, 6f), keepCollider: true);
        ramp.transform.localRotation = Quaternion.Euler(-19f, 0f, 0f);
        Tint(ramp, new Color(0.6f, 0.55f, 0.45f));
        for (int s = 0; s < 5; s++)
        {
            // Marches de 25 cm : le lutin les monte grâce au stepOffset (30 cm).
            float h = 0.25f * (s + 1);
            var step = Primitive(PrimitiveType.Cube, "Marche", level, new Vector3(-10f + s * 0.8f, h * 0.5f, 10f), new Vector3(0.8f, h, 3f), keepCollider: true);
            Tint(step, new Color(0.55f, 0.5f, 0.5f));
        }

        // Gestionnaire des lutins
        var spawn = new GameObject("Depart").transform;
        spawn.position = new Vector3(0f, 0.1f, 0f);
        var manager = new GameObject("LutinsManager").AddComponent<LutinsManager>();
        SetField(manager, "lutinPrefab", lutinPrefab.GetComponent<PlayerStats>());
        SetField(manager, "settings", settings);
        SetField(manager, "spawnPoint", spawn);
        var so = new SerializedObject(manager);
        var mats = so.FindProperty("playerMaterials");
        mats.arraySize = 2;
        mats.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Player1.mat");
        mats.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Player2.mat");
        so.ApplyModifiedPropertiesWithoutUndo();

        // Outils de test
        var tests = new GameObject("Tests").transform;
        tests.gameObject.AddComponent<LutinTestPanel>();
        tests.gameObject.AddComponent<PoidsMesures>();

        for (int i = 0; i < 3; i++)
        {
            var m = Primitive(PrimitiveType.Cylinder, "Mannequin", tests, new Vector3(-4f + i * 2.5f, 0.75f, 5f), new Vector3(0.7f, 0.75f, 0.7f), keepCollider: true);
            Tint(m, new Color(0.8f, 0.3f, 0.3f));
            m.AddComponent<MannequinTest>();
        }

        var trap = Primitive(PrimitiveType.Cube, "Piege", tests, new Vector3(0f, 0.05f, -6f), new Vector3(4f, 0.1f, 2f), keepCollider: true);
        Tint(trap, new Color(0.9f, 0.5f, 0.1f));
        trap.GetComponent<Collider>().isTrigger = true;
        var trapCol = (BoxCollider)trap.GetComponent<Collider>();
        trapCol.size = new Vector3(1f, 20f, 1f); // zone haute pour toucher le lutin entier
        var rb = trap.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        trap.AddComponent<PiegeTest>();

        // Un objet de chaque poids, sur l'échelle 1 à 5 proposée pour les objets.
        AddObjet(tests, "Plume", 1f, new Vector3(3f, 0.3f, -2f), new Color(1f, 1f, 1f));
        AddObjet(tests, "Bourse", 2f, new Vector3(4.5f, 0.3f, -2f), new Color(0.55f, 0.35f, 0.2f));
        AddObjet(tests, "Pierre", 3f, new Vector3(6f, 0.3f, -2f), new Color(0.5f, 0.5f, 0.5f));
        AddObjet(tests, "Marteau", 4f, new Vector3(7.5f, 0.3f, -2f), new Color(0.35f, 0.45f, 0.35f));
        AddObjet(tests, "Enclume", 5f, new Vector3(9f, 0.3f, -2f), new Color(0.2f, 0.2f, 0.25f));

        EnsureFolder("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static void AddObjet(Transform parent, string displayName, float weight, Vector3 pos, Color color)
    {
        float size = 0.3f + weight * 0.08f;
        var go = Primitive(PrimitiveType.Sphere, "Objet " + displayName, parent, pos, Vector3.one * size, keepCollider: true);
        go.GetComponent<Collider>().isTrigger = true;
        Tint(go, color);
        var obj = go.AddComponent<ObjetTest>();
        SetField(obj, "displayName", displayName);
        SetField(obj, "weight", weight);
    }

    // --- utilitaires ---

    static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Tint(GameObject go, Color color)
    {
        var shader = Shader.Find("Standard");
        var mat = new Material(shader) { color = color };
        // Matériau intégré à la scène / au prefab : provisoire, en attendant les modèles de la créa.
        go.GetComponent<Renderer>().sharedMaterial = mat;
        SaveMaterial(go, mat);
    }

    // Les matériaux d'un prefab doivent être des assets : on les range dans un dossier dédié.
    static void SaveMaterial(GameObject go, Material mat)
    {
        EnsureFolder("Assets/Materials/Lutin");
        string key = ColorUtility.ToHtmlStringRGB(mat.color);
        string path = "Assets/Materials/Lutin/Provisoire_" + key + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mat, path);
            existing = mat;
        }
        go.GetComponent<Renderer>().sharedMaterial = existing;
    }

    static void SetField(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogError($"Champ {field} introuvable sur {target}");
            return;
        }
        switch (value)
        {
            case Object o: prop.objectReferenceValue = o; break;
            case float f: prop.floatValue = f; break;
            case string s: prop.stringValue = s; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
