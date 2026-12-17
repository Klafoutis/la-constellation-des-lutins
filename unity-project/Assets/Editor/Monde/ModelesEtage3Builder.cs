using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Étage 3 : modèles maison des ateliers des gnomes (blender/etage3_modeles.py -> Assets/Modeles/Etage3/{Structure,
// Lumieres, Machines, Decor}). Pour chaque FBX : matériau « texture » -> Palette.mat, « lueur » -> Lueur.mat
// (vitres, feu, arcs, métal en fusion), Read/Write ; puis un prefab dans Assets/Prefabs/Monde/Etage3/<même dossier>
// avec une boîte de collision (sauf ce qui est au ras du sol ou contre un mur) et les lumières : chaudes pour les
// lampes, feux et fonte (qui vacillent), bleues pour les bobines.
// Menu : Monde > Étage 3 > Importer les modèles des ateliers. Relançable (les prefabs sont refaits).
public static class ModelesEtage3Builder
{
    const string Modeles = "Assets/Modeles/Etage3/";
    public const string Prefabs = "Assets/Prefabs/Monde/Etage3/";
    static readonly string[] Dossiers = { "Structure", "Lumieres", "Machines", "Decor", "Vie" };

    // Au ras du sol, contre un mur, ou gérés par leur mécanique : pas de boîte de collision.
    static readonly string[] SansCollision = { "Rail_Cible", "Rails_Wagonnet", "Tapis_Roulant", "Bouche_Vapeur", "Rigole", "Passerelle",
        "Escalier_Effondre", "Plans_Mur", "Ardoise", "Porte_Hangar", "Tuyaux_Mur", "Ampoule_Murale", "Mur_Crible", "Engrenage_Geant",
        "Gravats", "Lingots", "Panier_Village", "Rayonnage_Pivotant", "Couverture_Cassee", "Wagonnet", "Cordages",
        "Vie_Outils_Sol", "Vie_Bougies", "Vie_Papiers", "Vie_Paquetage", "Vie_Corde_Linge", "Vie_Horloge_Murale", "Vie_Outils_Mur",
        "Vie_Etagere_Murale", "Vie_Affiche", "Arbre_Transmission", "Passage_Secret" };

    static readonly Color Chaude = new Color(1f, 0.72f, 0.4f);
    static readonly Color Feu = new Color(1f, 0.5f, 0.2f);
    static readonly Color Arc = new Color(0.45f, 0.8f, 1f);
    static readonly Color Violet = new Color(0.75f, 0.4f, 1f);

    [MenuItem("Monde/Étage 3/Importer les modèles des ateliers")]
    public static void Importer()
    {
        var palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Palette.mat");
        var lueur = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Lueur.mat");
        int n = 0;
        if (!AssetDatabase.IsValidFolder(Prefabs.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/Prefabs/Monde", "Etage3");
        foreach (var dossier in Dossiers)
        {
            if (!AssetDatabase.IsValidFolder(Modeles + dossier)) continue;
            if (!AssetDatabase.IsValidFolder(Prefabs + dossier)) AssetDatabase.CreateFolder(Prefabs.TrimEnd('/'), dossier);
            foreach (var chemin in Directory.GetFiles(Modeles + dossier, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                string nom = Path.GetFileNameWithoutExtension(chemin);
                Reglages(chemin, palette, lueur);
                Prefab(chemin, nom, Prefabs + dossier);
                n++;
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Étage 3 : " + n + " modèles importés, prefabs dans " + Prefabs);
    }

    static void Reglages(string chemin, Material palette, Material lueur)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(chemin);
        imp.globalScale = 1f;
        imp.bakeAxisConversion = true;
        imp.importCameras = false; imp.importLights = false;
        imp.importAnimation = false;
        imp.animationType = ModelImporterAnimationType.None;
        imp.isReadable = true;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "texture"), palette);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "lueur"), lueur);
        imp.SaveAndReimport();
    }

    static void Prefab(string chemin, string nom, string dest)
    {
        var modele = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        var racine = new GameObject(nom);
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modele, racine.transform);
            inst.name = nom + " (modele)";
            bool plat = SansCollision.Contains(nom) && Hauteur(inst) < 0.3f;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                bool brille = r.sharedMaterials.Any(m => m != null && m.name == "Lueur");
                r.shadowCastingMode = plat || brille ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
            if (!SansCollision.Contains(nom))
            {
                var rds = inst.GetComponentsInChildren<Renderer>();
                var b = rds[0].bounds;
                foreach (var r in rds) b.Encapsulate(r.bounds);
                var bc = racine.AddComponent<BoxCollider>();
                bc.center = b.center;
                bc.size = b.size;
            }
            Lumieres(racine, inst, nom);
            Animations(racine, inst, nom);
            PrefabUtility.SaveAsPrefabAsset(racine, dest + "/" + nom + ".prefab");
        }
        finally { Object.DestroyImmediate(racine); }
    }

    static float Hauteur(GameObject inst)
    {
        var rds = inst.GetComponentsInChildren<Renderer>();
        if (rds.Length == 0) return 0f;
        var b = rds[0].bounds;
        foreach (var r in rds) b.Encapsulate(r.bounds);
        return b.size.y;
    }

    // Une lumière au centre des parties lumineuses (lueur), réglée selon le modèle.
    static void Lumieres(GameObject racine, GameObject inst, string nom)
    {
        var lu = inst.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterials.Any(m => m != null && m.name == "Lueur")).ToArray();
        if (lu.Length == 0) return;
        var b = lu[0].bounds;
        foreach (var r in lu) b.Encapsulate(r.bounds);
        var c = b.center - racine.transform.position;
        switch (nom)
        {
            case "Lampadaire": Lumiere(racine, c, Chaude, 2.2f, 7f, true); break;
            case "Ampoule_Murale": Lumiere(racine, c + Vector3.forward * 0.2f, Chaude, 1.8f, 6f, true); break;
            case "Chaudiere": Lumiere(racine, c + Vector3.forward * 0.6f, Feu, 2.6f, 7f, true); break;
            case "Bobine": Lumiere(racine, c, Arc, 2.2f, 7f, false); break;
            case "Rigole": Lumiere(racine, c + Vector3.up * 0.4f, Feu, 1.4f, 4f, true); break;
            case "Creuset": Lumiere(racine, c + Vector3.up * 0.4f, Feu, 1.6f, 5f, true); break;
            case "Marmite_Vapeur": Lumiere(racine, c + Vector3.forward * 0.4f, Feu, 1.2f, 4f, true); break;
            case "Alambic": Lumiere(racine, c, Violet, 0.9f, 3.5f, false); break;
            case "Fioles_Remede": Lumiere(racine, c + Vector3.up * 0.2f, Violet, 0.9f, 3.5f, false); break;
            case "Autel_Etoiles": Lumiere(racine, c + Vector3.up * 0.2f, Chaude, 1.0f, 4f, true); break;
            case "Porte_Hangar": Lumiere(racine, c + Vector3.forward * 3f, new Color(0.75f, 0.85f, 1f), 2.5f, 16f, false); break;
            case "Pupitre_Controle": Lumiere(racine, c + Vector3.up * 0.3f, Chaude, 0.6f, 3f, false); break;
            case "Vie_Feu_Camp": Lumiere(racine, c + Vector3.up * 0.3f, Feu, 1.6f, 5f, true); break;
            case "Vie_Bougies": Lumiere(racine, c + Vector3.up * 0.15f, Chaude, 0.8f, 3f, true); break;
            case "Machine_Vapeur":
                Lumiere(racine, c + Vector3.forward * 0.5f, Feu, 1.8f, 5.5f, true);
                Fumee(racine, c + new Vector3(0f, 2.25f, -0.65f));   // cheminée : 2,25 m au-dessus du foyer, 0,65 m en arrière
                break;
        }
    }

    // Pièces mobiles (enfants nommés dans Blender) et panaches de vapeur : AnimationAtelier.
    static void Animations(GameObject racine, GameObject inst, string nom)
    {
        foreach (var t in inst.GetComponentsInChildren<Transform>(true))
        {
            // Salle des engrenages : machine à vapeur (Volant) -> courroie -> arbre de transmission (Arbre) -> renvoi
            // d'angle -> Poulie -> courroie -> roue moyenne (Roue2) -> grande roue (Roue). Vitesses selon les rayons.
            if (t.name == "Roue") Anime(t, AnimationAtelier.Genre.Rotation, 12f, 0f);
            else if (t.name == "Roue2") Anime(t, AnimationAtelier.Genre.Rotation, -29f, 0f);
            else if (t.name == "Poulie") Anime(t, AnimationAtelier.Genre.Rotation, -38f, 0f);
            else if (t.name == "Arbre") Anime(t, AnimationAtelier.Genre.Rotation, 38f, 0f, true);
            else if (t.name == "Volant") Anime(t, AnimationAtelier.Genre.Rotation, 47f, 0f);
            else if (t.name == "Balancier") Anime(t, AnimationAtelier.Genre.Balancier, 0.5f, 14f);
        }
        Vector3? fumee = null;
        if (nom == "Chaudiere") fumee = new Vector3(0f, 3.15f, 0f);
        else if (nom == "Marmite_Vapeur") fumee = new Vector3(0f, 1.78f, 0f);
        if (fumee.HasValue) Fumee(racine, fumee.Value);
    }

    static void Fumee(GameObject racine, Vector3 pos)
    {
        var f = new GameObject("Fumee");
        f.transform.SetParent(racine.transform, false);
        f.transform.localPosition = pos;
        f.AddComponent<AnimationAtelier>().genre = AnimationAtelier.Genre.Fumee;
    }

    // L'axe est celui où la pièce est la plus mince (épaisseur d'une roue, d'un balancier contre le mur) ; pour un arbre
    // (long), celui où elle est la plus longue.
    static void Anime(Transform t, AnimationAtelier.Genre genre, float vitesse, float amplitude, bool long_ = false)
    {
        var mf = t.GetComponentInChildren<MeshFilter>();
        Vector3 axe = Vector3.forward;
        if (mf != null && mf.sharedMesh != null)
        {
            var e = mf.sharedMesh.bounds.extents;
            var local = long_ ? (e.x >= e.y && e.x >= e.z ? Vector3.right : (e.y >= e.z ? Vector3.up : Vector3.forward))
                              : (e.x <= e.y && e.x <= e.z ? Vector3.right : (e.y <= e.z ? Vector3.up : Vector3.forward));
            axe = t.InverseTransformDirection(mf.transform.TransformDirection(local)).normalized;
        }
        var a = t.gameObject.AddComponent<AnimationAtelier>();
        a.genre = genre; a.axe = axe; a.vitesse = vitesse; a.amplitude = amplitude;
    }

    static void Lumiere(GameObject racine, Vector3 pos, Color c, float intensite, float portee, bool vacille)
    {
        var l = new GameObject("Lumiere").AddComponent<Light>();
        l.transform.SetParent(racine.transform, false);
        l.transform.localPosition = pos;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensite;
        l.range = portee;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.ForcePixel;
        if (vacille) { var fv = l.gameObject.AddComponent<FlammeVacillante>(); fv.amplitude = 0.05f; fv.vitesse = 2f; }
    }
}
