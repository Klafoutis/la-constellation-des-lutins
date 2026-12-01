using UnityEditor;
using UnityEngine;

// Prefabs PROVISOIRES des 4 ennemis de l'étage 4 (primitives, shader Standard), en attendant les modèles :
//   - Mage_Grimoire  : petit mage capuchonné (bleu), sorts de feu, de glace ou astraux ;
//   - Soldat_Lance   : grand soldat divin à la lance, attaque circulaire, tank ;
//   - Mage_Baguette  : petit mage (violet), zone astrale au sol qui ralentit et inflige un DoT ;
//   - Mage_Baton     : petit mage (vert), 5 projectiles en éventail comme un fusil à pompe.
// Et leurs projectiles : Sort_Feu, Sort_Glace, Sort_Astral, Eclat_Baton.
// Comme pour les autres étages, un prefab qui existe déjà n'est JAMAIS écrasé (on peut y mettre le vrai modèle
// en gardant les références « rendu », « orbe », « lance », « baguette »…). Pour repartir des primitives,
// supprimer le prefab puis relancer.
// Menu : Monde > Créer les ennemis de l'étage 4 (provisoires). Appelé aussi par SalleTestBuilder.
public static class Etage4Builder
{
    public const string Dossier = "Assets/Prefabs/Monde/Etage4";

    static readonly Color RobeGrimoire = new Color(0.22f, 0.3f, 0.7f);
    static readonly Color RobeBaguette = new Color(0.5f, 0.25f, 0.7f);
    static readonly Color RobeBaton = new Color(0.15f, 0.55f, 0.4f);
    static readonly Color Ombre = new Color(0.08f, 0.08f, 0.1f);
    static readonly Color Bois = new Color(0.4f, 0.26f, 0.15f);
    static readonly Color ArmureDivine = new Color(0.92f, 0.9f, 0.82f);
    static readonly Color Or = new Color(0.9f, 0.75f, 0.3f);
    static readonly Color Cape = new Color(0.75f, 0.82f, 0.95f);
    static readonly Color Feu = new Color(1f, 0.5f, 0.12f);
    static readonly Color Glace = new Color(0.5f, 0.85f, 1f);
    static readonly Color Astral = new Color(0.7f, 0.4f, 1f);
    static readonly Color VertMagique = new Color(0.35f, 1f, 0.6f);

    [MenuItem("Monde/Créer les ennemis de l'étage 4 (provisoires)")]
    public static void Menu()
    {
        Creer();
        AssetDatabase.SaveAssets();
        Debug.Log("Étage 4 : prefabs des ennemis prêts dans " + Dossier + " (les prefabs existants n'ont pas été touchés).");
    }

    // Les 4 ennemis, dans l'ordre : grimoire, lance, baguette, bâton (même ordre que les escouades de SalleTestBuilder).
    // Places : mages au grimoire au fond, soldat au milieu, baguettes sur les côtés, bâtons devant.
    public static BestiaireEtage Creer()
    {
        Dossiers();
        var feu = Etage2Builder.Charger(Dossier + "/Sort_Feu.prefab", () => PrefabSort("Sort_Feu", Feu, EffetMagique.Element.Feu, 1f));
        var glace = Etage2Builder.Charger(Dossier + "/Sort_Glace.prefab", () => PrefabSort("Sort_Glace", Glace, EffetMagique.Element.Glace, 1f));
        var astral = Etage2Builder.Charger(Dossier + "/Sort_Astral.prefab", () => PrefabSort("Sort_Astral", Astral, EffetMagique.Element.Astral, 1.5f));
        var eclat = Etage2Builder.Charger(Dossier + "/Eclat_Baton.prefab", PrefabEclat);
        var sorts = new[] { feu.GetComponent<Projectile>(), glace.GetComponent<Projectile>(), astral.GetComponent<Projectile>() };
        return new BestiaireEtage
        {
            types = new[]
            {
                Etage2Builder.Charger(Dossier + "/Mage_Grimoire.prefab", () => PrefabGrimoire(sorts)),
                Etage2Builder.Charger(Dossier + "/Soldat_Lance.prefab", PrefabSoldat),
                Etage2Builder.Charger(Dossier + "/Mage_Baguette.prefab", PrefabBaguette),
                Etage2Builder.Charger(Dossier + "/Mage_Baton.prefab", () => PrefabBaton(eclat.GetComponent<Projectile>())),
            },
            places = new[]
            {
                new[] { new Vector3(-4.5f, 0f, 4.5f), new Vector3(4.5f, 0f, 4.5f), new Vector3(0f, 0f, 5f) },
                new[] { new Vector3(0f, 0f, 2.5f), new Vector3(-2.5f, 0f, 3f) },
                new[] { new Vector3(-4f, 0f, 3f), new Vector3(4f, 0f, 3f) },
                new[] { new Vector3(-2.5f, 0f, 1.5f), new Vector3(2.5f, 0f, 1.5f) },
            },
        };
    }

