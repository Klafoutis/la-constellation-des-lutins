using UnityEditor;
using UnityEngine;

// Prefabs PROVISOIRES des 4 ennemis de l'étage 1 (primitives, shader Standard), en attendant les modèles :
//   - Elementaire_Feu        : flamme lumineuse qui court au sol (traînée de feu), brûle au contact ;
//   - Statue_Bouclier        : homme massif en armure, frappe le sol avec son bouclier (tank, dégâts de zone) ;
//   - Statue_DeuxEpees       : femme armée de deux épées, frappe le lutin à proximité ;
//   - Statue_LancePierre     : enfant qui tire des pierres au lance-pierre.
// Et le projectile : Caillou.
// Comme pour les étages 2 et 3, un prefab qui existe déjà n'est JAMAIS écrasé (on peut y mettre le vrai modèle
// en gardant les références « rendu », « bouclier », « epeeGauche »… ). Pour repartir des primitives,
// supprimer le prefab puis relancer.
// Menu : Monde > Créer les ennemis de l'étage 1 (provisoires). Appelé aussi par SalleTestBuilder.
public static class Etage1Builder
{
    public const string Dossier = "Assets/Prefabs/Monde/Etage1";

    static readonly Color Pierre = new Color(0.62f, 0.61f, 0.58f);
    static readonly Color PierreFoncee = new Color(0.45f, 0.44f, 0.42f);
    static readonly Color PierreClaire = new Color(0.75f, 0.74f, 0.7f);
    static readonly Color Mousse = new Color(0.4f, 0.5f, 0.3f);
    static readonly Color Feu = new Color(1f, 0.45f, 0.1f);
    static readonly Color CoeurFeu = new Color(1f, 0.85f, 0.4f);

    [MenuItem("Monde/Créer les ennemis de l'étage 1 (provisoires)")]
    public static void Menu()
    {
        Creer();
        AssetDatabase.SaveAssets();
        Debug.Log("Étage 1 : prefabs des ennemis prêts dans " + Dossier + " (les prefabs existants n'ont pas été touchés).");
    }

    // Les 4 ennemis, dans l'ordre : feu, bouclier, deux épées, lance-pierre (même ordre que les escouades de SalleTestBuilder).
    // Places : boules de feu devant, épéiste sur les côtés, bouclier au milieu, lance-pierres au fond.
    public static BestiaireEtage Creer()
    {
        Dossiers();
        var caillou = Etage2Builder.Charger(Dossier + "/Caillou.prefab", PrefabCaillou);
        return new BestiaireEtage
        {
            types = new[]
            {
                Etage2Builder.Charger(Dossier + "/Elementaire_Feu.prefab", PrefabFeu),
                Etage2Builder.Charger(Dossier + "/Statue_Bouclier.prefab", PrefabBouclier),
                Etage2Builder.Charger(Dossier + "/Statue_DeuxEpees.prefab", PrefabDeuxEpees),
                Etage2Builder.Charger(Dossier + "/Statue_LancePierre.prefab", () => PrefabLancePierre(caillou.GetComponent<Projectile>())),
            },
            places = new[]
            {
                new[] { new Vector3(-2f, 0f, 1f), new Vector3(2f, 0f, 1f), new Vector3(0f, 0f, 1.8f), new Vector3(-3.5f, 0f, 2.5f) },
                new[] { new Vector3(0f, 0f, 3f), new Vector3(-2.5f, 0f, 3.5f) },
                new[] { new Vector3(-3f, 0f, 2f), new Vector3(3f, 0f, 2f) },
                new[] { new Vector3(-4.5f, 0f, 4.5f), new Vector3(4.5f, 0f, 4.5f), new Vector3(0f, 0f, 5f) },
            },
        };
    }

    // ---------- Projectile ----------

