using UnityEditor;
using UnityEngine;

// Prefabs PROVISOIRES des 4 gobelins de l'étage 2 (primitives, shader Standard), en attendant les modèles :
//   - Gobelin_Epee     : petit gobelin à l'épée en fer oxydé (même combo que le lutin) ;
//   - Gobelin_Epines   : très gros gobelin en armure à épines (dégâts au contact, ruée) ;
//   - Gobelin_Paves    : très grand gobelin aux longs bras (lance des pavés, balaie de près) ;
//   - Gobelin_Fioles   : petit gobelin qui lance des fioles de poison qui explosent.
// Et leurs projectiles : Pave, FiolePoison.
// Un prefab qui existe déjà n'est JAMAIS écrasé : on peut remplacer les primitives par le vrai modèle
// (en gardant les références « rendu », « epee », « main », « bras »…) sans risque de le perdre.
// Pour repartir des primitives, supprimer le prefab puis relancer.
// Menu : Monde > Créer les ennemis de l'étage 2 (provisoires). Appelé aussi par SalleTestBuilder.
public static class Etage2Builder
{
    public const string Dossier = "Assets/Prefabs/Monde/Etage2";

    static readonly Color Peau = new Color(0.42f, 0.6f, 0.26f);
    static readonly Color PeauFoncee = new Color(0.3f, 0.45f, 0.2f);
    static readonly Color FerOxyde = new Color(0.55f, 0.3f, 0.15f);
    static readonly Color FerOxydeFonce = new Color(0.4f, 0.22f, 0.12f);
    static readonly Color Pierre = new Color(0.5f, 0.5f, 0.52f);
    static readonly Color Poison = new Color(0.45f, 0.85f, 0.25f);

    [MenuItem("Monde/Créer les ennemis de l'étage 2 (provisoires)")]
    public static void Menu()
    {
        Creer();
        AssetDatabase.SaveAssets();
        Debug.Log("Étage 2 : prefabs des gobelins prêts dans " + Dossier + " (les prefabs existants n'ont pas été touchés).");
    }

    // Les 4 gobelins, dans l'ordre : épée, épines, pavés, fioles (même ordre que les escouades de SalleTestBuilder).
    // Places : épées devant, gros à épines au milieu, lanceurs au fond de la salle.
    public static BestiaireEtage Creer()
    {
        Dossiers();
        var pave = Charger(Dossier + "/Pave.prefab", PrefabPave);
        var fiole = Charger(Dossier + "/FiolePoison.prefab", PrefabFiole);
        return new BestiaireEtage
        {
            types = new[]
            {
                Charger(Dossier + "/Gobelin_Epee.prefab", PrefabEpee),
                Charger(Dossier + "/Gobelin_Epines.prefab", PrefabEpines),
                Charger(Dossier + "/Gobelin_Paves.prefab", () => PrefabPaves(pave.GetComponent<ProjectileEnCloche>())),
                Charger(Dossier + "/Gobelin_Fioles.prefab", () => PrefabFioles(fiole.GetComponent<ProjectileEnCloche>())),
            },
            places = new[]
            {
                new[] { new Vector3(-2.5f, 0f, 1f), new Vector3(2.5f, 0f, 1f), new Vector3(0f, 0f, 1.8f) },
                new[] { new Vector3(0f, 0f, 3f), new Vector3(-3f, 0f, 2.5f) },
                new[] { new Vector3(4f, 0f, 4.5f), new Vector3(-4f, 0f, 4.5f) },
                new[] { new Vector3(-4.5f, 0f, 2.8f), new Vector3(4.5f, 0f, 2.8f), new Vector3(0f, 0f, 4.8f) },
            },
        };
    }

    public static GameObject Charger(string chemin, System.Func<GameObject> creer)
    {
        var existant = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        if (existant != null) return existant;
        var go = creer();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, chemin);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ---------- Projectiles ----------

