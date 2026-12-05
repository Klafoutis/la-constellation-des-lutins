using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Modèle de porte double de l'étage 1 (tour ancestrale) : deux battants de planches épaisses, bandes et clous de
// fer, charnières, anneau de tirage et petite grille à barreaux par où l'on voit de l'autre côté.
// Chaque battant est un seul mesh (sous-meshes bois clair, bois sombre, fer), pivot à sa charnière.
// Sortie : Assets/Prefabs/Monde/Etage1/Porte_double.prefab (+ meshes et matériaux à côté). Menu « Monde > Créer
// le modèle de porte double (étage 1) » : reconstruit le modèle (le prefab garde son GUID, l'habillage aussi).
public static class PorteDoubleBuilder
{
    const string Dossier = "Assets/Prefabs/Monde/Etage1";
    public const string CheminPrefab = Dossier + "/Porte_double.prefab";
    const string CheminMeshes = Dossier + "/Porte_double_meshes.asset";

    // Dimensions d'un battant (m)
    const float L = 1.22f;  // largeur (de la charnière au milieu de la porte)
    const float H = 2.4f;   // hauteur
    const float E = 0.12f;  // épaisseur des planches
    const int Planches = 4;

    [MenuItem("Monde/Créer le modèle de porte double (étage 1)")]
    public static GameObject Creer()
    {
        System.IO.Directory.CreateDirectory(Dossier);
        var mats = new[]
        {
            Materiau("Porte_BoisClair", new Color(0.45f, 0.29f, 0.16f), 0f, 0.15f),
            Materiau("Porte_BoisSombre", new Color(0.35f, 0.21f, 0.11f), 0f, 0.12f),
            Materiau("Porte_Fer", new Color(0.17f, 0.17f, 0.19f), 0.6f, 0.35f),
        };
        var meshG = Battant(+1, "Battant G");
        var meshD = Battant(-1, "Battant D");
        var ancien = AssetDatabase.LoadAssetAtPath<Mesh>(CheminMeshes);
        if (ancien != null) AssetDatabase.DeleteAsset(CheminMeshes);
        AssetDatabase.CreateAsset(meshG, CheminMeshes);
        AssetDatabase.AddObjectToAsset(meshD, CheminMeshes);

        var racine = new GameObject("Porte double");
        try
        {
            Monter(racine.transform, "Battant G", new Vector3(-L, 0f, 0f), meshG, mats, +1);
            Monter(racine.transform, "Battant D", new Vector3(L, 0f, 0f), meshD, mats, -1);
            var prefab = PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
            AssetDatabase.SaveAssets();
            Debug.Log("Modèle de porte double : " + CheminPrefab);
            return prefab;
        }
        finally { Object.DestroyImmediate(racine); }
    }

    static void Monter(Transform racine, string nom, Vector3 charniere, Mesh mesh, Material[] mats, int s)
    {
        var b = new GameObject(nom);
        b.transform.SetParent(racine, false);
        b.transform.localPosition = charniere;
        b.AddComponent<MeshFilter>().sharedMesh = mesh;
        b.AddComponent<MeshRenderer>().sharedMaterials = mats;
        var c = b.AddComponent<BoxCollider>();
        c.center = new Vector3(s * L * 0.5f, H * 0.5f, 0f);
        c.size = new Vector3(L, H, E + 0.06f);
    }