    static GameObject PrefabCaillou()
    {
        var go = Etage2Builder.Primitive(PrimitiveType.Sphere, "Caillou", null, Vector3.zero, Vector3.one * 0.18f);
        Etage2Builder.Teinte(go, PierreFoncee);
        var p = go.AddComponent<Projectile>();
        Etage2Builder.Champ(p, "rayon", 0.12f);
        Etage2Builder.Champ(p, "dureeDeVie", 3f);
        return go;
    }

    // ---------- Ennemis ----------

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

    static GameObject PrefabFeu()
    {
        var root = Base("Elementaire_Feu", 0.8f, 0.3f);
        // Flamme posée au sol (pivot au pied, pour qu'elle se penche en courant) :
        // une base large et plate, un corps, une pointe, et un cœur plus clair, tous lumineux.
        var flamme = new GameObject("Flamme").transform;
        flamme.SetParent(root.transform, false);
        var feu = Etage2Builder.Primitive(PrimitiveType.Sphere, "Base", flamme, new Vector3(0f, 0.1f, 0f), new Vector3(0.65f, 0.22f, 0.65f));
        Lumineux(feu, Feu, 2f);
        var milieu = Etage2Builder.Primitive(PrimitiveType.Sphere, "Corps", flamme, new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.5f, 0.42f));
        Lumineux(milieu, Feu, 2f);
        var pointe = Etage2Builder.Primitive(PrimitiveType.Sphere, "Pointe", flamme, new Vector3(0f, 0.62f, -0.04f), new Vector3(0.2f, 0.38f, 0.2f));
        Lumineux(pointe, Feu, 2f);
        var coeur = Etage2Builder.Primitive(PrimitiveType.Sphere, "Coeur", flamme, new Vector3(0f, 0.25f, 0.06f), new Vector3(0.28f, 0.36f, 0.28f));
        Lumineux(coeur, CoeurFeu, 2.5f);
        foreach (var r in flamme.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var lumiere = new GameObject("Lumiere").AddComponent<Light>();
        lumiere.transform.SetParent(root.transform, false);
        lumiere.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        lumiere.type = LightType.Point;
        lumiere.color = new Color(1f, 0.6f, 0.25f);
        lumiere.range = 4.5f;
        lumiere.intensity = 2.5f;
        lumiere.shadows = LightShadows.None;

        var e = root.AddComponent<ElementaireFeu>();
        Etage2Builder.Champ(e, "rendu", feu.GetComponent<Renderer>());
        Etage2Builder.Champ(e, "flamme", flamme);
        Etage2Builder.Champ(e, "lumiere", lumiere);
        Etage2Builder.Champ(e, "vieMax", 15f);
        Etage2Builder.Champ(e, "degats", 6f);
        Etage2Builder.Champ(e, "vitesse", 4f);
        Etage2Builder.Champ(e, "portee", 0f);
        Etage2Builder.Champ(e, "forceRecul", 9f);
        Etage2Builder.Champ(e, "dureeEtourdi", 0.4f);
        Etage2Builder.Champ(e, "margeContact", 0.2f);
        Etage2Builder.Champ(e, "dureeEcart", 0.6f);
        Etage2Builder.Champ(e, "amplitudeOndulation", 0.6f);
        Etage2Builder.Champ(e, "frequenceOndulation", 1.2f);
        Etage2Builder.Champ(e, "inclinaisonMax", 30f);
        Etage2Builder.Champ(e, "intervalleTrainee", 0.08f);
        Etage2Builder.Champ(e, "dureeTrainee", 0.5f);
        Etage2Builder.Champ(e, "tailleTrainee", 0.3f);
        Etage2Builder.Champ(e, "vacillement", 0.3f);
        return root;
    }

