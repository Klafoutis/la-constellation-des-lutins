using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Salle du boss de l'étage 2 : l'ancienne bibliothèque des gnomes pillée par les gobelins (Roman, 16/12). Appelé par
// BossEtage2Builder.CreerSalle sur la copie de Salle_Boss (24 x 22 m, entrée au milieu du mur -z) :
//  - murs hauts (fond +z, droite +x) : rayonnages à mezzanine des gnomes (décoratifs, 2 m de fond) ; au milieu du
//    fond, la porte secrète (rayonnage pivotant) et derrière, l'alcôve de l'escalier secret (4 x 8 m) ;
//  - murs bas (gauche -x, entrée -z) : meubles bas ; paillasses des gobelins contre le mur gauche ;
//  - centre dégagé, quelques obstacles : feu de livres éteint qui fume, deux rayonnages renversés, planétaire,
//    table des gobelins, piles de livres cassables ; trône de livres au fond (les chefs y sont assis), pupitre au
//    grimoire près de la porte secrète (le bâton de la phase 4 vient de là) ;
//  - salle sombre : chandeliers imaginaires toujours allumés au-dessus du centre, braises, lueur du grimoire.
// Modèles : Assets/Modeles/Etage2/Bibliotheque/ (blender -b --factory-startup -P blender/salle_bibliotheque.py -- <dossier>).
public static class SalleBibliothequeBuilder
{
    const string Dossier = "Assets/Modeles/Etage2/Bibliotheque/";
    const string Palette = "Assets/Modeles/Materiaux/Palette.mat";
    const string Mobilier = "Assets/Prefabs/Monde/Etage2/Mobilier/";
    const string MatBraises = "Assets/Modeles/Materiaux/Braises.mat";
    const string MatRunes = "Assets/Modeles/Materiaux/Runes_Grimoire.mat";

    public const int LX = 24, LZ = 22;
    const int LargeurAlcove = 4, ProfondeurAlcove = 8;
    const float Mur = 0.15f;               // recul des rayonnages par rapport à l'axe du mur
    const float AngleRampe = 35.54f;       // 15 marches de 0,3 m sur 0,42 m

    static readonly Vector3[] Chandeliers =
    {
        new Vector3(-5f, 4.6f, -4.5f), new Vector3(5f, 4.6f, -4.5f), new Vector3(0f, 5f, 0.5f),
        new Vector3(-5.5f, 4.8f, 4.5f), new Vector3(5.5f, 4.8f, 4.5f),
    };

    static readonly Vector2Int[] CasesLivres = { new Vector2Int(3, 2), new Vector2Int(2, 3), new Vector2Int(3, 1), new Vector2Int(0, 3) };

