using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Construit la scène de démo Demo_Etage1 (éléments repris d'ExemplePF) à partir de Test_Salle :
// coffres en fin de salle, boss à 3 attaques dans chaque salle du boss, écran titre / HUD / fin de partie.
// Le marchand, l'étoile au mur et l'escalier viennent de Test_Salle (SalleTestBuilder).
// Prefabs provisoires (primitives, shader Standard).
// Menu : Monde > Construire la démo (étage 1). Relançable.
public static class DemoBuilder
{
    const string Dossier = "Assets/Prefabs/Monde";
    const string ScenePath = "Assets/Scenes/Demo_Etage1.unity";

    [MenuItem("Monde/Construire la démo (étage 1)")]
    public static void Construire()
    {
        // Scène de base : Test_Salle (3 étages, portes, ennemis, marchand, étoile, lutins), construite par SalleTestBuilder.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Test_Salle.unity") == null) SalleTestBuilder.BuildAll();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var coffre = PrefabCoffre();
        var boss = PrefabBoss();

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Test_Salle.unity", OpenSceneMode.Single);
        // NewScene/OpenScene peuvent décharger les prefabs : on les recharge.
        coffre = AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/Coffre.prefab");
        boss = AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/Boss.prefab");

        // Outils de test et objets de test retirés : les objets viennent des coffres.
        var tests = GameObject.Find("Tests");
        if (tests != null) Object.DestroyImmediate(tests);
        foreach (var o in Object.FindObjectsByType<ObjetAuSol>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(o.gameObject);

        // Étages 1, 2 et 3 générés au hasard à chaque partie (GenerateurEtage + banque de salles) ; étage 4 inchangé.
        EtageGenere(coffre.GetComponent<Coffre>());
        Etage2GenereBuilder.Brancher(); // étage 2 généré lui aussi (banque de l'étage 2)
        Etage3GenereBuilder.Brancher(); // étage 3 généré lui aussi (banque de l'étage 3, les ateliers des gnomes)

        var salles = Object.FindObjectsByType<Salle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var s in salles)
        {
            if (s.name.StartsWith("Salle du boss"))
            {
                // Le boss provisoire de Test_Salle laisse la place au gardien à 3 attaques.
                // L'étoile au mur et l'escalier sont déjà posés par SalleTestBuilder.
                var ennemis = s.transform.Find("Ennemis");
                if (ennemis == null) continue;
                for (int i = ennemis.childCount - 1; i >= 0; i--) Object.DestroyImmediate(ennemis.GetChild(i).gameObject);
                var b = (GameObject)PrefabUtility.InstantiatePrefab(boss, ennemis);
                b.transform.localPosition = new Vector3(0f, 0f, 2.5f);
                b.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                continue;
            }

            // Le marchand et son étalage sont posés par SalleTestBuilder : pas de coffre chez lui.
            if (s.name.StartsWith("Salle du marchand")) continue;

            // Un coffre sort au milieu de la salle quand elle est terminée.
            Champ(s, "coffreEnFin", coffre.GetComponent<Coffre>());
        }

        new GameObject("Ecrans (titre, HUD, fin)").AddComponent<EcranDemo>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AjouterAuxBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Monde : scène Demo_Etage1 construite.");
    }

    // ---------- Étage 1 généré ----------

    // Les salles fixes de l'étage 1 (Test_Salle) sont retirées : l'étage ne garde que son point de départ
    // et reçoit un GenerateurEtage, qui construit départ, salles, couloirs, portes, marchand et boss au lancement.
    static void EtageGenere(Coffre coffre)
    {
        Etage etage1 = null, etage2 = null;
        foreach (var e in Object.FindObjectsByType<Etage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (e.Numero == 1) etage1 = e;
            else if (e.Numero == 2) etage2 = e;
        }
        if (etage1 == null) { Debug.LogError("Démo : pas d'étage 1 dans Test_Salle."); return; }

        var banque = BanqueSallesEtage1Builder.Construire(false);

        for (int i = etage1.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(etage1.transform.GetChild(i).gameObject);
        var point = new GameObject("PointDepart").transform;
        point.SetParent(etage1.transform, false);
        point.localPosition = new Vector3(0f, 0.1f, -11.5f); // au fond du hall d'entrée (replacé par le générateur selon le cap)
        Champ(etage1, "pointDeDepart", point);
        var manager = Object.FindFirstObjectByType<LutinsManager>();
        if (manager != null) Champ(manager, "spawnPoint", point);

        var g = etage1.gameObject.AddComponent<GenerateurEtage>();
        Champ(g, "banque", banque);
        Champ(g, "etageSuivant", etage2);
        Champ(g, "coffre", coffre);
        // L'étage 1 avance vers +z ou +x (cap tiré par seed) : il est déplacé à x = -1000 et reste à x < 0,
        // loin de l'étage 2 (x = 80) ; il a 1 km de place dans les deux directions du cap.
        etage1.transform.position = new Vector3(-1000f, 0f, 0f);
        var so = new SerializedObject(g);
        so.FindProperty("limites").rectIntValue = new RectInt(-1000, -1000, 2000, 2000);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Prefabs ----------

    internal static GameObject PrefabCoffre()
    {
        var root = new GameObject("Coffre");
        var socle = Primitive(PrimitiveType.Cube, "Caisse", root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.6f, 0.7f), true);
        Teinte(socle, new Color(0.55f, 0.33f, 0.16f));
        var pivot = new GameObject("Couvercle").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0f, 0.6f, -0.35f); // charnière à l'arrière
        var couvercle = Primitive(PrimitiveType.Cube, "Planche", pivot, new Vector3(0f, 0.1f, 0.35f), new Vector3(1.05f, 0.2f, 0.75f));
        Teinte(couvercle, new Color(0.62f, 0.38f, 0.18f));
        var serrure = Primitive(PrimitiveType.Cube, "Serrure", pivot, new Vector3(0f, 0f, 0.74f), new Vector3(0.18f, 0.22f, 0.06f));
        Teinte(serrure, new Color(0.95f, 0.75f, 0.25f));

        var c = root.AddComponent<Coffre>();
        Champ(c, "couvercle", pivot);
        Champ(c, "table", Trouver<TableDeBonus>());
        Champ(c, "objetAuSol", AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/ObjetAuSol.prefab").GetComponent<ObjetAuSol>());
        return Sauver(root, "Coffre");
    }

    internal static GameObject PrefabBoss()
    {
        var root = new GameObject("Boss");
        var cc = root.AddComponent<CharacterController>();
        cc.height = 2.6f;
        cc.radius = 1.1f;
        cc.center = new Vector3(0f, 1.3f, 0f);
        cc.stepOffset = 0.3f;
        var visuel = new GameObject("Visuel").transform;
        visuel.SetParent(root.transform, false);
        var corps = Primitive(PrimitiveType.Sphere, "Corps", visuel, new Vector3(0f, 1.3f, 0f), new Vector3(2.2f, 2.4f, 2.2f));
        Teinte(corps, new Color(0.35f, 0.25f, 0.45f));
        var oeilG = Primitive(PrimitiveType.Sphere, "Oeil G", visuel, new Vector3(-0.4f, 1.8f, 0.95f), Vector3.one * 0.35f);
        var oeilD = Primitive(PrimitiveType.Sphere, "Oeil D", visuel, new Vector3(0.4f, 1.8f, 0.95f), Vector3.one * 0.35f);
        Teinte(oeilG, new Color(1f, 0.85f, 0.3f));
        Teinte(oeilD, new Color(1f, 0.85f, 0.3f));
        for (int i = 0; i < 3; i++) // couronne de pics
        {
            var pic = Primitive(PrimitiveType.Cube, "Pic " + i, visuel, new Vector3((i - 1) * 0.5f, 2.6f, 0f), new Vector3(0.25f, 0.5f, 0.25f));
            pic.transform.localRotation = Quaternion.Euler(0f, 45f, (i - 1) * -20f);
            Teinte(pic, new Color(0.2f, 0.15f, 0.25f));
        }

        var b = root.AddComponent<Boss>();
        Champ(b, "rendu", corps.GetComponent<Renderer>());
        Champ(b, "visuel", visuel);
        Champ(b, "projectile", AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/Projectile.prefab").GetComponent<Projectile>());
        Champ(b, "vieMax", 400f);
        Champ(b, "degats", 20f);
        Champ(b, "vitesse", 2.5f);
        Champ(b, "forceRecul", 0.5f);
        Champ(b, "dureeEtourdi", 0f);
        return Sauver(root, "Boss");
    }

    // ---------- Utilitaires ----------

    static GameObject Sauver(GameObject root, string nom)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dossier + "/" + nom + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    static T Trouver<T>() where T : Object
    {
        var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
    }

    static void AjouterAuxBuildSettings(string path)
    {
        var liste = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (liste.Exists(s => s.path == path)) return;
        liste.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = liste.ToArray();
    }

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

    static void Champ(Object cible, string champ, Object valeur)
    {
        var so = new SerializedObject(cible);
        var prop = so.FindProperty(champ);
        if (prop == null) { Debug.LogError($"Champ {champ} introuvable sur {cible}"); return; }
        prop.objectReferenceValue = valeur;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Champ(Object cible, string champ, float valeur)
    {
        var so = new SerializedObject(cible);
        var prop = so.FindProperty(champ);
        if (prop == null) { Debug.LogError($"Champ {champ} introuvable sur {cible}"); return; }
        prop.floatValue = valeur;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