    static GameObject PrefabBouclier()
    {
        var root = Base("Statue_Bouclier", 2.1f, 0.65f);
        // Homme massif en armure : jambes, large torse, épaulières, tête casquée.
        for (int s = -1; s <= 1; s += 2)
        {
            var jambe = Etage2Builder.Primitive(PrimitiveType.Cube, s < 0 ? "JambeG" : "JambeD", root.transform, new Vector3(s * 0.25f, 0.35f, 0f), new Vector3(0.35f, 0.7f, 0.4f));
            Etage2Builder.Teinte(jambe, PierreFoncee);
            var epauliere = Etage2Builder.Primitive(PrimitiveType.Sphere, s < 0 ? "EpauliereG" : "EpauliereD", root.transform, new Vector3(s * 0.62f, 1.55f, 0f), new Vector3(0.45f, 0.35f, 0.45f));
            Etage2Builder.Teinte(epauliere, PierreFoncee);
        }
        var torse = Etage2Builder.Primitive(PrimitiveType.Cube, "Corps", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(1.15f, 0.95f, 0.65f));
        Etage2Builder.Teinte(torse, Pierre);
        var tete = Etage2Builder.Primitive(PrimitiveType.Sphere, "Tete", root.transform, new Vector3(0f, 1.85f, 0f), Vector3.one * 0.45f);
        Etage2Builder.Teinte(tete, Pierre);
        var casque = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Casque", root.transform, new Vector3(0f, 1.95f, 0f), new Vector3(0.5f, 0.15f, 0.5f));
        Etage2Builder.Teinte(casque, PierreFoncee);
        var visiere = Etage2Builder.Primitive(PrimitiveType.Cube, "Visiere", root.transform, new Vector3(0f, 1.85f, 0.22f), new Vector3(0.3f, 0.06f, 0.06f));
        Etage2Builder.Teinte(visiere, new Color(0.15f, 0.15f, 0.15f));
        var mousse = Etage2Builder.Primitive(PrimitiveType.Sphere, "Mousse", root.transform, new Vector3(-0.4f, 0.85f, 0.3f), new Vector3(0.3f, 0.2f, 0.1f));
        Etage2Builder.Teinte(mousse, Mousse);

        // Bouclier et avant-bras sur un même pivot (à hauteur des épaules) : tout se lève et s'abat ensemble.
        var pivot = new GameObject("Bouclier").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0f, 1.35f, 0.3f);
        for (int s = -1; s <= 1; s += 2)
        {
            var bras = Etage2Builder.Primitive(PrimitiveType.Cube, s < 0 ? "BrasG" : "BrasD", pivot, new Vector3(s * 0.45f, -0.1f, 0.15f), new Vector3(0.22f, 0.22f, 0.5f));
            Etage2Builder.Teinte(bras, Pierre);
        }
        var plaque = Etage2Builder.Primitive(PrimitiveType.Cube, "Plaque", pivot, new Vector3(0f, -0.15f, 0.45f), new Vector3(1.1f, 1.35f, 0.14f));
        Etage2Builder.Teinte(plaque, PierreClaire);
        var umbo = Etage2Builder.Primitive(PrimitiveType.Sphere, "Umbo", pivot, new Vector3(0f, -0.1f, 0.52f), new Vector3(0.35f, 0.35f, 0.15f));
        Etage2Builder.Teinte(umbo, PierreFoncee);