    public static void Habiller(GameObject racine)
    {
        float hx = LX / 2f, hz = LZ / 2f;
        var salle = racine.transform;
        Importer();

        foreach (Transform c in salle.Cast<Transform>().ToArray())
            if (c.name == "Plateforme escalier" || c.name == "Marche" || c.name == "Rampe escalier (collision)" || c.name == "Rambarde" || c.name == "Bibliotheque")
                Object.DestroyImmediate(c.gameObject);

        var decor = Vide("Bibliotheque", salle, Vector3.zero);
        var col = Vide("Collisions", decor, Vector3.zero);

        // ---- murs hauts : rayonnages à mezzanine (fond, face -z ; droite, face -x)
        var murs = Vide("Rayonnages", decor, Vector3.zero);
        float zf = hz - Mur;
        foreach (var (x, nom) in new[] { (-11f, "Rayonnage_Mezzanine_2"), (-8f, "Rayonnage_Mezzanine"), (-4f, "Rayonnage_Mezzanine"),
                                         (4f, "Rayonnage_Mezzanine"), (8f, "Rayonnage_Mezzanine"), (11f, "Rayonnage_Mezzanine_2") })
            Poser(nom, murs, new Vector3(x, 0f, zf), 0f);
        var porte = Poser("Porte_Secrete", murs, new Vector3(0f, 0f, zf), 0f);
        Poser("Echelle_Gnome", murs, new Vector3(-6.6f, 0f, zf - 1.85f), 0f);
        // collisions : bandes des rayonnages (on ne passe pas sous la mezzanine)
        Boite(col, "Rayonnages du fond (gauche)", new Vector3(-7f, 1.5f, zf - 0.95f), new Vector3(10f, 3f, 1.9f), 0f);
        Boite(col, "Rayonnages du fond (droite)", new Vector3(7f, 1.5f, zf - 0.95f), new Vector3(10f, 3f, 1.9f), 0f);
        foreach (int s in new[] { -1, 1 })
            Boite(col, "Montant de la porte secrete", new Vector3(s * 1.65f, 1.5f, zf - 0.95f), new Vector3(0.7f, 3f, 1.9f), 0f);

        // ---- murs de côté : la salle peut être tournée (cap +x) ; le côté vers la caméra a un mur bas. Les deux
        // variantes sont construites (mezzanine d'un côté, meubles bas et coin des gobelins de l'autre) et
        // SalleBibliotheque garde celle qui met la mezzanine du côté du mur haut.
        var cotes = new Transform[4];
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? 1 : -1;              // côté de la mezzanine
            var haut = cotes[i * 2] = Vide(s > 0 ? "Cote droit (mezzanine)" : "Cote gauche (mezzanine)", decor, Vector3.zero);
            var bas = cotes[i * 2 + 1] = Vide(s > 0 ? "Cote gauche (meubles bas)" : "Cote droit (meubles bas)", decor, Vector3.zero);
            float xd = s * (hx - Mur);
            foreach (float z in new[] { 7f, 3f, -1f, -5f, -9f })
                Poser("Rayonnage_Mezzanine", haut, new Vector3(xd, 0f, z), 90f * s);
            Poser("Echelle_Gnome", haut, new Vector3(xd - s * 1.85f, 0f, -3f), 90f * s);
            Boite(haut, "Collision des rayonnages", new Vector3(xd - s * 0.95f, 1.5f, -1.2f), new Vector3(1.9f, 3f, 20.4f), 0f);
            // en face (mur bas) : meubles bas, paillasses, peinture de guerre, lanterne
            float xg = -s * (hx - Mur - 0.05f);
            foreach (float z in new[] { -9f, -7f, 3f, 5f, 7f })
                Poser("Rayonnage_Bas", bas, new Vector3(xg, 0f, z), -90f * s);
            Boite(bas, "Collision des meubles bas (entree)", new Vector3(xg + s * 0.3f, 0.55f, -8f), new Vector3(0.6f, 1.1f, 4f), 0f);
            Boite(bas, "Collision des meubles bas (fond)", new Vector3(xg + s * 0.3f, 0.55f, 5f), new Vector3(0.6f, 1.1f, 6f), 0f);
            Prefab("Paillasse", bas, new Vector3(-s * 10.6f, 0f, -2.6f), 90f * s);
            Prefab("Paillasse", bas, new Vector3(-s * 10.6f, 0f, -0.4f), 80f * s);
            Prefab("Peinture", bas, new Vector3(-s * 10.9f, 0f, 1.4f), 90f * s);
            Prefab("Lanterne_Posee", bas, new Vector3(-s * 9.4f, 0f, -4.9f), 0f);
        }

        // ---- mur de l'entrée (toujours bas) : meubles bas ; tapis taché devant le trône
        var entree = Vide("Meubles bas (entree)", decor, Vector3.zero);
        float ze = -hz + Mur + 0.05f;
        foreach (float x in new[] { -10f, -8f, 7f, 9f })
            Poser("Rayonnage_Bas", entree, new Vector3(x, 0f, ze), 180f);
        Boite(col, "Meubles bas (entree, gauche)", new Vector3(-9f, 0.55f, ze + 0.3f), new Vector3(4f, 1.1f, 0.6f), 0f);
        Boite(col, "Meubles bas (entree, droite)", new Vector3(8f, 0.55f, ze + 0.3f), new Vector3(4f, 1.1f, 0.6f), 0f);
        Prefab("Tapis_Tache", entree, new Vector3(0f, 0f, 2.6f), 0f);