    // ---------- Projectiles ----------

    static GameObject PrefabSort(string nom, Color couleur, EffetMagique.Element element, float multiplicateur)
    {
        var go = Etage2Builder.Primitive(PrimitiveType.Sphere, nom, null, Vector3.zero, Vector3.one * 0.3f);
        Etage1Builder.Lumineux(go, couleur, 2f);
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var p = go.AddComponent<Projectile>();
        Etage2Builder.Champ(p, "rayon", 0.2f);
        Etage2Builder.Champ(p, "dureeDeVie", 3f);
        var e = go.AddComponent<EffetMagique>();
        Etage2Builder.Champ(e, "element", (int)element);
        Etage2Builder.Champ(e, "multiplicateurDegats", multiplicateur);
        Etage2Builder.Champ(e, "brulureParSeconde", 3f);
        Etage2Builder.Champ(e, "dureeBrulure", 3f);
        Etage2Builder.Champ(e, "ralentissement", 0.5f);
        Etage2Builder.Champ(e, "dureeRalenti", 2f);
        return go;
    }

    static GameObject PrefabEclat()
    {
        var go = Etage2Builder.Primitive(PrimitiveType.Sphere, "Eclat_Baton", null, Vector3.zero, Vector3.one * 0.2f);
        Etage1Builder.Lumineux(go, VertMagique, 2f);
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var p = go.AddComponent<Projectile>();
        Etage2Builder.Champ(p, "rayon", 0.14f);
        Etage2Builder.Champ(p, "dureeDeVie", 1.1f); // portée courte, comme un fusil à pompe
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

    static Color Fonce(Color c) => new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f);

