using UnityEditor;
using UnityEngine;

// Prefabs PROVISOIRES des 4 lutins steampunk de l'étage 3 (primitives, shader Standard), en attendant les modèles :
//   - Lutin_Electrique : dispositif électrique dans le dos, blesse au contact et libère une décharge ;
//   - Lutin_Fusil      : fusil steampunk, tire des rafales en cadence ;
//   - Lutin_Canon      : canon disproportionné, tire rarement un boulet très rapide ;
//   - Lutin_Grenades   : lance des grenades électriques (mèche, puis grande explosion).
// Et leurs projectiles : Balle, Boulet, GrenadeElectrique.
// Comme pour l'étage 2, un prefab qui existe déjà n'est JAMAIS écrasé (on peut y mettre le vrai modèle).
// Menu : Monde > Créer les ennemis de l'étage 3 (provisoires). Appelé aussi par SalleTestBuilder.
public static class Etage3Builder
{
    public const string Dossier = "Assets/Prefabs/Monde/Etage3";

    static readonly Color Tunique = new Color(0.3f, 0.32f, 0.45f);
    static readonly Color Peau = new Color(0.95f, 0.78f, 0.62f);
    static readonly Color Bonnet = new Color(0.25f, 0.2f, 0.2f);
    static readonly Color Laiton = new Color(0.78f, 0.6f, 0.25f);
    static readonly Color Cuivre = new Color(0.7f, 0.38f, 0.2f);
    static readonly Color Acier = new Color(0.3f, 0.3f, 0.33f);
    static readonly Color Electrique = new Color(0.45f, 0.85f, 1f);

    [MenuItem("Monde/Créer les ennemis de l'étage 3 (provisoires)")]
    public static void Menu()
    {
        Creer();
        AssetDatabase.SaveAssets();
        Debug.Log("Étage 3 : prefabs des lutins prêts dans " + Dossier + " (les prefabs existants n'ont pas été touchés).");
    }

    // Les 4 lutins, dans l'ordre : électrique, fusil, canon, grenades (même ordre que les escouades de SalleTestBuilder).
    // Places : électriques devant, tireurs sur les côtés, canon et grenades au fond.
    public static BestiaireEtage Creer()
    {
        Dossiers();
        var balle = Etage2Builder.Charger(Dossier + "/Balle.prefab", PrefabBalle);
        var boulet = Etage2Builder.Charger(Dossier + "/Boulet.prefab", PrefabBoulet);
        var grenade = Etage2Builder.Charger(Dossier + "/GrenadeElectrique.prefab", PrefabGrenade);
        return new BestiaireEtage
        {
            types = new[]
            {
                Etage2Builder.Charger(Dossier + "/Lutin_Electrique.prefab", PrefabElectrique),
                Etage2Builder.Charger(Dossier + "/Lutin_Fusil.prefab", () => PrefabFusil(balle.GetComponent<Projectile>())),
                Etage2Builder.Charger(Dossier + "/Lutin_Canon.prefab", () => PrefabCanon(boulet.GetComponent<Projectile>())),
                Etage2Builder.Charger(Dossier + "/Lutin_Grenades.prefab", () => PrefabGrenades(grenade.GetComponent<ProjectileEnCloche>())),
            },
            places = new[]
            {
                new[] { new Vector3(-2.5f, 0f, 1.5f), new Vector3(2.5f, 0f, 1.5f), new Vector3(0f, 0f, 2.5f) },
                new[] { new Vector3(-4.5f, 0f, 3f), new Vector3(4.5f, 0f, 3f) },
                new[] { new Vector3(0f, 0f, 4.8f), new Vector3(-4f, 0f, 4.8f) },
                new[] { new Vector3(4f, 0f, 4.8f), new Vector3(-4f, 0f, 4.2f), new Vector3(0f, 0f, 4.5f) },
            },
        };
    }

    // ---------- Projectiles ----------

    static GameObject PrefabBalle()
    {
        var go = Etage2Builder.Primitive(PrimitiveType.Sphere, "Balle", null, Vector3.zero, Vector3.one * 0.18f);
        Etage2Builder.Teinte(go, Laiton);
        var p = go.AddComponent<Projectile>();
        Etage2Builder.Champ(p, "rayon", 0.12f);
        Etage2Builder.Champ(p, "dureeDeVie", 3f);
        return go;
    }