        // ---- centre : feu éteint, trône, pupitre, obstacles
        var centre = Vide("Centre", decor, Vector3.zero);
        var feu = Poser("Feu_Eteint", centre, new Vector3(-4.5f, 0f, 0.5f), 0f);
        Cylindre(col, "Feu eteint", new Vector3(-4.5f, 0.3f, 0.5f), 1.05f, 0.6f);
        var trone = Poser("Trone_Livres", centre, new Vector3(0f, 0f, 6.4f), 0f);
        Boite(col, "Trone (assise)", new Vector3(0f, 0.4f, 6.3f), new Vector3(2.2f, 0.8f, 1.7f), 0f);
        Boite(col, "Trone (dossier)", new Vector3(0f, 1.6f, 6.95f), new Vector3(1.6f, 3.2f, 0.4f), 0f);
        Poser("Pupitre_Grimoire", centre, new Vector3(3.3f, 0f, 8.4f), -12f);
        Cylindre(col, "Pupitre", new Vector3(3.3f, 0.6f, 8.4f), 0.4f, 1.2f);
        Poser("Etagere_Renversee", centre, new Vector3(6.6f, 0f, 0.6f), 28f);
        Boite(col, "Etagere renversee (droite)", new Vector3(6.6f, 0.45f, 0.6f), new Vector3(3.1f, 0.9f, 2.1f), 28f, true);
        Poser("Etagere_Renversee", centre, new Vector3(-7.4f, 0f, 6.4f), -34f);
        Boite(col, "Etagere renversee (gauche)", new Vector3(-7.4f, 0.45f, 6.4f), new Vector3(3.1f, 0.9f, 2.1f), -34f, true);
        Poser("Globe_Gnome", centre, new Vector3(8.2f, 0f, -6.8f), 30f);
        Cylindre(col, "Globe", new Vector3(8.2f, 0.8f, -6.8f), 0.65f, 1.6f);
        Poser("Table_Gobelins", centre, new Vector3(-7.8f, 0f, -3.6f), 12f);
        Boite(col, "Table des gobelins", new Vector3(-7.8f, 0.4f, -3.6f), new Vector3(2.3f, 0.8f, 0.9f), 12f, true);
        foreach (var p in new[] { new Vector3(0f, 0f, 0.5f), new Vector3(-4.2f, 0f, 1.4f), new Vector3(5.8f, 0f, -5f),
                                  new Vector3(-5.6f, 0f, 5.2f), new Vector3(2.6f, 0f, 8.2f) })
            Poser("Pages_Sol", centre, p, p.x * 37f);

        // piles de livres : cassables d'un coup (DecorCassable, morceaux aux couleurs des livres)
        var piles = Vide("Piles de livres", decor, Vector3.zero);
        var places = new (string, Vector3, float)[] {
            ("Pile_Livres_A", new Vector3(3.6f, 0f, -3.2f), 10f), ("Pile_Livres_B", new Vector3(-2.4f, 0f, -5.6f), 40f),
            ("Pile_Livres_C", new Vector3(4.8f, 0f, 6.6f), 0f), ("Pile_Livres_A", new Vector3(-9.6f, 0f, 2.6f), 70f),
            ("Pile_Livres_C", new Vector3(9.1f, 0f, 3.8f), 120f), ("Pile_Livres_B", new Vector3(-5.6f, 0f, -8.6f), -20f),
            ("Pile_Livres_A", new Vector3(2.2f, 0f, -8.8f), 15f), ("Pile_Livres_B", new Vector3(-2.6f, 0f, 7.6f), 80f),
            ("Pile_Livres_C", new Vector3(1.2f, 0f, 3.6f), -60f) };
        foreach (var (nom, pos, lacet) in places)
        {
            var go = Poser(nom, piles, pos, lacet, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.35f, 0f); bc.size = new Vector3(0.8f, 0.7f, 0.8f);
            var dc = go.AddComponent<DecorCassable>();
            dc.Definir(null, null, Vector3.zero, CasesLivres);
            dc.CasserAuPassage(0.45f);
        }

        // ---- lumières : chandeliers imaginaires toujours allumés, braises, grimoire
        var lums = Vide("Chandeliers", decor, Vector3.zero);
        var chandeliers = new List<Light>();
        foreach (var p in Chandeliers)
            chandeliers.Add(Lumiere("Chandelier", lums, p, 12f, 2.1f, new Color(1f, 0.74f, 0.46f)));
        var braises = Lumiere("Lueur des braises", decor, new Vector3(-4.5f, 0.5f, 0.5f), 3.2f, 0.9f, new Color(1f, 0.42f, 0.15f));
        var grimoire = Lumiere("Lueur du grimoire", decor, new Vector3(3.3f, 1.5f, 8.0f), 3.5f, 0.7f, new Color(0.72f, 0.45f, 1f));

        // ---- livre que lit le chef du haut (BossEtage2 le prend dans ses mains)
        var livre = Poser("Livre_Lecture", decor, new Vector3(0f, 1.2f, 5.8f), 0f, false);
        livre.name = "Livre de lecture";
        livre.transform.localScale = Vector3.one * 0.75f;