    static GameObject PrefabPave()
    {
        var go = Primitive(PrimitiveType.Cube, "Pave", null, Vector3.zero, new Vector3(0.5f, 0.3f, 0.45f));
        Teinte(go, Pierre);
        var p = go.AddComponent<ProjectileEnCloche>();
        Champ(p, "rayonImpact", 1.1f);
        Champ(p, "hauteur", 2.8f);
        Champ(p, "tournoiement", 220f);
        Champ(p, "couleurMarqueur", new Color(0.75f, 0.2f, 0.12f));
        Champ(p, "couleurImpact", new Color(0.55f, 0.5f, 0.45f));
        Champ(p, "tremblement", 0.2f);
        return go;
    }

    static GameObject PrefabFiole()
    {
        var go = new GameObject("FiolePoison");
        var verre = Primitive(PrimitiveType.Sphere, "Verre", go.transform, Vector3.zero, Vector3.one * 0.26f);
        Teinte(verre, Poison);
        var bouchon = Primitive(PrimitiveType.Cylinder, "Bouchon", go.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.08f, 0.05f, 0.08f));
        Teinte(bouchon, new Color(0.45f, 0.3f, 0.2f));
        var p = go.AddComponent<ProjectileEnCloche>();
        Champ(p, "rayonImpact", 1.4f);
        Champ(p, "hauteur", 2.2f);
        Champ(p, "tournoiement", 600f);
        Champ(p, "couleurMarqueur", new Color(0.3f, 0.6f, 0.15f));
        Champ(p, "couleurImpact", Poison);
        Champ(p, "tremblement", 0f);
        Champ(p, "poisonParSeconde", 3f);
        Champ(p, "dureePoison", 4f);
        Champ(p, "poisonPeutTuer", false);
        return go;
    }

    // ---------- Gobelins ----------

    static GameObject Base(string nom, float hauteur, float rayon)
    {
        var root = new GameObject(nom);
        var cc = root.AddComponent<CharacterController>();
        cc.height = hauteur;
        cc.radius = rayon;
        cc.center = new Vector3(0f, hauteur * 0.5f, 0f);
        cc.stepOffset = Mathf.Min(0.3f, hauteur * 0.3f);
        return root;
    }

    // Tête de gobelin : sphère, deux oreilles pointues, un nez (montre où il regarde).
    static void Tete(Transform parent, Vector3 pos, float taille)
    {
        var tete = Primitive(PrimitiveType.Sphere, "Tete", parent, pos, Vector3.one * taille);
        Teinte(tete, Peau);
        for (int s = -1; s <= 1; s += 2)
        {
            var oreille = Primitive(PrimitiveType.Cube, s < 0 ? "OreilleG" : "OreilleD", parent,
                pos + new Vector3(s * taille * 0.6f, taille * 0.1f, 0f), new Vector3(taille * 0.5f, taille * 0.12f, taille * 0.2f));
            oreille.transform.localRotation = Quaternion.Euler(0f, 0f, s * -20f);
            Teinte(oreille, PeauFoncee);
        }
        var nez = Primitive(PrimitiveType.Cube, "Nez", parent, pos + new Vector3(0f, -taille * 0.05f, taille * 0.5f), Vector3.one * taille * 0.28f);
        Teinte(nez, PeauFoncee);
    }

    static GameObject PrefabEpee()
    {
        var root = Base("Gobelin_Epee", 1.0f, 0.3f);
        var corps = Primitive(PrimitiveType.Capsule, "Corps", root.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.5f, 0.42f, 0.5f));
        Teinte(corps, Peau);
        Tete(root.transform, new Vector3(0f, 0.92f, 0f), 0.38f);

        // Épée en fer oxydé : même montage que celle du lutin (pivot à droite, lame vers l'avant).
        var pivot = new GameObject("Epee").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0.28f, 0.5f, 0f);
        var lame = Primitive(PrimitiveType.Cube, "Lame", pivot, new Vector3(0f, 0f, 0.35f), new Vector3(0.06f, 0.06f, 0.55f));
        Teinte(lame, FerOxyde);
        var garde = Primitive(PrimitiveType.Cube, "Garde", pivot, new Vector3(0f, 0f, 0.07f), new Vector3(0.2f, 0.05f, 0.05f));
        Teinte(garde, FerOxydeFonce);

        var e = root.AddComponent<GobelinEpee>();
        Champ(e, "rendu", corps.GetComponent<Renderer>());
        Champ(e, "epee", pivot);
        Champ(e, "vieMax", 30f);
        Champ(e, "degats", 7f);
        Champ(e, "vitesse", 3.2f);
        Champ(e, "portee", 1.3f);
        Champ(e, "dureePreparation", 0.45f);
        Champ(e, "dureeRecuperation", 0.9f);
        Champ(e, "coupsParCombo", 3);
        Champ(e, "lenteur", 2.5f);
        Champ(e, "allonge", 0.8f);
        Champ(e, "rayonCoup", 0.7f);
        Champ(e, "multiplicateurDernierCoup", 1.5f);
        Champ(e, "elan", 3f);
        return root;
    }

    static GameObject PrefabEpines()
    {
        var root = Base("Gobelin_Epines", 1.8f, 0.75f);
        // L'armure couvre presque tout le corps : c'est elle qui clignote (annonce, coup reçu).
        var armure = Primitive(PrimitiveType.Capsule, "Corps", root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.45f, 0.85f, 1.45f));
        Teinte(armure, FerOxyde);
        Tete(root.transform, new Vector3(0f, 1.75f, 0.15f), 0.6f);

        // Épines : une couronne autour du ventre, une autre plus haut, et quelques-unes sur les épaules.
        int n = 0;
        for (int rang = 0; rang < 2; rang++)
        {
            float y = rang == 0 ? 0.75f : 1.2f;
            int nombre = rang == 0 ? 10 : 8;
            for (int i = 0; i < nombre; i++)
            {
                float a = (i + rang * 0.5f) * Mathf.PI * 2f / nombre;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Epine(root.transform, new Vector3(0f, y, 0f) + dir * 0.72f, Quaternion.LookRotation(dir), n++);
            }
        }
        for (int s = -1; s <= 1; s += 2)
            Epine(root.transform, new Vector3(s * 0.45f, 1.55f, -0.1f), Quaternion.LookRotation(new Vector3(s, 1.5f, 0f)), n++);

        var e = root.AddComponent<GobelinEpines>();
        Champ(e, "rendu", armure.GetComponent<Renderer>());
        Champ(e, "vieMax", 110f);
        Champ(e, "degats", 12f);
        Champ(e, "vitesse", 1.5f);
        Champ(e, "portee", 3.2f);
        Champ(e, "dureePreparation", 0.75f);
        Champ(e, "dureeRecuperation", 1.4f);
        Champ(e, "forceRecul", 1f);
        Champ(e, "dureeEtourdi", 0f);
        Champ(e, "degatsContact", 6f);
        Champ(e, "margeContact", 0.3f);
        Champ(e, "vitesseRuee", 9f);
        Champ(e, "dureeRuee", 0.45f);
        return root;
    }

    // Une épine : cube étiré et pointé vers l'extérieur (provisoire).
    static void Epine(Transform parent, Vector3 pos, Quaternion rotation, int i)
    {
        var epine = Primitive(PrimitiveType.Cube, "Epine " + i, parent, pos, new Vector3(0.1f, 0.1f, 0.35f));
        epine.transform.localRotation = rotation * Quaternion.Euler(0f, 0f, 45f);
        Teinte(epine, FerOxydeFonce);
    }

    static GameObject PrefabPaves(ProjectileEnCloche pave)
    {
        var root = Base("Gobelin_Paves", 2.6f, 0.45f);
        var corps = Primitive(PrimitiveType.Capsule, "Corps", root.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.65f, 1.15f, 0.55f));
        Teinte(corps, Peau);
        Tete(root.transform, new Vector3(0f, 2.45f, 0.1f), 0.42f);

        // Très longs bras qui pendent jusqu'au sol, accrochés aux épaules (pivots).
        Transform Bras(string nom, float cote)
        {
            var pivot = new GameObject(nom).transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(cote * 0.42f, 2.05f, 0f);
            var bras = Primitive(PrimitiveType.Cube, "Bras", pivot, new Vector3(0f, -0.9f, 0f), new Vector3(0.16f, 1.8f, 0.16f));
            Teinte(bras, PeauFoncee);
            var poing = Primitive(PrimitiveType.Sphere, "Poing", pivot, new Vector3(0f, -1.85f, 0f), Vector3.one * 0.3f);
            Teinte(poing, Peau);
            return pivot;
        }
        var gauche = Bras("BrasG", -1f);
        var droit = Bras("BrasD", 1f);

        var main = new GameObject("Main").transform;
        main.SetParent(droit, false);
        main.localPosition = new Vector3(0f, -1.95f, 0.15f);
        var paveEnMain = Primitive(PrimitiveType.Cube, "PaveEnMain", main, Vector3.zero, new Vector3(0.5f, 0.3f, 0.45f));
        Teinte(paveEnMain, Pierre);

        var e = root.AddComponent<GobelinPaves>();
        Champ(e, "rendu", corps.GetComponent<Renderer>());
        Champ(e, "pave", pave);
        Champ(e, "main", main);
        Champ(e, "paveEnMain", paveEnMain.transform);
        Champ(e, "brasGauche", gauche);
        Champ(e, "brasDroit", droit);
        Champ(e, "vieMax", 60f);
        Champ(e, "degats", 14f);
        Champ(e, "vitesse", 1.8f);
        Champ(e, "portee", 8f);
        Champ(e, "dureePreparation", 0.9f);
        Champ(e, "dureeRecuperation", 1.6f);
        Champ(e, "forceRecul", 3f);
        Champ(e, "dureeEtourdi", 0.15f);
        Champ(e, "porteeBras", 2.6f);
        Champ(e, "angleBalayage", 75f);
        Champ(e, "multiplicateurBalayage", 0.8f);
        return root;
    }

    static GameObject PrefabFioles(ProjectileEnCloche fiole)
    {
        var root = Base("Gobelin_Fioles", 1.0f, 0.3f);
        var corps = Primitive(PrimitiveType.Cylinder, "Corps", root.transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.5f, 0.4f, 0.5f));
        Teinte(corps, new Color(0.45f, 0.35f, 0.55f)); // tunique d'alchimiste
        Tete(root.transform, new Vector3(0f, 0.95f, 0f), 0.38f);
        // Sacoche de fioles en bandoulière, et une fiole dans la main.
        var sacoche = Primitive(PrimitiveType.Cube, "Sacoche", root.transform, new Vector3(-0.28f, 0.45f, -0.05f), new Vector3(0.15f, 0.25f, 0.3f));
        Teinte(sacoche, new Color(0.4f, 0.28f, 0.18f));
        var enMain = Primitive(PrimitiveType.Sphere, "FioleEnMain", root.transform, new Vector3(0.3f, 0.65f, 0.15f), Vector3.one * 0.18f);
        Teinte(enMain, Poison);

        var e = root.AddComponent<GobelinFioles>();
        Champ(e, "rendu", corps.GetComponent<Renderer>());
        Champ(e, "fiole", fiole);
        Champ(e, "vieMax", 22f);
        Champ(e, "degats", 4f);
        Champ(e, "vitesse", 2.4f);
        Champ(e, "portee", 6.5f);
        Champ(e, "distanceMin", 3.5f);
        Champ(e, "dureePreparation", 0.6f);
        Champ(e, "dureeRecuperation", 1.5f);
        return root;
    }

    // ---------- Utilitaires (mêmes conventions que SalleTestBuilder) ----------

    public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    public static void Teinte(GameObject go, Color couleur)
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

    public static void Champ(Object cible, string champ, object valeur)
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
            case Color c: prop.colorValue = c; break;
            case null: prop.objectReferenceValue = null; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Dossiers()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Monde")) AssetDatabase.CreateFolder("Assets/Prefabs", "Monde");
        if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Prefabs/Monde", "Etage2");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Monde")) AssetDatabase.CreateFolder("Assets/Materials", "Monde");
    }
}