    static GameObject PrefabBoulet()
    {
        var go = Etage2Builder.Primitive(PrimitiveType.Sphere, "Boulet", null, Vector3.zero, Vector3.one * 0.55f);
        Etage2Builder.Teinte(go, new Color(0.15f, 0.15f, 0.17f));
        var p = go.AddComponent<Projectile>();
        Etage2Builder.Champ(p, "rayon", 0.3f);
        Etage2Builder.Champ(p, "dureeDeVie", 2f);
        return go;
    }

    static GameObject PrefabGrenade()
    {
        var go = new GameObject("GrenadeElectrique");
        var corps = Etage2Builder.Primitive(PrimitiveType.Sphere, "Corps", go.transform, Vector3.zero, Vector3.one * 0.3f);
        Etage2Builder.Teinte(corps, Cuivre);
        var bobine = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Bobine", go.transform, Vector3.zero, new Vector3(0.34f, 0.05f, 0.34f));
        Etage2Builder.Teinte(bobine, Electrique);
        var p = go.AddComponent<ProjectileEnCloche>();
        Etage2Builder.Champ(p, "rayonImpact", 2f);
        Etage2Builder.Champ(p, "hauteur", 2.4f);
        Etage2Builder.Champ(p, "tournoiement", 400f);
        Etage2Builder.Champ(p, "couleurMarqueur", new Color(0.25f, 0.55f, 0.8f));
        Etage2Builder.Champ(p, "couleurImpact", Electrique);
        Etage2Builder.Champ(p, "tremblement", 0.25f);
        Etage2Builder.Champ(p, "meche", 0.9f);
        return go;
    }

    // ---------- Lutins ----------