        // ---- escalier secret, barrière, sortie, étoile
        var escalier = Poser("Escalier_Secret", decor, new Vector3(0f, 0f, hz), 0f);
        float z0 = hz + 0.9f, longueur = 15 * 0.42f;
        float lr = longueur / Mathf.Cos(AngleRampe * Mathf.Deg2Rad);
        Boite(col, "Rampe de l'escalier secret", new Vector3(0f, 2.25f - 0.1f, z0 + longueur / 2f), new Vector3(2.6f, 0.2f, lr), -AngleRampe);
        Boite(col, "Palier", new Vector3(0f, 4.4f, z0 + longueur + 0.7f), new Vector3(2.6f, 0.2f, 1.4f), 0f);
        foreach (int s in new[] { -1, 1 })
            Boite(col, "Muret de l'escalier", new Vector3(s * 1.45f, 2.5f, hz + 4f), new Vector3(0.3f, 5f, 8f), 0f);

        var barriere = salle.Find("Barriere escalier");
        barriere.localPosition = new Vector3(0f, 0f, hz + 0.3f);
        var bloc = barriere.Find("Barriere");
        foreach (var r in bloc.GetComponents<Renderer>()) Object.DestroyImmediate(r);
        var mf = bloc.GetComponent<MeshFilter>(); if (mf != null) Object.DestroyImmediate(mf);
        bloc.localPosition = new Vector3(0f, 1.5f, 0f);
        bloc.localRotation = Quaternion.identity;
        bloc.localScale = new Vector3(LargeurAlcove, 3f, 0.3f);
        var so = new SerializedObject(barriere.GetComponent<Porte>());
        so.FindProperty("descente").floatValue = 3.2f;
        so.FindProperty("battant").objectReferenceValue = bloc;
        so.ApplyModifiedPropertiesWithoutUndo();

        var sortie = salle.Find("Sortie etage");
        sortie.localPosition = Vector3.zero;
        so = new SerializedObject(sortie.GetComponent<SortieEtage>());
        so.FindProperty("zoneCentre").vector3Value = new Vector3(0f, 2.8f, hz + 4.2f);
        so.FindProperty("zoneTaille").vector3Value = new Vector3(2.6f, 3.5f, 2.4f);
        so.ApplyModifiedPropertiesWithoutUndo();

        // l'étoile vole aux lutins à la fin du combat (BossEtage2) : celle de la salle ne sert qu'à compter l'étoile
        var etoileSalle = salle.Find("Etoile");
        etoileSalle.localPosition = new Vector3(0f, 1.8f, hz - 3.2f);
        var visuel = etoileSalle.Find("Visuel");
        if (visuel != null) visuel.gameObject.SetActive(false);

        var bib = racine.GetComponent<SalleBibliotheque>() ?? racine.AddComponent<SalleBibliotheque>();
        so = new SerializedObject(bib);
        var tab = so.FindProperty("chandeliers");
        tab.arraySize = chandeliers.Count;
        for (int i = 0; i < chandeliers.Count; i++) tab.GetArrayElementAtIndex(i).objectReferenceValue = chandeliers[i];
        so.FindProperty("braises").objectReferenceValue = braises;
        so.FindProperty("grimoire").objectReferenceValue = grimoire;
        so.FindProperty("feu").objectReferenceValue = feu.transform;
        so.FindProperty("fumee").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Effets/Volute.mat");
        var page = AssetDatabase.LoadAllAssetsAtPath(Dossier + "Page.fbx").OfType<Mesh>().FirstOrDefault();
        so.FindProperty("page").objectReferenceValue = page;
        so.FindProperty("papier").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(Palette);
        so.FindProperty("trone").vector3Value = new Vector3(0f, 0.8f, 6.3f);
        so.FindProperty("reception").vector3Value = new Vector3(0f, 0f, 4.1f);
        so.FindProperty("livreLecture").objectReferenceValue = livre;
        so.FindProperty("battant").objectReferenceValue = Chercher(porte.transform, "Battant");
        so.FindProperty("barriere").objectReferenceValue = barriere.GetComponent<Porte>();
        so.FindProperty("escalier").objectReferenceValue = escalier;
        var tc = so.FindProperty("cotes");
        tc.arraySize = cotes.Length;
        for (int i = 0; i < cotes.Length; i++) tc.GetArrayElementAtIndex(i).objectReferenceValue = cotes[i].gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        livre.SetActive(false);

