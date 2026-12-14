using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Salle du trésor du dragon (salle du boss de l'étage 1, demande de Roman du 14/12). Appelé par
// BossEtage1Builder.CreerSalle sur la copie de Salle_Boss (Cote x Cote, entrée au milieu du mur -z) :
//  - alcôve de 6 x 10 m au fond (2e rectangle du ModeleSalle), fermée par une grande porte à deux battants ;
//    dedans l'immense escalier (blender/salle_tresor.py) ; la sortie de l'étage est au tiers de sa montée ;
//  - le trésor en deux bancs de part et d'autre de la porte, le lit de pièces d'or sur tout le sol, sauf une bande
//    nue devant l'entrée avec ossements, armures brisées et traces de brûlure ;
//  - salle sombre (ni torches ni lumières d'ambiance) : chandeliers flottants éteints, lueur de l'étoile du dragon.
// Modèles : Assets/Modeles/Etage1/Tresor/ (blender -b --factory-startup -P blender/salle_tresor.py -- <dossier>).
public static class SalleTresorBuilder
{
    const string Dossier = "Assets/Modeles/Etage1/Tresor/";
    const string Palette = "Assets/Modeles/Materiaux/Palette.mat";
    const string MatFlamme = "Assets/Modeles/Materiaux/Flamme_Bougie.mat";
    const string MatNoir = "Assets/Modeles/Materiaux/Noir_Mat.mat";
    const string MatBrulure = "Assets/Modeles/Materiaux/Brulure.mat";
    const string TexBrulure = "Assets/Modeles/Materiaux/Brulure.png";
    const string KayKit = "Assets/ThirdParty/KayKit_Dungeon/";

    // Alcôve de l'escalier, au fond de la salle (repère de la salle, mètres).
    const int LargeurAlcove = 6, ProfondeurAlcove = 10;
    const float AngleRampe = 33.69f;   // 20 marches de 0,3 m sur 0,45 m

    static readonly Vector3[] Chandeliers =
    {
        new Vector3(-10.4f, 4.0f, -3f), new Vector3(10.4f, 4.0f, -3f),
        new Vector3(-8.2f, 4.6f, 4.2f), new Vector3(8.2f, 4.6f, 4.2f),
        new Vector3(-4.8f, 5.2f, 9.8f), new Vector3(4.8f, 5.2f, 9.8f),
    };

    public static void Habiller(GameObject racine, int cote)
    {
        int h = cote / 2;
        var salle = racine.transform;
        Importer();

        // L'ancien escalier de test disparaît ; barrière, sortie et étoile sont replacées.
        foreach (Transform c in salle.Cast<Transform>().ToArray())
            if (c.name == "Plateforme escalier" || c.name == "Marche" || c.name == "Rampe escalier (collision)" || c.name == "Rambarde")
                Object.DestroyImmediate(c.gameObject);
        var vieux = salle.Find("Tresor");
        if (vieux != null) Object.DestroyImmediate(vieux.gameObject);

        var decor = Vide("Tresor", salle, Vector3.zero);
        var lit = Poser("Lit_Or", decor, Vector3.zero, 0f);
        Poser("Tresor_G", decor, Vector3.zero, 0f);
        Poser("Tresor_D", decor, Vector3.zero, 0f);
        Poser("Escalier_Tresor", decor, Vector3.zero, 0f);
        var porte = Poser("Grande_Porte_Tresor", decor, new Vector3(0f, 0f, h), 0f);

        // Collisions : bancs du trésor, piliers de la porte, rampe et palier de l'escalier.
        var col = Vide("Collisions", decor, Vector3.zero);
        foreach (int s in new[] { -1, 1 })
        {
            Boite(col, "Pilier de la porte", new Vector3(s * 3.65f, 2.6f, h), new Vector3(1.1f, 5.2f, 1.3f), 0f);
        }
        float longueur = 9f / Mathf.Cos(AngleRampe * Mathf.Deg2Rad);
        Boite(col, "Rampe de l'escalier", new Vector3(0f, 3f - 0.1f, h + 0.4f + 4.5f), new Vector3(5.6f, 0.2f, longueur), -AngleRampe);
        Boite(col, "Palier", new Vector3(0f, 5.9f, h + 9.7f), new Vector3(5.6f, 0.2f, 0.8f), 0f);

        // Barrière (invisible) de l'escalier, dans l'embrasure de la porte ; elle descend de toute sa hauteur.
        var barriere = salle.Find("Barriere escalier");
        barriere.localPosition = new Vector3(0f, 0f, h + 0.35f);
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
        so.FindProperty("zoneCentre").vector3Value = new Vector3(0f, 2.4f, h + 3.6f);
        so.FindProperty("zoneTaille").vector3Value = new Vector3(5.6f, 3.5f, 2.4f);
        so.ApplyModifiedPropertiesWithoutUndo();

        // L'étoile vole aux lutins à la fin du combat (BossEtage1) : celle de la salle ne sert qu'à compter l'étoile.
        var etoileSalle = salle.Find("Etoile");
        etoileSalle.localPosition = new Vector3(0f, 1.8f, h - 1.8f);
        var visuel = etoileSalle.Find("Visuel");
        if (visuel != null) visuel.gameObject.SetActive(false);

        // Chandeliers flottants (éteints) et lueur de l'étoile du dragon.
        var lustres = new List<Transform>();
        var groupe = Vide("Chandeliers", decor, Vector3.zero);
        for (int i = 0; i < Chandeliers.Length; i++)
        {
            // Roman (14/12) : chandeliers imaginaires, on ne voit que leur lumière.
            var l = Vide("Chandelier", groupe, Chandeliers[i]);
            var lum = new GameObject("Lumiere").AddComponent<Light>();
            lum.transform.SetParent(l, false);
            lum.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            lum.type = LightType.Point; lum.range = 14f; lum.intensity = 3.6f;
            lum.color = new Color(1f, 0.72f, 0.42f); lum.shadows = LightShadows.None;
            lum.enabled = false;
            lustres.Add(l);
        }
        var lueur = new GameObject("Lueur de l'etoile").AddComponent<Light>();
        lueur.transform.SetParent(decor, false);
        lueur.transform.localPosition = new Vector3(0f, 1.1f, -2.6f);
        lueur.type = LightType.Point; lueur.range = 5.5f; lueur.intensity = 1.3f;
        lueur.color = new Color(1f, 0.78f, 0.4f); lueur.shadows = LightShadows.None;

        Ossements(decor, h);

        var tresor = racine.GetComponent<SalleTresor>() ?? racine.AddComponent<SalleTresor>();
        so = new SerializedObject(tresor);
        var tab = so.FindProperty("lustres");
        tab.arraySize = lustres.Count;
        for (int i = 0; i < lustres.Count; i++) tab.GetArrayElementAtIndex(i).objectReferenceValue = lustres[i];
        so.FindProperty("battantG").objectReferenceValue = Chercher(porte.transform, "BattantG");
        so.FindProperty("battantD").objectReferenceValue = Chercher(porte.transform, "BattantD");
        so.FindProperty("barriere").objectReferenceValue = barriere.GetComponent<Porte>();
        so.FindProperty("lueur").objectReferenceValue = lueur;
        so.FindProperty("litOr").objectReferenceValue = lit.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == "Lit");
        so.FindProperty("angleOuverture").floatValue = 90f;
        so.ApplyModifiedPropertiesWithoutUndo();

        var modele = racine.GetComponent<ModeleSalle>();
        modele.Definir("Salle du boss", ModeleSalle.Forme.Speciale,
            new[] { new RectInt(-h, -h, cote, cote), new RectInt(-LargeurAlcove / 2, h, LargeurAlcove, ProfondeurAlcove) },
            new[] { new RectInt(-h, 4, h - 3, h - 4), new RectInt(3, 4, h - 3, h - 4), new RectInt(-LargeurAlcove / 2, h, LargeurAlcove, ProfondeurAlcove) },
            Vector3.zero, true);
        modele.RendreSombre(true);
        EditorUtility.SetDirty(modele);
    }

    // Ossements, armures brisées et brûlures le long du mur de l'entrée (pas devant la porte, x de -1 à 1).
    static void Ossements(Transform decor, int h)
    {
        var g = Vide("Restes des aventuriers", decor, Vector3.zero);
        float z = -h;
        Poser("Squelette_Assis", g, new Vector3(-4.6f, 0f, z + 0.7f), 8f);
        Poser("Squelette_Assis", g, new Vector3(9.4f, 0f, z + 0.7f), -14f);
        Poser("Squelette_Couche", g, new Vector3(5.8f, 0f, z + 2.1f), 32f);
        Poser("Squelette_Couche", g, new Vector3(-8.6f, 0f, z + 2.6f), -62f);
        Poser("Armure_Casque", g, new Vector3(-3.1f, 0f, z + 1.5f), 40f);
        Poser("Armure_Casque", g, new Vector3(7.3f, 0f, z + 2.8f), 130f);
        Poser("Armure_Casque", g, new Vector3(-10.2f, 0f, z + 1.1f), -20f);
        Poser("Armure_Plastron", g, new Vector3(4.6f, 0f, z + 0.9f), 70f);
        Poser("Armure_Plastron", g, new Vector3(-6.9f, 0f, z + 1.6f), -35f);
        Kit("sword_shield_broken", g, new Vector3(3.2f, 0f, z + 1.8f), 25f);
        Kit("sword_shield_broken", g, new Vector3(-9.6f, 0f, z + 2.9f), 160f);
        Kit("rubble_half", g, new Vector3(10.6f, 0f, z + 1.0f), 0f);
        Kit("rubble_half", g, new Vector3(-5.8f, 0f, z + 0.6f), 90f);

        // Traces de brûlure : décalques posés à plat (multiplication : elles noircissent le sol, les dalles, l'or).
        var mat = Brulure();
        var alea = new System.Random(14);
        var brulures = Vide("Brulures", g, Vector3.zero);
        var places = new[] { (-5.2f, 1.3f, 3.4f), (-8.8f, 2.4f, 3.8f), (5.4f, 1.6f, 3.6f), (8.6f, 1.1f, 2.8f), (-2.6f, 2.4f, 2.4f),
                             (2.8f, 2.6f, 2.6f), (-10.6f, 1.0f, 2.2f), (10.8f, 2.2f, 2.4f), (0f, 3.6f, 2.0f), (-6.4f, 3.6f, 2.2f), (6.8f, 3.8f, 2.0f) };
        foreach (var (x, dz, taille) in places)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Brulure";
            q.transform.SetParent(brulures, false);
            q.transform.localPosition = new Vector3(x, 0.03f + (float)alea.NextDouble() * 0.01f, z + dz);
            q.transform.localRotation = Quaternion.Euler(90f, (float)alea.NextDouble() * 360f, 0f);
            q.transform.localScale = Vector3.one * taille * (0.85f + 0.3f * (float)alea.NextDouble());
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    // ---------- Modèles ----------
    static readonly string[] Modeles = { "Lit_Or", "Tresor_G", "Tresor_D", "Squelette_Assis", "Squelette_Couche", "Armure_Casque",
                                         "Armure_Plastron", "Lustre", "Escalier_Tresor", "Grande_Porte_Tresor" };

    static void Importer()
    {
        foreach (var n in Modeles)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Dossier + n + ".fbx");
            if (imp == null) { Debug.LogError("Salle du trésor : modèle absent " + n); continue; }
            bool lisible = n == "Lit_Or";   // SalleTresor lit sa hauteur (annonces d'attaque posées sur l'or)
            if (imp.bakeAxisConversion && imp.materialImportMode == ModelImporterMaterialImportMode.None && !imp.importAnimation && imp.isReadable == lisible) continue;
            imp.globalScale = 1f; imp.bakeAxisConversion = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
            imp.importCameras = false; imp.importLights = false; imp.isReadable = lisible;
            imp.SaveAndReimport();
        }
    }

    static GameObject Poser(string nom, Transform parent, Vector3 pos, float lacet)
    {
        var m = AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + nom + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(m, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, lacet, 0f);
        var palette = AssetDatabase.LoadAssetAtPath<Material>(Palette);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            // Fond noir de l'escalier : inutile, la roche du fond est déjà sombre.
            if (r.name == "Noir") { Object.DestroyImmediate(r.gameObject); continue; }
            if (r.name == "Collision")              // forme des montagnes d'or : collision seule, jamais dessinée
            {
                var mc = r.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(r.GetComponent<MeshFilter>());
                Object.DestroyImmediate(r);
                continue;
            }
            r.sharedMaterial = r.name == "Flammes" ? Emissif(MatFlamme, new Color(1f, 0.62f, 0.22f), 3f)
                             : r.name == "Or" || r.name == "Pieces" || r.name == "Lit" ? OrBrillant(palette) : palette;
            // Le décor de la salle ne bouge pas (sauf battants et chandeliers) : il peut être regroupé.
            if (nom != "Lustre" && nom != "Grande_Porte_Tresor") GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
            if (nom == "Lit_Or" || nom == "Lustre") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
    }

    static void Kit(string nom, Transform parent, Vector3 pos, float lacet)
    {
        var m = AssetDatabase.LoadAssetAtPath<GameObject>(KayKit + nom + ".fbx");
        if (m == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(m, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, lacet, 0f);
    }

    static Transform Vide(string nom, Transform parent, Vector3 pos)
    {
        var t = new GameObject(nom).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static void Boite(Transform parent, string nom, Vector3 centre, Vector3 taille, float tangage)
    {
        var t = Vide(nom, parent, centre);
        t.localRotation = Quaternion.Euler(tangage, 0f, 0f);
        t.gameObject.AddComponent<BoxCollider>().size = taille;
    }

    static Transform Chercher(Transform t, string nom) => t.GetComponentsInChildren<Transform>(true).FirstOrDefault(e => e.name == nom);

    // ---------- Matériaux ----------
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

    // Or brillant (Roman, 14/12) : même shader que la palette (aucun coût en plus), métallique et lisse, les
    // chandeliers y font des reflets.
    const string MatOr = "Assets/Modeles/Materiaux/Or_Brillant.mat";
    static Material OrBrillant(Material palette)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatOr);
        if (mat == null) { mat = new Material(palette); AssetDatabase.CreateAsset(mat, MatOr); }
        else mat.CopyPropertiesFromMaterial(palette);
        mat.SetFloat("_Metallic", 0.55f);
        mat.SetFloat("_Glossiness", 0.5f);   // reflets larges (Roman, 14/12)
        mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF"); mat.SetFloat("_SpecularHighlights", 1f);
        mat.DisableKeyword("_GLOSSYREFLECTIONS_OFF"); mat.SetFloat("_GlossyReflections", 1f);
        mat.enableInstancing = palette.enableInstancing;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material Noir()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatNoir);
        if (mat == null) { mat = new Material(Shader.Find("Unlit/Color")); AssetDatabase.CreateAsset(mat, MatNoir); }
        mat.color = Color.black;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Tache de brûlure : blanc (neutre en multiplication) au bord, suie noire au centre, bord déchiqueté.
    static Material Brulure()
    {
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(TexBrulure) == null)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var alea = new System.Random(7);
            float ox = (float)alea.NextDouble() * 50f, oy = (float)alea.NextDouble() * 50f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (n - 1f) * 2f - 1f, v = y / (n - 1f) * 2f - 1f;
                    float ang = Mathf.Atan2(v, u);
                    float bord = 0.62f + 0.22f * Mathf.PerlinNoise(ox + Mathf.Cos(ang) * 2f, oy + Mathf.Sin(ang) * 2f)
                               + 0.1f * Mathf.PerlinNoise(ox + Mathf.Cos(ang) * 6f, oy + Mathf.Sin(ang) * 6f);
                    float d = Mathf.Sqrt(u * u + v * v) / bord;
                    float grain = Mathf.PerlinNoise(ox + u * 5f, oy + v * 5f);
                    float suie = Mathf.Clamp01((1f - d) * 2.2f) * (0.75f + 0.35f * grain);
                    float k = Mathf.Lerp(1f, 0.12f, Mathf.Clamp01(suie));
                    tex.SetPixel(x, y, new Color(k, k * 0.95f, k * 0.9f, 1f));
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(TexBrulure, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(TexBrulure, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(TexBrulure);
            ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatBrulure);
        if (mat == null) { mat = new Material(Shader.Find("Legacy Shaders/Particles/Multiply")); AssetDatabase.CreateAsset(mat, MatBrulure); }
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexBrulure);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
