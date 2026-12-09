using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Étage 2 : décors faits par les gobelins (blender/decors_gobelins.py -> Assets/Modeles/Etage2/Decors).
// Pour chaque FBX : matériaux remappés comme à l'étage 1 (palette « texture » -> Palette.mat, « feu » -> Feu.mat, la
// flamme ondulante), puis un prefab dans Assets/Prefabs/Monde/Etage2/Decors : collision en boîte (sauf les planchers,
// où l'on marche) et, pour les feux, une lumière qui vacille au-dessus des flammes.
public static class DecorsEtage2Builder
{
    const string Modeles = "Assets/Modeles/Etage2/Decors";
    const string Prefabs = "Assets/Prefabs/Monde/Etage2/Decors";

    [MenuItem("Monde/Étage 2/Importer les décors des gobelins")]
    public static void Importer()
    {
        var palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Palette.mat");
        // Flamme de l'étage 2 : même shader que Feu.mat, ondulation plus douce (Feu_Etage2.mat, retour de Roman).
        var feu = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Feu_Etage2.mat");
        if (feu == null) feu = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Feu.mat");
        if (!AssetDatabase.IsValidFolder(Prefabs)) Directory.CreateDirectory(Prefabs);

        int n = 0;
        foreach (var chemin in Directory.GetFiles(Modeles, "*.fbx").Select(p => p.Replace('\\', '/')))
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(chemin);
            imp.globalScale = 1f;
            imp.bakeAxisConversion = true;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.importCameras = false; imp.importLights = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "texture"), palette);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "feu"), feu);
            imp.SaveAndReimport();

            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            string nom = Path.GetFileNameWithoutExtension(chemin);
            var racine = new GameObject(nom);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modele, racine.transform);
            inst.name = nom + " (modele)";
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = r.name == "Flammes" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;

            // Collision : boîte autour du décor (sans les flammes) ; on marche sur les planchers.
            if (!nom.StartsWith("Plancher"))
            {
                var rds = inst.GetComponentsInChildren<Renderer>().Where(r => r.name != "Flammes").ToArray();
                var b = rds[0].bounds;
                foreach (var r in rds) b.Encapsulate(r.bounds);
                var bc = racine.AddComponent<BoxCollider>();
                bc.center = b.center;
                bc.size = b.size;
            }

            // Feux : lumière orangée qui vacille, juste au-dessus des flammes.
            var foyer = inst.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Feu");
            if (foyer != null)
            {
                bool torche = nom.StartsWith("Torche");
                var l = new GameObject("Lumiere du feu").AddComponent<Light>();
                l.transform.SetParent(racine.transform, false);
                l.transform.position = foyer.position + Vector3.up * (torche ? 0.5f : 0.8f);
                l.type = LightType.Point;
                l.color = new Color(1f, 0.56f, 0.24f);
                l.intensity = torche ? 2.4f : 3.2f;
                l.range = torche ? 6.5f : 8.5f;
                l.shadows = LightShadows.None;
                var fv = l.gameObject.AddComponent<FlammeVacillante>();
                fv.amplitude = 0.07f; fv.vitesse = 2.5f;
            }

            PrefabUtility.SaveAsPrefabAsset(racine, Prefabs + "/" + nom + ".prefab");
            Object.DestroyImmediate(racine);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Décors des gobelins : " + n + " prefabs dans " + Prefabs);
    }
}