    // Petit mage : robe évasée, buste, capuchon, visage dans l'ombre et deux yeux lumineux. Renvoie le rendu du buste.
    static GameObject Mage(string nom, Color robe, Color yeux, out Renderer rendu)
    {
        var root = Base(nom, 1.1f, 0.3f);
        var bas = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Robe", root.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.62f, 0.25f, 0.62f));
        Etage2Builder.Teinte(bas, Fonce(robe));
        var buste = Etage2Builder.Primitive(PrimitiveType.Capsule, "Corps", root.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.45f, 0.33f, 0.45f));
        Etage2Builder.Teinte(buste, robe);
        var capuchon = Etage2Builder.Primitive(PrimitiveType.Sphere, "Capuchon", root.transform, new Vector3(0f, 0.98f, -0.02f), Vector3.one * 0.42f);
        Etage2Builder.Teinte(capuchon, Fonce(robe));
        var pointe = Etage2Builder.Primitive(PrimitiveType.Cylinder, "PointeCapuchon", root.transform, new Vector3(0f, 1.12f, -0.2f), new Vector3(0.14f, 0.12f, 0.14f));
        pointe.transform.localRotation = Quaternion.Euler(-50f, 0f, 0f);
        Etage2Builder.Teinte(pointe, Fonce(robe));
        var visage = Etage2Builder.Primitive(PrimitiveType.Sphere, "Visage", root.transform, new Vector3(0f, 0.96f, 0.1f), Vector3.one * 0.3f);
        Etage2Builder.Teinte(visage, Ombre);
        for (int s = -1; s <= 1; s += 2)
        {
            var oeil = Etage2Builder.Primitive(PrimitiveType.Sphere, s < 0 ? "OeilG" : "OeilD", root.transform, new Vector3(s * 0.06f, 0.98f, 0.24f), Vector3.one * 0.05f);
            Etage1Builder.Lumineux(oeil, yeux, 2f);
        }
        rendu = buste.GetComponent<Renderer>();
        return root;
    }

    static GameObject PrefabGrimoire(Projectile[] sorts)
    {
        var root = Mage("Mage_Grimoire", RobeGrimoire, Astral, out var rendu);
        // Grimoire ouvert tenu devant lui, et l'orbe du sort au-dessus.
        var livre = Etage2Builder.Primitive(PrimitiveType.Cube, "Grimoire", root.transform, new Vector3(0.18f, 0.62f, 0.28f), new Vector3(0.3f, 0.06f, 0.24f));
        livre.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
        Etage2Builder.Teinte(livre, new Color(0.45f, 0.15f, 0.15f));
        var pages = Etage2Builder.Primitive(PrimitiveType.Cube, "Pages", livre.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.9f, 0.4f, 0.9f));
        Etage2Builder.Teinte(pages, new Color(0.92f, 0.88f, 0.75f));
        var orbe = Etage2Builder.Primitive(PrimitiveType.Sphere, "Orbe", root.transform, new Vector3(0.18f, 0.9f, 0.32f), Vector3.one * 0.26f);
        Etage1Builder.Lumineux(orbe, Astral, 2f);
        orbe.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var e = root.AddComponent<MageGrimoire>();
        Etage2Builder.Champ(e, "rendu", rendu);
        Etage2Builder.Champ(e, "orbe", orbe.transform);
        var so = new SerializedObject(e);
        var liste = so.FindProperty("sorts");
        liste.arraySize = sorts.Length;
        for (int i = 0; i < sorts.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = sorts[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        Etage2Builder.Champ(e, "vieMax", 28f);
        Etage2Builder.Champ(e, "degats", 8f);
        Etage2Builder.Champ(e, "vitesse", 2.4f);
        Etage2Builder.Champ(e, "portee", 7f);
        Etage2Builder.Champ(e, "distanceMin", 3.5f);
        Etage2Builder.Champ(e, "dureePreparation", 0.7f);
        Etage2Builder.Champ(e, "dureeRecuperation", 1.4f);
        Etage2Builder.Champ(e, "vitesseSort", 8f);
        Etage2Builder.Champ(e, "anticipation", 0.3f);
        return root;
    }

    static GameObject PrefabSoldat()
    {
        var root = Base("Soldat_Lance", 2.3f, 0.6f);
        // Grand soldat en armure claire et dorée, cape, casque à crête et auréole derrière la tête.
        for (int s = -1; s <= 1; s += 2)
        {
            var jambe = Etage2Builder.Primitive(PrimitiveType.Cube, s < 0 ? "JambeG" : "JambeD", root.transform, new Vector3(s * 0.22f, 0.45f, 0f), new Vector3(0.3f, 0.9f, 0.35f));
            Etage2Builder.Teinte(jambe, ArmureDivine);
            var epauliere = Etage2Builder.Primitive(PrimitiveType.Sphere, s < 0 ? "EpauliereG" : "EpauliereD", root.transform, new Vector3(s * 0.52f, 1.75f, 0f), new Vector3(0.4f, 0.3f, 0.4f));
            Etage2Builder.Teinte(epauliere, Or);
        }
        var torse = Etage2Builder.Primitive(PrimitiveType.Cube, "Corps", root.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.95f, 0.95f, 0.55f));
        Etage2Builder.Teinte(torse, ArmureDivine);
        var ceinture = Etage2Builder.Primitive(PrimitiveType.Cube, "Ceinture", root.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1f, 0.12f, 0.6f));
        Etage2Builder.Teinte(ceinture, Or);
        var cape = Etage2Builder.Primitive(PrimitiveType.Cube, "Cape", root.transform, new Vector3(0f, 1.2f, -0.32f), new Vector3(0.9f, 1.5f, 0.05f));
        Etage2Builder.Teinte(cape, Cape);
        var casque = Etage2Builder.Primitive(PrimitiveType.Sphere, "Casque", root.transform, new Vector3(0f, 2.05f, 0f), Vector3.one * 0.45f);
        Etage2Builder.Teinte(casque, ArmureDivine);
        var visiere = Etage2Builder.Primitive(PrimitiveType.Cube, "Visiere", root.transform, new Vector3(0f, 2.03f, 0.21f), new Vector3(0.28f, 0.06f, 0.05f));
        Etage2Builder.Teinte(visiere, Ombre);
        var crete = Etage2Builder.Primitive(PrimitiveType.Cube, "Crete", root.transform, new Vector3(0f, 2.3f, -0.02f), new Vector3(0.06f, 0.18f, 0.45f));
        Etage2Builder.Teinte(crete, Or);
        var aureole = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Aureole", root.transform, new Vector3(0f, 2.15f, -0.3f), new Vector3(0.7f, 0.01f, 0.7f));
        aureole.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Etage1Builder.Lumineux(aureole, Or, 1.5f);

        // Lance : pivot au centre du soldat, hampe et fer vers l'avant (+Z) ; au repos, tenue presque droite.
        var pivot = new GameObject("Lance").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0f, 1.25f, 0f);
        pivot.localRotation = Quaternion.Euler(-70f, 30f, 0f);
        var hampe = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Hampe", pivot, new Vector3(0f, 0f, 1.2f), new Vector3(0.08f, 1.2f, 0.08f));
        hampe.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Etage2Builder.Teinte(hampe, Bois);
        var fer = Etage2Builder.Primitive(PrimitiveType.Cube, "Fer", pivot, new Vector3(0f, 0f, 2.55f), new Vector3(0.14f, 0.04f, 0.4f));
        Etage2Builder.Teinte(fer, Or);

        var e = root.AddComponent<SoldatLance>();
        Etage2Builder.Champ(e, "rendu", torse.GetComponent<Renderer>());
        Etage2Builder.Champ(e, "lance", pivot);
        Etage2Builder.Champ(e, "vieMax", 130f);
        Etage2Builder.Champ(e, "degats", 14f);
        Etage2Builder.Champ(e, "vitesse", 1.4f);
        Etage2Builder.Champ(e, "portee", 2f);
        Etage2Builder.Champ(e, "dureePreparation", 0.9f);
        Etage2Builder.Champ(e, "dureeRecuperation", 1.6f);
        Etage2Builder.Champ(e, "forceRecul", 0.5f);
        Etage2Builder.Champ(e, "dureeEtourdi", 0f);
        Etage2Builder.Champ(e, "rayonBalayage", 2.6f);
        Etage2Builder.Champ(e, "dureeTour", 0.55f);
        Etage2Builder.Champ(e, "tours", 1);
        Etage2Builder.Champ(e, "angleArmer", 70f);
        return root;
    }

    static GameObject PrefabBaguette()
    {
        var root = Mage("Mage_Baguette", RobeBaguette, Astral, out var rendu);
        var pivot = new GameObject("Baguette").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0.25f, 0.62f, 0.15f);
        pivot.localRotation = Quaternion.Euler(30f, 0f, 0f);
        var tige = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Tige", pivot, new Vector3(0f, 0f, 0.18f), new Vector3(0.03f, 0.18f, 0.03f));
        tige.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Etage2Builder.Teinte(tige, Bois);
        var bout = Etage2Builder.Primitive(PrimitiveType.Sphere, "Bout", pivot, new Vector3(0f, 0f, 0.38f), Vector3.one * 0.08f);
        Etage1Builder.Lumineux(bout, Astral, 2.5f);

        var e = root.AddComponent<MageBaguette>();
        Etage2Builder.Champ(e, "rendu", rendu);
        Etage2Builder.Champ(e, "baguette", pivot);
        Etage2Builder.Champ(e, "bout", bout.transform);
        Etage2Builder.Champ(e, "vieMax", 26f);
        Etage2Builder.Champ(e, "degats", 0f);
        Etage2Builder.Champ(e, "vitesse", 2.4f);
        Etage2Builder.Champ(e, "portee", 7f);
        Etage2Builder.Champ(e, "distanceMin", 3.5f);
        Etage2Builder.Champ(e, "dureePreparation", 0.8f);
        Etage2Builder.Champ(e, "dureeRecuperation", 2.4f);
        Etage2Builder.Champ(e, "anticipation", 0.4f);
        Etage2Builder.Champ(e, "rayonZone", 1.8f);
        Etage2Builder.Champ(e, "apparitionZone", 0.5f);
        Etage2Builder.Champ(e, "dureeZone", 4f);
        Etage2Builder.Champ(e, "ralentissement", 0.6f);
        Etage2Builder.Champ(e, "degatsParSeconde", 4f);
        Etage2Builder.Champ(e, "couleurZone", new Color(0.6f, 0.35f, 0.95f));
        return root;
    }

    static GameObject PrefabBaton(Projectile eclat)
    {
        var root = Mage("Mage_Baton", RobeBaton, VertMagique, out var rendu);
        // Grand bâton tenu droit, plus haut que le mage, avec une orbe au bout.
        var pivot = new GameObject("Baton").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0.3f, 0.55f, 0.12f);
        pivot.localRotation = Quaternion.Euler(-80f, 0f, 0f);
        var tige = Etage2Builder.Primitive(PrimitiveType.Cylinder, "Tige", pivot, new Vector3(0f, 0f, 0.45f), new Vector3(0.05f, 0.6f, 0.05f));
        tige.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Etage2Builder.Teinte(tige, Bois);
        var orbe = Etage2Builder.Primitive(PrimitiveType.Sphere, "Orbe", pivot, new Vector3(0f, 0f, 1.1f), Vector3.one * 0.18f);
        Etage1Builder.Lumineux(orbe, VertMagique, 2.5f);

        var e = root.AddComponent<MageBaton>();
        Etage2Builder.Champ(e, "rendu", rendu);
        Etage2Builder.Champ(e, "projectile", eclat);
        Etage2Builder.Champ(e, "baton", pivot);
        Etage2Builder.Champ(e, "orbe", orbe.transform);
        Etage2Builder.Champ(e, "vieMax", 30f);
        Etage2Builder.Champ(e, "degats", 5f);
        Etage2Builder.Champ(e, "vitesse", 2.6f);
        Etage2Builder.Champ(e, "portee", 5f);
        Etage2Builder.Champ(e, "distanceMin", 2.2f);
        Etage2Builder.Champ(e, "dureePreparation", 0.75f);
        Etage2Builder.Champ(e, "dureeRecuperation", 1.8f);
        Etage2Builder.Champ(e, "nombreProjectiles", 5);
        Etage2Builder.Champ(e, "ouverture", 40f);
        Etage2Builder.Champ(e, "vitesseProjectile", 9f);
        return root;
    }

    static void Dossiers()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Monde")) AssetDatabase.CreateFolder("Assets/Prefabs", "Monde");
        if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Prefabs/Monde", "Etage4");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Monde")) AssetDatabase.CreateFolder("Assets/Materials", "Monde");
    }
}
