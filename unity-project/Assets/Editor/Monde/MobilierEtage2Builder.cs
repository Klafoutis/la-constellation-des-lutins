using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Étage 2 : modèles maison du 9/12 (blender/etage2_reparations.py, etage2_mobilier.py, etage2_vivant.py), copiés dans
// Assets/Modeles/Etage2/{Reparations, Mobilier, Vivant}. Pour chaque FBX : matériau « texture » -> Palette.mat,
// « lueur » -> Lueur.mat (palette qui brille : chapeaux des champignons, braises, vitres des lanternes), puis un prefab
// dans Assets/Prefabs/Monde/Etage2/<même dossier> avec une boîte de collision (sauf ce qui est au ras du sol) et les
// petites lumières : cyan pour les champignons, orange qui vacille pour les braises et les lanternes.
// Le rat et le piège gardent leurs animations (rig Generic) et reçoivent un Animator.
public static class MobilierEtage2Builder
{
    const string Modeles = "Assets/Modeles/Etage2/";
    const string Prefabs = "Assets/Prefabs/Monde/Etage2/";
    const string CheminLueur = "Assets/Modeles/Materiaux/Lueur.mat";
    static readonly string[] Dossiers = { "Reparations", "Mobilier", "Vivant" };

    // Au ras du sol ou traversables : pas de collision.
    static readonly string[] SansCollision = { "Rapiecage_Sol", "Flaque_Bouillon", "Plancher_Vide", "Piege", "Trou_Souris", "Porte", "Rat",
        "Tapis_Tache", "Gouffre_Pont", "Pont_Suspendu", "Tapisserie_Arrivee", "Tapisserie_Conquete", "Tapisserie_Butin",
        "Tapisserie_Longue_A", "Tapisserie_Longue_B", "Peau_Ours", "Ordures_Sol", "Paillasse" };
    static readonly string[] BouclesRat = { "Attente", "Course", "Fuite", "Combat" };

    [MenuItem("Monde/Étage 2/Importer les modèles maison (réparations, mobilier, rat, champignons)")]
    public static void Importer()
    {
        var palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Palette.mat");
        var lueur = Lueur(palette);
        int n = 0;
        foreach (var dossier in Dossiers)
        {
            string dest = Prefabs + dossier;
            if (!AssetDatabase.IsValidFolder(dest)) AssetDatabase.CreateFolder(Prefabs.TrimEnd('/'), dossier);
            foreach (var chemin in Directory.GetFiles(Modeles + dossier, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                string nom = Path.GetFileNameWithoutExtension(chemin);
                Importer(chemin, nom, palette, lueur);
                Prefab(chemin, nom, dest);
                n++;
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Modèles maison de l'étage 2 : " + n + " prefabs dans " + Prefabs + "{" + string.Join(", ", Dossiers) + "}");
    }

    static Material Lueur(Material palette)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(CheminLueur);
        if (m == null)
        {
            m = new Material(palette);
            AssetDatabase.CreateAsset(m, CheminLueur);
        }
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        m.SetFloat("_Lueur", 1.6f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Importer(string chemin, string nom, Material palette, Material lueur)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(chemin);
        imp.globalScale = 1f;
        imp.bakeAxisConversion = true;
        imp.importCameras = false; imp.importLights = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "texture"), palette);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "lueur"), lueur);