        var modele = racine.GetComponent<ModeleSalle>();
        int ix = LX / 2, iz = LZ / 2;
        modele.Definir("Salle du boss (bibliothèque des gnomes)", ModeleSalle.Forme.Speciale,
            new[] { new RectInt(-ix, -iz, LX, LZ), new RectInt(-LargeurAlcove / 2, iz, LargeurAlcove, ProfondeurAlcove) },
            new[] {
                new RectInt(-ix, iz - 2, LX, 2), new RectInt(ix - 2, -iz, 2, LZ), new RectInt(-ix, -iz, 2, LZ),     // rayonnages (les deux côtés : la salle peut être tournée)
                new RectInt(-ix, -iz, 5, 1), new RectInt(ix - 6, -iz, 6, 1),                                         // meubles bas de l'entrée
                new RectInt(-2, 5, 4, 3), new RectInt(2, 7, 3, 2),                                                     // trône, pupitre
                new RectInt(-6, -1, 3, 3), new RectInt(5, -1, 4, 3), new RectInt(-9, 5, 4, 3),                         // feu, étagères
                new RectInt(7, -8, 3, 3), new RectInt(-10, -5, 4, 3), new RectInt(-11, -3, 2, 5),                      // globe, table, paillasses
                new RectInt(-LargeurAlcove / 2, iz, LargeurAlcove, ProfondeurAlcove) },
            Vector3.zero, true);
        modele.RendreSombre(true);
        EditorUtility.SetDirty(modele);
    }

    // ---------- Modèles ----------
    static readonly string[] Modeles = { "Rayonnage_Mezzanine", "Rayonnage_Mezzanine_2", "Porte_Secrete", "Escalier_Secret", "Rayonnage_Bas",
        "Etagere_Renversee", "Pile_Livres_A", "Pile_Livres_B", "Pile_Livres_C", "Feu_Eteint", "Trone_Livres", "Pupitre_Grimoire",
        "Table_Gobelins", "Globe_Gnome", "Echelle_Gnome", "Pages_Sol", "Page", "Livre_Lecture" };

    static void Importer()
    {
        foreach (var n in Modeles)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Dossier + n + ".fbx");
            if (imp == null) { Debug.LogError("Bibliothèque : modèle absent " + n); continue; }
            bool lisible = n.StartsWith("Pile_Livres") || n == "Page";   // morceaux des piles, maillage des particules
            if (imp.bakeAxisConversion && imp.materialImportMode == ModelImporterMaterialImportMode.None && !imp.importAnimation && imp.isReadable == lisible) continue;
            imp.globalScale = 1f; imp.bakeAxisConversion = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
            imp.importCameras = false; imp.importLights = false; imp.isReadable = lisible;
            imp.SaveAndReimport();
        }
    }

    static GameObject Poser(string nom, Transform parent, Vector3 pos, float lacet, bool statique = true)
    {
        var m = AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + nom + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(m, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, lacet, 0f);
        var palette = AssetDatabase.LoadAssetAtPath<Material>(Palette);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterial = r.name == "Braises" ? Emissif(MatBraises, new Color(1f, 0.38f, 0.12f), 2.2f)
                             : r.name == "Runes" ? Emissif(MatRunes, new Color(0.75f, 0.45f, 1f), 2.6f) : palette;
            // la porte secrète bouge (son battant) : pas de regroupement pour elle
            if (statique && nom != "Porte_Secrete") GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
            if (nom == "Pages_Sol" || nom.StartsWith("Pile_")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
    }

    static void Prefab(string nom, Transform parent, Vector3 pos, float lacet)
    {
        var m = AssetDatabase.LoadAssetAtPath<GameObject>(Mobilier + nom + ".prefab");
        if (m == null) { Debug.LogWarning("Bibliothèque : prefab absent " + nom); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(m, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, lacet, 0f);
    }

    static Light Lumiere(string nom, Transform parent, Vector3 pos, float portee, float intensite, Color c)
    {
        var l = new GameObject(nom).AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = pos;
        l.type = LightType.Point; l.range = portee; l.intensity = intensite; l.color = c;
        l.shadows = LightShadows.None;
        return l;
    }

    static Transform Vide(string nom, Transform parent, Vector3 pos)
    {
        var t = new GameObject(nom).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static void Boite(Transform parent, string nom, Vector3 centre, Vector3 taille, float angle, bool lacet = false)
    {
        var t = Vide(nom, parent, centre);
        t.localRotation = lacet ? Quaternion.Euler(0f, angle, 0f) : Quaternion.Euler(angle, 0f, 0f);
        t.gameObject.AddComponent<BoxCollider>().size = taille;
    }

    static void Cylindre(Transform parent, string nom, Vector3 centre, float rayon, float hauteur)
    {
        var t = Vide(nom, parent, centre);
        var c = t.gameObject.AddComponent<CapsuleCollider>();
        c.radius = rayon; c.height = Mathf.Max(hauteur, rayon * 2f);
    }

    static Transform Chercher(Transform t, string nom) => t.GetComponentsInChildren<Transform>(true).FirstOrDefault(e => e.name == nom);

    static Material Emissif(string chemin, Color c, float force)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, chemin); }
        mat.color = c;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", c * force);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