    // Lutin ennemi : corps (tunique), tête, bonnet pointu, nez (montre où il regarde).
    static GameObject Base(string nom, out Renderer rendu)
    {
        var root = new GameObject(nom);
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.2f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.6f, 0f);
        cc.stepOffset = 0.3f;
        var corps = Etage2Builder.Primitive(PrimitiveType.Capsule, "Corps", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.5f, 0.6f));
        Etage2Builder.Teinte(corps, Tunique);
        var tete = Etage2Builder.Primitive(PrimitiveType.Sphere, "Tete", root.transform, new Vector3(0f, 1.08f, 0f), Vector3.one * 0.42f);
        Etage2Builder.Teinte(tete, Peau);
        var bonnet = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Bonnet", root.transform, new Vector3(0f, 1.42f, -0.05f), new Vector3(0.3f, 0.22f, 0.3f));
        bonnet.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
        Etage2Builder.Teinte(bonnet, Bonnet);
        var lunettes = Etage2Builder.Primitive(PrimitiveType.Cube, "Lunettes", root.transform, new Vector3(0f, 1.12f, 0.19f), new Vector3(0.36f, 0.09f, 0.06f));
        Etage2Builder.Teinte(lunettes, Laiton);
        var nez = Etage2Builder.Primitive(PrimitiveType.Sphere, "Nez", root.transform, new Vector3(0f, 1.02f, 0.22f), Vector3.one * 0.1f);
        Etage2Builder.Teinte(nez, new Color(0.9f, 0.55f, 0.45f));
        rendu = corps.GetComponent<Renderer>();
        return root;
    }

    static GameObject PrefabElectrique()
    {
        var root = Base("Lutin_Electrique", out var rendu);
        // Dispositif dans le dos : boîtier en cuivre, bobine électrique, deux tiges.
        var boitier = Etage2Builder.Primitive(PrimitiveType.Cube, "Dispositif", root.transform, new Vector3(0f, 0.65f, -0.35f), new Vector3(0.4f, 0.5f, 0.22f));
        Etage2Builder.Teinte(boitier, Cuivre);
        var bobine = Etage2Builder.Primitive(PrimitiveType.Sphere, "Bobine", root.transform, new Vector3(0f, 1.05f, -0.4f), Vector3.one * 0.25f);
        Etage2Builder.Teinte(bobine, Electrique);
        for (int s = -1; s <= 1; s += 2)
        {
            var tige = Etage2Builder.Primitive(PrimitiveType.Cylinder, s < 0 ? "TigeG" : "TigeD", root.transform, new Vector3(s * 0.14f, 1.05f, -0.38f), new Vector3(0.05f, 0.2f, 0.05f));
            Etage2Builder.Teinte(tige, Laiton);
        }

        var e = root.AddComponent<LutinElectrique>();
        Etage2Builder.Champ(e, "rendu", rendu);
        Etage2Builder.Champ(e, "bobine", bobine.transform);
        Etage2Builder.Champ(e, "vieMax", 45f);
        Etage2Builder.Champ(e, "degats", 10f);
        Etage2Builder.Champ(e, "vitesse", 3f);
        Etage2Builder.Champ(e, "portee", 1.4f);
        Etage2Builder.Champ(e, "dureePreparation", 0.7f);
        Etage2Builder.Champ(e, "dureeRecuperation", 1.2f);
        Etage2Builder.Champ(e, "degatsContact", 5f);
        Etage2Builder.Champ(e, "margeContact", 0.25f);
        Etage2Builder.Champ(e, "rayonDecharge", 1.8f);
        Etage2Builder.Champ(e, "dureeDecharge", 0.4f);
        return root;
    }

    static GameObject PrefabFusil(Projectile balle)
    {
        var root = Base("Lutin_Fusil", out var rendu);
        // Fusil steampunk : long canon d'acier, crosse en laiton, réservoir en cuivre.
        var fusil = new GameObject("Fusil").transform;
        fusil.SetParent(root.transform, false);
        fusil.localPosition = new Vector3(0.25f, 0.65f, 0.2f);
        var canon = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Canon", fusil, new Vector3(0f, 0f, 0.3f), new Vector3(0.08f, 0.35f, 0.08f));
        canon.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Etage2Builder.Teinte(canon, Acier);
        var crosse = Etage2Builder.Primitive(PrimitiveType.Cube, "Crosse", fusil, new Vector3(0f, -0.03f, -0.1f), new Vector3(0.1f, 0.14f, 0.3f));
        Etage2Builder.Teinte(crosse, Laiton);
        var reservoir = Etage2Builder.Primitive(PrimitiveType.Sphere, "Reservoir", fusil, new Vector3(0f, 0.08f, 0.08f), Vector3.one * 0.14f);
        Etage2Builder.Teinte(reservoir, Cuivre);
        var bouche = new GameObject("Bouche").transform;
        bouche.SetParent(fusil, false);
        bouche.localPosition = new Vector3(0f, 0f, 0.7f);

        var e = root.AddComponent<LutinFusil>();
        Etage2Builder.Champ(e, "rendu", rendu);
        Etage2Builder.Champ(e, "balle", balle);
        Etage2Builder.Champ(e, "bouche", bouche);
        Etage2Builder.Champ(e, "vieMax", 35f);
        Etage2Builder.Champ(e, "degats", 4f);
        Etage2Builder.Champ(e, "vitesse", 2.2f);
        Etage2Builder.Champ(e, "portee", 7.5f);
        Etage2Builder.Champ(e, "distanceMin", 3.5f);
        Etage2Builder.Champ(e, "dureePreparation", 0.6f);
        Etage2Builder.Champ(e, "dureeRecuperation", 1.6f);
        Etage2Builder.Champ(e, "tirsParRafale", 5);
        Etage2Builder.Champ(e, "cadence", 0.22f);
        Etage2Builder.Champ(e, "vitesseBalle", 10f);
        Etage2Builder.Champ(e, "suiviPendantRafale", 70f);
        Etage2Builder.Champ(e, "dispersion", 3f);
        return root;
    }

    static GameObject PrefabCanon(Projectile boulet)
    {
        var root = Base("Lutin_Canon", out var rendu);
        // Canon disproportionné : plus long et plus large que le lutin, porté sur l'épaule.
        var arme = new GameObject("Canon").transform;
        arme.SetParent(root.transform, false);
        arme.localPosition = new Vector3(0.3f, 0.85f, 0.1f);
        var tube = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Tube", arme, new Vector3(0f, 0f, 0.35f), new Vector3(0.42f, 0.85f, 0.42f));
        tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Etage2Builder.Teinte(tube, Acier);
        var bague = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Bague", arme, new Vector3(0f, 0f, 1.1f), new Vector3(0.52f, 0.06f, 0.52f));
        bague.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Etage2Builder.Teinte(bague, Laiton);
        var culasse = Etage2Builder.Primitive(PrimitiveType.Sphere, "Culasse", arme, new Vector3(0f, 0f, -0.5f), Vector3.one * 0.48f);
        Etage2Builder.Teinte(culasse, Cuivre);
        var bouche = new GameObject("Bouche").transform;
        bouche.SetParent(arme, false);
        bouche.localPosition = new Vector3(0f, 0f, 1.3f);

        var e = root.AddComponent<LutinCanon>();
        Etage2Builder.Champ(e, "rendu", rendu);
        Etage2Builder.Champ(e, "boulet", boulet);
        Etage2Builder.Champ(e, "bouche", bouche);
        Etage2Builder.Champ(e, "vieMax", 40f);
        Etage2Builder.Champ(e, "degats", 16f);
        Etage2Builder.Champ(e, "vitesse", 1.6f);
        Etage2Builder.Champ(e, "portee", 10f);
        Etage2Builder.Champ(e, "distanceMin", 4f);
        Etage2Builder.Champ(e, "dureePreparation", 1.4f);
        Etage2Builder.Champ(e, "dureeRecuperation", 2.4f);
        Etage2Builder.Champ(e, "vitesseBoulet", 22f);
        Etage2Builder.Champ(e, "visee", 0.35f);
        Etage2Builder.Champ(e, "reculTir", 6f);
        return root;
    }

    static GameObject PrefabGrenades(ProjectileEnCloche grenade)
    {
        var root = Base("Lutin_Grenades", out var rendu);
        // Ceinture de grenades et une grenade dans la main.
        var ceinture = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Ceinture", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.64f, 0.05f, 0.64f));
        Etage2Builder.Teinte(ceinture, new Color(0.35f, 0.25f, 0.15f));
        for (int i = 0; i < 3; i++)
        {
            float a = (i - 1) * 0.6f + Mathf.PI;
            var g = Etage2Builder.Primitive(PrimitiveType.Sphere, "Grenade " + i, root.transform, new Vector3(Mathf.Sin(a) * 0.32f, 0.45f, Mathf.Cos(a) * 0.32f), Vector3.one * 0.14f);
            Etage2Builder.Teinte(g, Cuivre);
        }
        var enMain = Etage2Builder.Primitive(PrimitiveType.Sphere, "GrenadeEnMain", root.transform, new Vector3(0.32f, 0.75f, 0.15f), Vector3.one * 0.18f);
        Etage2Builder.Teinte(enMain, Electrique);

        var e = root.AddComponent<LutinGrenades>();
        Etage2Builder.Champ(e, "rendu", rendu);
        Etage2Builder.Champ(e, "fiole", grenade); // le champ s'appelle « fiole » (comportement repris du gobelin aux fioles)
        Etage2Builder.Champ(e, "vieMax", 30f);
        Etage2Builder.Champ(e, "degats", 12f);
        Etage2Builder.Champ(e, "vitesse", 2.2f);
        Etage2Builder.Champ(e, "portee", 7f);
        Etage2Builder.Champ(e, "distanceMin", 4f);
        Etage2Builder.Champ(e, "dureePreparation", 0.7f);
        Etage2Builder.Champ(e, "dureeRecuperation", 2f);
        Etage2Builder.Champ(e, "anticipation", 0.2f);
        return root;
    }

    static void Dossiers()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Monde")) AssetDatabase.CreateFolder("Assets/Prefabs", "Monde");
        if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Prefabs/Monde", "Etage3");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Monde")) AssetDatabase.CreateFolder("Assets/Materials", "Monde");
    }
}