        bool anime = nom == "Rat" || nom == "Piege";
        imp.importAnimation = anime;
        imp.animationType = anime ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        if (anime)
        {
            imp.SaveAndReimport();      // pour que defaultClipAnimations lise le fichier en Generic
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.name.Substring(c.name.IndexOf('|') + 1);
                c.loopTime = nom == "Rat" && BouclesRat.Contains(c.name);
            }
            imp.clipAnimations = clips;
        }
        imp.SaveAndReimport();
    }

    static void Prefab(string chemin, string nom, string dest)
    {
        var modele = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        var racine = new GameObject(nom);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(modele, racine.transform);
        inst.name = nom + " (modele)";
        bool plat = nom == "Rapiecage_Sol" || nom == "Flaque_Bouillon" || nom == "Trou_Souris";
        // Rapiéçage : plus de plaque noire de « trou » sous les planches (retour de Roman du 11/12).
        if (nom == "Rapiecage_Sol")
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (t.name == "Trou") t.gameObject.SetActive(false);
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = plat ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;

        // Tas d'ordures : on le gravit (retour de Roman du 10/12) : collision au maillage de la butte seule.
        if (nom == "Tas_Ordures")
        {
            var butte = inst.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Tas");
            butte.gameObject.AddComponent<MeshCollider>().sharedMesh = butte.sharedMesh;
        }
        else if (!SansCollision.Contains(nom))
        {
            var rds = inst.GetComponentsInChildren<Renderer>();
            var b = rds[0].bounds;
            foreach (var r in rds) b.Encapsulate(r.bounds);
            var bc = racine.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = b.size;
        }

        // Lumières : champignons cyan (fixe), braises et lanternes orange (vacille).
        if (nom.StartsWith("Touffe"))
        {
            float k = nom.EndsWith("Grande") ? 1f : nom.EndsWith("Moyenne") ? 0.8f : 0.6f;
            Lumiere(racine, "Lumiere des champignons", new Vector3(0f, 0.7f, 0f), new Color(0.35f, 0.9f, 1f), 1.4f * k, 5f * k, false);
        }
        else if (nom == "Chaudron")
            Lumiere(racine, "Lumiere des braises", Centre(inst, "Braises") + Vector3.up * 0.4f, new Color(1f, 0.5f, 0.2f), 2f, 6f, true);
        else if (nom.StartsWith("Lanterne"))
            Lumiere(racine, "Lumiere de la lanterne", Centre(inst, "Vitres"), new Color(1f, 0.65f, 0.3f), 1.6f, 5.5f, true);

        // Rat et piège : Animator sur le modèle.
        if (nom == "Rat" || nom == "Piege")
            inst.AddComponent<Animator>().runtimeAnimatorController = Controleur(chemin, nom);

        PrefabUtility.SaveAsPrefabAsset(racine, dest + "/" + nom + ".prefab");
        Object.DestroyImmediate(racine);
    }

    static Vector3 Centre(GameObject inst, string enfant)
    {
        var t = inst.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name == enfant);
        return t != null ? t.bounds.center - inst.transform.parent.position : Vector3.up;
    }

    static void Lumiere(GameObject racine, string nom, Vector3 pos, Color c, float intensite, float portee, bool vacille)
    {
        var l = new GameObject(nom).AddComponent<Light>();
        l.transform.SetParent(racine.transform, false);
        l.transform.localPosition = pos;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensite;
        l.range = portee;
        l.shadows = LightShadows.None;
        if (vacille) { var fv = l.gameObject.AddComponent<FlammeVacillante>(); fv.amplitude = 0.07f; fv.vitesse = 2.5f; }
    }

    // Rat : un état par clip, lancés par script (Animator.CrossFade) ; Attente par défaut.
    // Piège : « Ouvert » (vide) par défaut, puis « Fermeture » (reste fermé à la fin).
    static AnimatorController Controleur(string fbx, string nom)
    {
        string chemin = Modeles + (nom == "Rat" ? "Vivant/" : "Mobilier/") + nom + ".controller";
        AssetDatabase.DeleteAsset(chemin);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(chemin);
        var sm = ac.layers[0].stateMachine;
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
        if (nom == "Piege")
        {
            sm.defaultState = sm.AddState("Ouvert");
            sm.AddState("Fermeture").motion = clips.FirstOrDefault();
        }
        else
        {
            foreach (var c in clips)
            {
                var s = sm.AddState(c.name);
                s.motion = c;
                if (c.name == "Attente") sm.defaultState = s;
            }
        }
        return ac;
    }
}