        var e = root.AddComponent<StatueBouclier>();
        Etage2Builder.Champ(e, "rendu", torse.GetComponent<Renderer>());
        Etage2Builder.Champ(e, "bouclier", pivot);
        Etage2Builder.Champ(e, "vieMax", 90f);
        Etage2Builder.Champ(e, "degats", 12f);
        Etage2Builder.Champ(e, "vitesse", 1.3f);
        Etage2Builder.Champ(e, "portee", 2.2f);
        Etage2Builder.Champ(e, "dureePreparation", 1f);
        Etage2Builder.Champ(e, "dureeRecuperation", 1.8f);
        Etage2Builder.Champ(e, "forceRecul", 0.5f);
        Etage2Builder.Champ(e, "dureeEtourdi", 0f);
        Etage2Builder.Champ(e, "angleLeve", 120f);
        Etage2Builder.Champ(e, "angleAbattu", 35f);
        Etage2Builder.Champ(e, "distanceImpact", 1.1f);
        Etage2Builder.Champ(e, "rayonOnde", 2.8f);
        Etage2Builder.Champ(e, "dureeOnde", 0.3f);
        return root;
    }

    static GameObject PrefabDeuxEpees()
    {
        var root = Base("Statue_DeuxEpees", 1.7f, 0.35f);
        // Femme élancée : robe, buste, tête et chignon.
        var robe = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Robe", root.transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.6f, 0.4f, 0.6f));
        Etage2Builder.Teinte(robe, PierreFoncee);
        var buste = Etage2Builder.Primitive(PrimitiveType.Capsule, "Corps", root.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.45f, 0.4f, 0.35f));
        Etage2Builder.Teinte(buste, Pierre);
        var tete = Etage2Builder.Primitive(PrimitiveType.Sphere, "Tete", root.transform, new Vector3(0f, 1.55f, 0f), Vector3.one * 0.32f);
        Etage2Builder.Teinte(tete, Pierre);
        var chignon = Etage2Builder.Primitive(PrimitiveType.Sphere, "Chignon", root.transform, new Vector3(0f, 1.62f, -0.16f), Vector3.one * 0.18f);
        Etage2Builder.Teinte(chignon, PierreFoncee);
        var nez = Etage2Builder.Primitive(PrimitiveType.Cube, "Nez", root.transform, new Vector3(0f, 1.53f, 0.16f), Vector3.one * 0.06f);
        Etage2Builder.Teinte(nez, Pierre);

        // Deux épées : pivot à chaque main, lame vers l'avant.
        Transform Epee(string nom, float cote)
        {
            var pivot = new GameObject(nom).transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(cote * 0.32f, 0.95f, 0.1f);
            pivot.localRotation = Quaternion.Euler(20f, cote * 15f, 0f); // repos : pointe vers l'avant et le sol
            var lame = Etage2Builder.Primitive(PrimitiveType.Cube, "Lame", pivot, new Vector3(0f, 0f, 0.42f), new Vector3(0.05f, 0.05f, 0.7f));
            Etage2Builder.Teinte(lame, PierreClaire);
            var garde = Etage2Builder.Primitive(PrimitiveType.Cube, "Garde", pivot, new Vector3(0f, 0f, 0.06f), new Vector3(0.18f, 0.05f, 0.05f));
            Etage2Builder.Teinte(garde, PierreFoncee);
            return pivot;
        }
        var gauche = Epee("EpeeG", -1f);
        var droite = Epee("EpeeD", 1f);

        var e = root.AddComponent<StatueDeuxEpees>();
        Etage2Builder.Champ(e, "rendu", buste.GetComponent<Renderer>());
        Etage2Builder.Champ(e, "epeeGauche", gauche);
        Etage2Builder.Champ(e, "epeeDroite", droite);
        Etage2Builder.Champ(e, "vieMax", 45f);
        Etage2Builder.Champ(e, "degats", 8f);
        Etage2Builder.Champ(e, "vitesse", 3f);
        Etage2Builder.Champ(e, "portee", 1.4f);
        Etage2Builder.Champ(e, "dureePreparation", 0.5f);
        Etage2Builder.Champ(e, "dureeRecuperation", 1f);
        Etage2Builder.Champ(e, "forceRecul", 4f);
        Etage2Builder.Champ(e, "dureeEtourdi", 0.2f);
        Etage2Builder.Champ(e, "coupsParCombo", 2);
        Etage2Builder.Champ(e, "dureeCoup", 0.18f);
        Etage2Builder.Champ(e, "pauseEntreCoups", 0.2f);
        Etage2Builder.Champ(e, "allonge", 0.9f);
        Etage2Builder.Champ(e, "rayonCoup", 0.85f);
        Etage2Builder.Champ(e, "elan", 2.5f);
        return root;
    }

    static GameObject PrefabLancePierre(Projectile caillou)
    {
        var root = Base("Statue_LancePierre", 1f, 0.28f);
        // Enfant : petit corps, grosse tête, et le lance-pierre tenu devant lui.
        var corps = Etage2Builder.Primitive(PrimitiveType.Capsule, "Corps", root.transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.45f, 0.4f, 0.45f));
        Etage2Builder.Teinte(corps, Pierre);
        var tete = Etage2Builder.Primitive(PrimitiveType.Sphere, "Tete", root.transform, new Vector3(0f, 0.9f, 0f), Vector3.one * 0.38f);
        Etage2Builder.Teinte(tete, Pierre);
        var nez = Etage2Builder.Primitive(PrimitiveType.Cube, "Nez", root.transform, new Vector3(0f, 0.88f, 0.19f), Vector3.one * 0.06f);
        Etage2Builder.Teinte(nez, Pierre);

        var lancePierre = new GameObject("LancePierre").transform;
        lancePierre.SetParent(root.transform, false);
        lancePierre.localPosition = new Vector3(0.05f, 0.6f, 0.35f);
        var manche = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Manche", lancePierre, new Vector3(0f, -0.1f, 0f), new Vector3(0.05f, 0.1f, 0.05f));
        Etage2Builder.Teinte(manche, PierreFoncee);
        for (int s = -1; s <= 1; s += 2)
        {
            var branche = Etage2Builder.Primitive(PrimitiveType.Cylinder, s < 0 ? "BrancheG" : "BrancheD", lancePierre, new Vector3(s * 0.06f, 0.08f, 0f), new Vector3(0.04f, 0.1f, 0.04f));
            branche.transform.localRotation = Quaternion.Euler(0f, 0f, s * -25f);
            Etage2Builder.Teinte(branche, PierreFoncee);
        }
        var poche = new GameObject("Poche").transform;
        poche.SetParent(lancePierre, false);
        poche.localPosition = new Vector3(0f, 0.14f, -0.05f);
        var enPoche = Etage2Builder.Primitive(PrimitiveType.Sphere, "CaillouEnPoche", poche, Vector3.zero, Vector3.one * 0.12f);
        Etage2Builder.Teinte(enPoche, PierreFoncee);

        var e = root.AddComponent<StatueLancePierre>();
        Etage2Builder.Champ(e, "rendu", corps.GetComponent<Renderer>());
        Etage2Builder.Champ(e, "caillou", caillou);
        Etage2Builder.Champ(e, "poche", poche);
        Etage2Builder.Champ(e, "caillouEnPoche", enPoche);
        Etage2Builder.Champ(e, "vieMax", 20f);
        Etage2Builder.Champ(e, "degats", 6f);
        Etage2Builder.Champ(e, "vitesse", 2.6f);
        Etage2Builder.Champ(e, "portee", 7f);
        Etage2Builder.Champ(e, "distanceMin", 3.5f);
        Etage2Builder.Champ(e, "dureePreparation", 0.65f);
        Etage2Builder.Champ(e, "dureeRecuperation", 1.3f);
        Etage2Builder.Champ(e, "tension", 0.35f);
        Etage2Builder.Champ(e, "vitesseCaillou", 11f);
        Etage2Builder.Champ(e, "anticipation", 0.3f);
        return root;
    }

    // Matériau lumineux (émission) pour le feu : il brille même dans une salle sombre.
    public static void Lumineux(GameObject go, Color couleur, float intensite)
    {
        string path = "Assets/Materials/Monde/Provisoire_Lumineux_" + ColorUtility.ToHtmlStringRGB(couleur) + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard")) { color = couleur };
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", couleur * intensite);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(mat, path);
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void Dossiers()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Monde")) AssetDatabase.CreateFolder("Assets/Prefabs", "Monde");
        if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Prefabs/Monde", "Etage1");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Monde")) AssetDatabase.CreateFolder("Assets/Materials", "Monde");
    }
}