    // s = +1 : le battant part de la charnière vers +x ; s = -1 : vers -x.
    static Mesh Battant(int s, string nom)
    {
        var pieces = new List<(Vector3 c, Vector3 t, int m)>();
        void Boite(float x0, float x1, float y0, float y1, float z, float ep, int m)
        {
            float a = s * x0, b = s * x1;
            pieces.Add((new Vector3((a + b) * 0.5f, (y0 + y1) * 0.5f, z), new Vector3(Mathf.Abs(b - a), y1 - y0, ep), m));
        }

        // Fenêtre à grille dans la 3e planche (vers le milieu de la porte).
        float pw = L / Planches;
        int kFen = Planches - 2;
        float fx0 = kFen * pw, fx1 = fx0 + pw, fy0 = 1.48f, fy1 = 1.9f;

        // Planches, couleurs alternées ; légère différence de hauteur en haut pour un aspect fait main.
        for (int k = 0; k < Planches; k++)
        {
            float x0 = k * pw + 0.004f, x1 = (k + 1) * pw - 0.004f;
            float haut = H - (k % 2 == 0 ? 0f : 0.03f);
            int m = k % 2;
            if (k == kFen)
            {
                Boite(x0, x1, 0.02f, fy0, 0f, E, m);
                Boite(x0, x1, fy1, haut, 0f, E, m);
            }
            else Boite(x0, x1, 0.02f, haut, 0f, E, m);
        }
        // Joints entre les planches (fond sombre, ne laisse pas passer la lumière).
        Boite(0.01f, L - 0.01f, 0.03f, fy0 - 0.01f, 0f, E * 0.6f, 1);
        Boite(0.01f, fx0, fy0 - 0.01f, H - 0.04f, 0f, E * 0.6f, 1);
        Boite(fx1, L - 0.01f, fy0 - 0.01f, H - 0.04f, 0f, E * 0.6f, 1);
        Boite(fx0, fx1, fy1, H - 0.04f, 0f, E * 0.6f, 1);

        // Cadre et barreaux de la grille.
        float ef = E + 0.04f;
        Boite(fx0 - 0.02f, fx1 + 0.02f, fy0 - 0.03f, fy0, 0f, ef, 2);
        Boite(fx0 - 0.02f, fx1 + 0.02f, fy1, fy1 + 0.03f, 0f, ef, 2);
        Boite(fx0 - 0.02f, fx0 + 0.01f, fy0, fy1, 0f, ef, 2);
        Boite(fx1 - 0.01f, fx1 + 0.02f, fy0, fy1, 0f, ef, 2);
        for (int i = 1; i <= 2; i++)
        {
            float x = fx0 + (fx1 - fx0) * i / 3f;
            Boite(x - 0.012f, x + 0.012f, fy0, fy1, 0f, 0.03f, 2);
        }
        Boite(fx0, fx1, (fy0 + fy1) * 0.5f - 0.01f, (fy0 + fy1) * 0.5f + 0.01f, 0f, 0.03f, 2);

        // Bandes de fer, clous et charnières.
        foreach (float y in new[] { 0.32f, 1.2f, 2.1f })
        {
            Boite(0f, L - 0.03f, y - 0.055f, y + 0.055f, 0f, E + 0.03f, 2);
            for (float x = 0.12f; x < L - 0.06f; x += 0.22f)
                Boite(x - 0.022f, x + 0.022f, y - 0.022f, y + 0.022f, 0f, E + 0.06f, 2);
            Boite(-0.05f, 0.03f, y - 0.11f, y + 0.11f, 0f, 0.08f, 2); // nœud de charnière
        }
        // Anneau de tirage (des deux côtés), près du milieu de la porte.
        float ax = L - 0.2f, ay = 1.0f, r = 0.09f, f = 0.02f;
        for (int cote = -1; cote <= 1; cote += 2)
        {
            float z = cote * (E * 0.5f + 0.03f);
            Boite(ax - 0.05f, ax + 0.05f, ay + 0.04f, ay + 0.14f, cote * (E * 0.5f + 0.01f), 0.02f, 2); // platine
            Boite(ax - r, ax + r, ay - r - f, ay - r + f, z, 0.025f, 2);
            Boite(ax - r, ax + r, ay + r - f, ay + r + f, z, 0.025f, 2);
            Boite(ax - r - f, ax - r + f, ay - r, ay + r, z, 0.025f, 2);
            Boite(ax + r - f, ax + r + f, ay - r, ay + r, z, 0.025f, 2);
        }

        // Un mesh par matériau, puis un mesh à sous-meshes.
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var parMat = new List<CombineInstance>[3];
        for (int i = 0; i < 3; i++) parMat[i] = new List<CombineInstance>();
        foreach (var (c, t, m) in pieces)
            parMat[m].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(c, Quaternion.identity, t) });
        var sous = new CombineInstance[3];
        for (int i = 0; i < 3; i++)
        {
            var mi = new Mesh();
            mi.CombineMeshes(parMat[i].ToArray(), true, true);
            sous[i] = new CombineInstance { mesh = mi, transform = Matrix4x4.identity };
        }
        var mesh = new Mesh { name = nom };
        mesh.CombineMeshes(sous, false, false);
        mesh.RecalculateBounds();
        return mesh;
    }

    static Material Materiau(string nom, Color c, float metal, float lisse)
    {
        string chemin = "Assets/Materials/Monde/" + nom + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m != null) return m;
        System.IO.Directory.CreateDirectory("Assets/Materials/Monde");
        m = new Material(Shader.Find("Standard")) { color = c };
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Glossiness", lisse);
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }
}
