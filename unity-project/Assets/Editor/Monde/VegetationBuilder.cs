using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Végétation low poly de l'étage 1 (tour ancestrale envahie par la mousse), générée par le code dans le style
// KayKit (facettes, couleurs unies) : touffes d'herbe, fougères, plaques de mousse, champignons, fleurs jaunes,
// lierre qui pend des murs. Chaque modèle : un mesh (sous-meshes par couleur), origine au pied (au sommet pour
// le lierre, qui pend vers -y, feuilles vers +z), sans collider.
// Sortie : Assets/Prefabs/Monde/Etage1/Vegetation/*.prefab, meshes dans Vegetation_meshes.asset, matériaux dans
// Assets/Materials/Monde/Vegetation_*.mat. Menu « Monde > Créer la végétation (étage 1) » : reconstruit tout.
public static class VegetationBuilder
{
    const string Dossier = "Assets/Prefabs/Monde/Etage1/Vegetation";
    const string CheminMeshes = Dossier + "/Vegetation_meshes.asset";

    static readonly (string nom, Color c)[] Couleurs =
    {
        ("Vert", new Color(0.3f, 0.52f, 0.2f)),
        ("VertSombre", new Color(0.15f, 0.31f, 0.13f)),
        ("VertClair", new Color(0.52f, 0.68f, 0.27f)),
        ("Creme", new Color(0.86f, 0.8f, 0.66f)),
        ("Brun", new Color(0.52f, 0.31f, 0.16f)),
        ("Rouge", new Color(0.72f, 0.2f, 0.13f)),
        ("Jaune", new Color(1f, 0.83f, 0.22f)),
        ("Orange", new Color(0.95f, 0.56f, 0.16f)),
        ("Racine", new Color(0.29f, 0.2f, 0.13f)),
    };
    const int Vert = 0, VertSombre = 1, VertClair = 2, Creme = 3, Brun = 4, Rouge = 5, Jaune = 6, Orange = 7, Racine = 8;

    public class Resultat
    {
        public List<GameObject> sol = new List<GameObject>(), piedDeMur = new List<GameObject>(), lierres = new List<GameObject>();
    }

    // Végétation de l'abandon (à part, pour ne pas toucher aux modèles déjà faits) : racines qui sortent du pied
    // des murs, mousse plaquée au bas des murs, mousse qui déborde du dessus des murs, herbes dans les joints
    // des dalles, rideaux de lierre. Meshes dans Vegetation_abandon_meshes.asset.
    public class ResultatAbandon
    {
        public List<GameObject> racines = new List<GameObject>(), moussesMurales = new List<GameObject>(), moussesCrete = new List<GameObject>(),
                                fissures = new List<GameObject>(), lierresRideau = new List<GameObject>();
    }

    const string CheminMeshesAbandon = Dossier + "/Vegetation_abandon_meshes.asset";

    [MenuItem("Monde/Créer la végétation d'abandon (étage 1)")]
    public static void MenuAbandon() => CreerAbandon();

    public static ResultatAbandon CreerAbandon()
    {
        System.IO.Directory.CreateDirectory(Dossier);
        var mats = new Material[Couleurs.Length];
        for (int i = 0; i < mats.Length; i++) mats[i] = Materiau("Vegetation_" + Couleurs[i].nom, Couleurs[i].c);
        var res = new ResultatAbandon();
        var modeles = new List<(string nom, Mesh mesh, int[] subs, List<GameObject> dest)>();
        void Ajouter(string nom, Constructeur b, List<GameObject> dest) { var (m, s) = b.Construire(nom); modeles.Add((nom, m, s, dest)); }
        for (int v = 0; v < 3; v++) Ajouter("Racines_" + (char)('A' + v), Racines(new System.Random(131 + v)), res.racines);
        for (int v = 0; v < 3; v++) Ajouter("Mousse_Murale_" + (char)('A' + v), MousseMurale(new System.Random(151 + v)), res.moussesMurales);
        for (int v = 0; v < 3; v++) Ajouter("Mousse_Crete_" + (char)('A' + v), MousseCrete(new System.Random(171 + v)), res.moussesCrete);
        for (int v = 0; v < 3; v++) Ajouter("Fissure_" + (char)('A' + v), Fissure(new System.Random(191 + v)), res.fissures);
        for (int v = 0; v < 2; v++) Ajouter("Lierre_Rideau_" + (char)('A' + v), Lierre(new System.Random(211 + v), 5, 9, 0.8f, 0.9f), res.lierresRideau);

        if (AssetDatabase.LoadAssetAtPath<Object>(CheminMeshesAbandon) != null) AssetDatabase.DeleteAsset(CheminMeshesAbandon);
        AssetDatabase.CreateAsset(modeles[0].mesh, CheminMeshesAbandon);
        for (int i = 1; i < modeles.Count; i++) AssetDatabase.AddObjectToAsset(modeles[i].mesh, CheminMeshesAbandon);
        foreach (var (nom, mesh, subs, dest) in modeles)
        {
            var go = new GameObject(nom);
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                var m = new Material[subs.Length];
                for (int i = 0; i < subs.Length; i++) m[i] = mats[subs[i]];
                r.sharedMaterials = m;
                // Seules les racines (en relief) portent une ombre ; mousses et herbes sont plaquées.
                r.shadowCastingMode = dest == res.racines ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                dest.Add(PrefabUtility.SaveAsPrefabAsset(go, Dossier + "/" + nom + ".prefab"));
            }
            finally { Object.DestroyImmediate(go); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Végétation d'abandon de l'étage 1 : {modeles.Count} modèles dans {Dossier}");
        return res;
    }

    [MenuItem("Monde/Créer la végétation (étage 1)")]
    public static void Menu() => Creer();

    public static Resultat Creer()
    {
        System.IO.Directory.CreateDirectory(Dossier);
        var mats = new Material[Couleurs.Length];
        for (int i = 0; i < mats.Length; i++) mats[i] = Materiau("Vegetation_" + Couleurs[i].nom, Couleurs[i].c);

        var modeles = new List<(string nom, Mesh mesh, int[] subs, int cat)>(); // cat : 0 sol, 1 pied de mur, 2 lierre
        void Ajouter(string nom, Constructeur b, int cat) { var (m, s) = b.Construire(nom); modeles.Add((nom, m, s, cat)); }
        for (int v = 0; v < 3; v++) Ajouter("Herbe_" + (char)('A' + v), Herbe(new System.Random(11 + v)), 0);
        for (int v = 0; v < 3; v++) Ajouter("Mousse_" + (char)('A' + v), Mousse(new System.Random(31 + v)), 0);
        for (int v = 0; v < 2; v++) Ajouter("Fleurs_" + (char)('A' + v), Fleurs(new System.Random(51 + v)), 0);
        for (int v = 0; v < 3; v++) Ajouter("Fougere_" + (char)('A' + v), Fougere(new System.Random(71 + v)), 1);
        Ajouter("Champignons_A", Champignons(new System.Random(91), Brun), 1);
        Ajouter("Champignons_B", Champignons(new System.Random(92), Rouge), 1);
        Ajouter("Champignons_C", Champignons(new System.Random(93), Creme), 1);
        for (int v = 0; v < 3; v++) Ajouter("Lierre_" + (char)('A' + v), Lierre(new System.Random(111 + v)), 2);

        if (AssetDatabase.LoadAssetAtPath<Object>(CheminMeshes) != null) AssetDatabase.DeleteAsset(CheminMeshes);
        AssetDatabase.CreateAsset(modeles[0].mesh, CheminMeshes);
        for (int i = 1; i < modeles.Count; i++) AssetDatabase.AddObjectToAsset(modeles[i].mesh, CheminMeshes);

        var res = new Resultat();
        foreach (var (nom, mesh, subs, cat) in modeles)
        {
            var go = new GameObject(nom);
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                var m = new Material[subs.Length];
                for (int i = 0; i < subs.Length; i++) m[i] = mats[subs[i]];
                r.sharedMaterials = m;
                r.shadowCastingMode = cat == 1 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, Dossier + "/" + nom + ".prefab");
                (cat == 0 ? res.sol : cat == 1 ? res.piedDeMur : res.lierres).Add(prefab);
            }
            finally { Object.DestroyImmediate(go); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Végétation de l'étage 1 : {modeles.Count} modèles dans {Dossier}");
        return res;
    }

    // ---------- Modèles ----------

    static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    static Constructeur Herbe(System.Random r)
    {
        var b = new Constructeur { versLeHaut = 0.6f }; // éclairée comme le sol
        int n = r.Next(9, 15);
        for (int i = 0; i < n; i++)
        {
            float ang = R(r, 0f, Mathf.PI * 2f), d = R(r, 0f, 0.14f);
            var p = new Vector3(Mathf.Cos(ang) * d, 0f, Mathf.Sin(ang) * d);
            float h = R(r, 0.18f, 0.42f), w = R(r, 0.035f, 0.06f), yaw = R(r, 0f, Mathf.PI * 2f);
            var cote = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * (w * 0.5f);
            var penche = new Vector3(p.x, 0f, p.z).normalized * R(r, 0.04f, 0.14f) + new Vector3(R(r, -0.03f, 0.03f), 0f, R(r, -0.03f, 0.03f));
            var milieu = p + Vector3.up * (h * 0.55f) + penche * 0.4f;
            var pointe = p + Vector3.up * h + penche;
            int s = r.NextDouble() < 0.6 ? Vert : (r.NextDouble() < 0.5 ? VertClair : VertSombre);
            b.Quad(p - cote, p + cote, milieu + cote * 0.6f, milieu - cote * 0.6f, s, true);
            b.Tri(milieu - cote * 0.6f, milieu + cote * 0.6f, pointe, s, true);
        }
        return b;
    }

    static Constructeur Mousse(System.Random r)
    {
        var b = new Constructeur();
        int n = r.Next(5, 10);
        for (int i = 0; i < n; i++)
        {
            float ang = R(r, 0f, Mathf.PI * 2f), d = R(r, 0f, 0.42f);
            var c = new Vector3(Mathf.Cos(ang) * d, -0.01f, Mathf.Sin(ang) * d);
            float rx = R(r, 0.12f, 0.32f);
            int s = i == 0 ? VertSombre : (r.NextDouble() < 0.5 ? Vert : (r.NextDouble() < 0.5 ? VertSombre : VertClair));
            b.Dome(c, rx, R(r, 0.035f, 0.1f), rx * R(r, 0.7f, 1.1f), 7, 3, s, r);
        }
        return b;
    }

    static Constructeur Fleurs(System.Random r)
    {
        var b = new Constructeur();
        int n = r.Next(4, 7);
        for (int i = 0; i < n; i++)
        {
            float ang = R(r, 0f, Mathf.PI * 2f), d = R(r, 0.02f, 0.18f);
            var p = new Vector3(Mathf.Cos(ang) * d, 0f, Mathf.Sin(ang) * d);
            float h = R(r, 0.14f, 0.3f);
            var haut = p + Vector3.up * h + new Vector3(R(r, -0.03f, 0.03f), 0f, R(r, -0.03f, 0.03f));
            var c = new Vector3(0.008f, 0f, 0f);
            b.Quad(p - c, p + c, haut + c, haut - c, Vert, true);
            // Feuille à mi-tige
            var f = p + Vector3.up * (h * 0.35f);
            b.Tri(f, f + new Vector3(R(r, -0.08f, 0.08f), 0.04f, R(r, -0.08f, 0.08f)), f + Vector3.up * 0.05f, VertClair, true);
            // Corolle : 5 pétales autour d'un cœur
            float rot = R(r, 0f, Mathf.PI * 2f), rp = R(r, 0.035f, 0.05f);
            for (int k = 0; k < 5; k++)
            {
                float a0 = rot + k * Mathf.PI * 0.4f, a1 = a0 + Mathf.PI * 0.2f, am = a0 + Mathf.PI * 0.1f;
                var q0 = haut + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (rp * 0.3f);
                var q1 = haut + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * (rp * 0.3f);
                var bout = haut + new Vector3(Mathf.Cos(am), 0.15f, Mathf.Sin(am)) * rp;
                b.Tri(q0, bout, q1, Jaune, true);
            }
            b.Dome(haut, 0.012f, 0.01f, 0.012f, 5, 1, Orange, null);
        }
        return b;
    }

    static Constructeur Fougere(System.Random r)
    {
        var b = new Constructeur();
        int n = r.Next(6, 9);
        float L0 = R(r, 0.45f, 0.65f);
        for (int i = 0; i < n; i++)
        {
            float ang = i * Mathf.PI * 2f / n + R(r, -0.25f, 0.25f), L = L0 * R(r, 0.8f, 1.15f);
            var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            var perp = new Vector3(-dir.z, 0f, dir.x);
            int segs = 6, s = r.NextDouble() < 0.7 ? Vert : VertClair;
            Vector3 Point(float t) => dir * (L * t) + Vector3.up * (L * 0.55f * Mathf.Sin(Mathf.PI * t * 0.75f)) + Vector3.up * 0.02f;
            for (int k = 0; k < segs; k++)
            {
                float t0 = (float)k / segs, t1 = (float)(k + 1) / segs;
                var a = Point(t0); var c = Point(t1);
                float w = 0.11f * (1f - t0 * 0.8f);
                var m = (a + c) * 0.5f + Vector3.down * 0.02f;
                b.Tri(a, m + perp * w, c, s, true);
                b.Tri(a, c, m - perp * w, s, true);
            }
        }
        return b;
    }

    static Constructeur Champignons(System.Random r, int chapeau)
    {
        var b = new Constructeur();
        int n = r.Next(3, 6);
        for (int i = 0; i < n; i++)
        {
            float ang = R(r, 0f, Mathf.PI * 2f), d = i == 0 ? 0f : R(r, 0.06f, 0.18f);
            var p = new Vector3(Mathf.Cos(ang) * d, 0f, Mathf.Sin(ang) * d);
            float k = i == 0 ? 1f : R(r, 0.45f, 0.8f);
            float h = 0.17f * k, rp = 0.03f * k, rc = 0.1f * k;
            b.Cylindre(p, rp, h, 6, Creme);
            b.Dome(p + Vector3.up * (h - 0.01f), rc, 0.07f * k, rc, 7, 2, chapeau, null);
        }
        return b;
    }

    // Rideau (abandon) : plus de brins, plus large, touffe du haut plus étendue.
    static Constructeur Lierre(System.Random r, int brinsMin = 2, int brinsMax = 5, float largeur = 0.4f, float largeurTouffe = 0.55f)
    {
        var b = new Constructeur();
        int brins = r.Next(brinsMin, brinsMax);
        for (int i = 0; i < brins; i++)
        {
            float x0 = R(r, -largeur, largeur), L = R(r, 1.1f, 2.4f), phase = R(r, 0f, 6f), z = 0.02f;
            int seg = Mathf.CeilToInt(L / 0.12f);
            Vector3 P(float y) => new Vector3(x0 + 0.07f * Mathf.Sin(phase + y * 4.5f), -y, z);
            for (int k = 0; k < seg; k++)
            {
                float y0 = L * k / seg, y1 = L * (k + 1) / seg;
                var a = P(y0); var c = P(y1);
                var e = new Vector3(0.012f, 0f, 0f);
                b.Quad(a - e, a + e, c + e, c - e, VertSombre, true);
                // Feuilles alternées (losanges), plus denses en haut
                if (r.NextDouble() < 0.85 - 0.3f * k / seg)
                {
                    float cote = k % 2 == 0 ? 1f : -1f, t = R(r, 0.06f, 0.1f);
                    var f = a + new Vector3(cote * t * 0.6f, -0.02f, 0.01f);
                    int s = r.NextDouble() < 0.6 ? Vert : (r.NextDouble() < 0.5 ? VertClair : VertSombre);
                    b.Quad(a + new Vector3(0, 0, 0.012f), f + new Vector3(cote * t * 0.2f, t * 0.45f, 0.01f),
                           f + new Vector3(cote * t * 0.6f, 0f, 0.015f), f + new Vector3(0f, -t * 0.45f, 0.01f), s, true);
                }
            }
        }
        // Touffe de feuilles en haut, le long du sommet du mur
        int touffe = Mathf.RoundToInt(8f * largeurTouffe / 0.55f);
        for (int i = 0; i < touffe; i++)
        {
            var c = new Vector3(R(r, -largeurTouffe, largeurTouffe), R(r, -0.25f, 0f), 0.03f);
            float t = R(r, 0.07f, 0.12f);
            int s = r.NextDouble() < 0.5 ? Vert : VertSombre;
            b.Quad(c + new Vector3(-t, 0, 0), c + new Vector3(0, t, 0.01f), c + new Vector3(t, 0, 0), c + new Vector3(0, -t, 0.01f), s, true);
        }
        return b;
    }

    // ---------- Abandon ----------

    // Racines épaisses qui sortent du mur (plan z = 0) à mi-hauteur, descendent le long de la pierre et rampent
    // sur le sol vers +z en s'amincissant, à demi enfouies entre les dalles. Origine au pied du mur.
    static Constructeur Racines(System.Random r)
    {
        var b = new Constructeur();
        int brins = r.Next(2, 4);
        for (int i = 0; i < brins; i++)
        {
            float x0 = R(r, -0.45f, 0.45f), hMur = R(r, 0.35f, 1.1f), L = R(r, 0.45f, 0.95f), derive = R(r, -0.35f, 0.35f);
            float r0 = R(r, 0.035f, 0.06f), phase = R(r, 0f, 6f);
            const float a = 0.45f; // part du brin sur le mur
            Vector3 P(float t)
            {
                float ondule = 0.05f * Mathf.Sin(phase + t * 9f);
                if (t < a)
                {
                    float s = t / a;
                    return new Vector3(x0 + ondule, hMur * (1f - s) + 0.03f * s, 0.02f + 0.05f * s * s);
                }
                float u = (t - a) / (1f - a);
                return new Vector3(x0 + derive * u + ondule, 0.025f + 0.025f * Mathf.Sin(Mathf.PI * u * 2f), 0.07f + L * u);
            }
            var pts = new List<Vector3>();
            var rayons = new List<float>();
            const int segs = 12;
            for (int k = 0; k <= segs; k++) { float t = (float)k / segs; pts.Add(P(t)); rayons.Add(r0 * (1f - 0.8f * t)); }
            b.Tube(pts, rayons, 5, Racine);
            // Radicelles qui partent de côté sur le sol
            int n = r.Next(1, 3);
            for (int j = 0; j < n; j++)
            {
                float t = R(r, a + 0.1f, 0.85f);
                var o = P(t);
                float cote = r.NextDouble() < 0.5 ? -1f : 1f, l = R(r, 0.15f, 0.3f), rr = r0 * (1f - 0.8f * t) * 0.6f;
                b.Tube(new List<Vector3> { o, o + new Vector3(cote * l * 0.6f, 0.01f, l * 0.4f), o + new Vector3(cote * l, -0.01f, l * 0.6f) },
                       new List<float> { rr, rr * 0.6f, rr * 0.2f }, 4, Racine);
            }
            // Un peu de mousse là où la racine sort du mur
            b.orient = Quaternion.Euler(90f, 0f, 0f);
            b.Dome(new Vector3(x0, hMur * 0.85f, 0f), R(r, 0.08f, 0.13f), 0.03f, R(r, 0.07f, 0.12f), 6, 1, VertSombre, r);
            b.orient = Quaternion.identity;
        }
        return b;
    }

    // Mousse humide plaquée au bas d'un mur (plan z = 0, face vers +z), plus dense près du sol, qui déborde un
    // peu sur les dalles. Origine au pied du mur.
    static Constructeur MousseMurale(System.Random r)
    {
        var b = new Constructeur();
        int n = r.Next(7, 12);
        b.orient = Quaternion.Euler(90f, 0f, 0f); // dômes bombés vers +z
        for (int i = 0; i < n; i++)
        {
            float y = Mathf.Pow(R(r, 0f, 1f), 1.8f) * 0.9f, rx = R(r, 0.1f, 0.26f) * (1f - y * 0.45f);
            int s = r.NextDouble() < 0.45 ? VertSombre : (r.NextDouble() < 0.7 ? Vert : VertClair);
            b.Dome(new Vector3(R(r, -0.7f, 0.7f), y + rx * 0.4f, -0.005f), rx, R(r, 0.02f, 0.045f), rx * R(r, 0.6f, 1f), 7, 1, s, r);
        }
        b.orient = Quaternion.identity;
        int sol = r.Next(2, 5);
        for (int i = 0; i < sol; i++)
        {
            float rx = R(r, 0.12f, 0.25f);
            b.Dome(new Vector3(R(r, -0.6f, 0.6f), -0.01f, R(r, 0.02f, 0.16f)), rx, R(r, 0.03f, 0.06f), rx * R(r, 0.6f, 0.9f), 7, 2, r.NextDouble() < 0.5 ? VertSombre : Vert, r);
        }
        return b;
    }

    // Mousse sur le dessus d'un mur (le long de x, épaisseur 0,4 m de z = -0,2 à 0,2), qui retombe sur les deux
    // faces. Origine au centre du dessus du mur.
    static Constructeur MousseCrete(System.Random r)
    {
        var b = new Constructeur();
        int n = r.Next(5, 9);
        for (int i = 0; i < n; i++)
        {
            float rx = R(r, 0.14f, 0.32f);
            int s = r.NextDouble() < 0.5 ? Vert : (r.NextDouble() < 0.6 ? VertSombre : VertClair);
            b.Dome(new Vector3(R(r, -0.75f, 0.75f), -0.01f, R(r, -0.06f, 0.06f)), rx, R(r, 0.035f, 0.08f), Mathf.Min(0.2f, rx * R(r, 0.6f, 0.9f)), 7, 1, s, r);
        }
        for (int c = -1; c <= 1; c += 2)
        {
            b.orient = Quaternion.Euler(c * 90f, 0f, 0f); // face +z (c = 1) ou -z (c = -1)
            int m = r.Next(2, 5);
            for (int i = 0; i < m; i++)
            {
                float rx = R(r, 0.07f, 0.16f);
                b.Dome(new Vector3(R(r, -0.65f, 0.65f), -rx * R(r, 0.4f, 1.3f), c * 0.195f), rx, R(r, 0.015f, 0.035f), rx * R(r, 1f, 1.6f), 6, 1, r.NextDouble() < 0.5 ? VertSombre : Vert, r);
            }
        }
        b.orient = Quaternion.identity;
        return b;
    }

    // Herbe qui pousse dans une rainure de dalle : un liseré de mousse au fond de la rainure, d'où sortent deux
    // à quatre touffes de brins courts qui s'écartent de part et d'autre. Ligne le long de x, longueur 1 m
    // (étirée à la longueur de la rainure), étroite en z (largeur d'une rainure). Origine au fond de la rainure.
    // Normales tirées vers le haut : l'herbe prend la lumière comme le sol au lieu de faire des traits sombres.
    static Constructeur Fissure(System.Random r)
    {
        var b = new Constructeur { versLeHaut = 0.7f };
        // Liseré de mousse continu (plaques allongées qui se chevauchent)
        int m = r.Next(5, 8);
        for (int i = 0; i < m; i++)
        {
            float x = -0.45f + 0.9f * (i + R(r, 0.2f, 0.8f)) / m, rx = R(r, 0.07f, 0.12f);
            b.Dome(new Vector3(x, 0.005f, R(r, -0.008f, 0.008f)), rx, R(r, 0.03f, 0.045f), R(r, 0.035f, 0.05f), 6, 1, r.NextDouble() < 0.55 ? VertSombre : Vert, r);
        }
        // Touffes
        int touffes = r.Next(2, 5);
        for (int t = 0; t < touffes; t++)
        {
            float cx = -0.4f + 0.8f * (t + R(r, 0.2f, 0.8f)) / touffes;
            int n = r.Next(6, 10);
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(cx + R(r, -0.04f, 0.04f), 0f, R(r, -0.012f, 0.012f));
                float h = R(r, 0.1f, 0.22f), w = R(r, 0.03f, 0.05f), ang = R(r, 0f, Mathf.PI * 2f);
                // Les brins s'écartent de la rainure (surtout en travers) et retombent un peu.
                var ecart = new Vector3(Mathf.Cos(ang) * 0.6f, 0f, Mathf.Sin(ang)) * R(r, 0.04f, 0.1f);
                var cote = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * (w * 0.5f);
                var milieu = p + Vector3.up * (h * 0.6f) + ecart * 0.45f;
                var pointe = p + Vector3.up * h + ecart;
                int s = r.NextDouble() < 0.45 ? Vert : (r.NextDouble() < 0.65 ? VertClair : VertSombre);
                b.Quad(p - cote, p + cote, milieu + cote * 0.6f, milieu - cote * 0.6f, s, true);
                b.Tri(milieu - cote * 0.6f, milieu + cote * 0.6f, pointe, s, true);
            }
        }
        return b;
    }

    // ---------- Construction de mesh (facettes) ----------

    public class Constructeur
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly Dictionary<int, List<int>> tris = new Dictionary<int, List<int>>();
        // Orientation des dômes (Dome) : identité = bombés vers +y.
        public Quaternion orient = Quaternion.identity;
        // 0 : normales des facettes ; 1 : toutes vers le haut (éclairées comme le sol).
        public float versLeHaut;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, int s, bool deuxFaces = false)
        {
            Face(a, b, c, s);
            if (deuxFaces) Face(a, c, b, s);
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, int s)
        {
            var nn = Vector3.Cross(b - a, c - a).normalized;
            if (versLeHaut > 0f) nn = Vector3.Slerp(nn, Vector3.up, versLeHaut).normalized;
            if (!tris.TryGetValue(s, out var l)) tris[s] = l = new List<int>();
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            n.Add(nn); n.Add(nn); n.Add(nn);
            l.Add(i); l.Add(i + 1); l.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int s, bool deuxFaces = false)
        {
            Tri(a, b, c, s, deuxFaces);
            Tri(a, c, d, s, deuxFaces);
        }

        // Demi-sphère aplatie, un peu cabossée (r non nul).
        public void Dome(Vector3 c, float rx, float h, float rz, int segs, int anneaux, int s, System.Random r)
        {
            var pts = new Vector3[anneaux + 1, segs];
            for (int k = 0; k <= anneaux; k++)
            {
                float phi = Mathf.PI * 0.5f * k / (anneaux + 1);
                for (int j = 0; j < segs; j++)
                {
                    float th = Mathf.PI * 2f * j / segs;
                    float bosse = r != null ? 1f + ((float)r.NextDouble() - 0.5f) * 0.25f : 1f;
                    pts[k, j] = c + orient * new Vector3(Mathf.Cos(th) * Mathf.Cos(phi) * rx * bosse, Mathf.Sin(phi) * h, Mathf.Sin(th) * Mathf.Cos(phi) * rz * bosse);
                }
            }
            var sommet = c + orient * (Vector3.up * h);
            for (int k = 0; k < anneaux; k++)
                for (int j = 0; j < segs; j++)
                {
                    int j1 = (j + 1) % segs;
                    Quad(pts[k, j], pts[k + 1, j], pts[k + 1, j1], pts[k, j1], s);
                }
            for (int j = 0; j < segs; j++) Tri(pts[anneaux, j], sommet, pts[anneaux, (j + 1) % segs], s);
        }

        public void Cylindre(Vector3 p, float rayon, float h, int segs, int s)
        {
            for (int j = 0; j < segs; j++)
            {
                float a0 = Mathf.PI * 2f * j / segs, a1 = Mathf.PI * 2f * (j + 1) / segs;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * rayon;
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * rayon;
                Quad(p + d0, p + d0 + Vector3.up * h, p + d1 + Vector3.up * h, p + d1, s);
            }
        }

        // Tube à facettes le long d'une ligne (un rayon par point), repère transporté pour ne pas se vriller.
        public void Tube(List<Vector3> pts, List<float> rayons, int cotes, int s)
        {
            var anneaux = new Vector3[pts.Count, cotes];
            var tan0 = (pts[1] - pts[0]).normalized;
            var nrm = Vector3.Cross(tan0, Mathf.Abs(tan0.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            for (int i = 0; i < pts.Count; i++)
            {
                var tan = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                nrm = (nrm - Vector3.Dot(nrm, tan) * tan).normalized;
                var bi = Vector3.Cross(tan, nrm);
                for (int j = 0; j < cotes; j++)
                {
                    float a = Mathf.PI * 2f * j / cotes;
                    anneaux[i, j] = pts[i] + (nrm * Mathf.Cos(a) + bi * Mathf.Sin(a)) * rayons[i];
                }
            }
            for (int i = 0; i < pts.Count - 1; i++)
                for (int j = 0; j < cotes; j++)
                {
                    int j1 = (j + 1) % cotes;
                    Quad(anneaux[i, j], anneaux[i, j1], anneaux[i + 1, j1], anneaux[i + 1, j], s);
                }
            int fin = pts.Count - 1;
            for (int j = 0; j < cotes; j++) Tri(anneaux[fin, j], anneaux[fin, (j + 1) % cotes], pts[fin], s);
        }

        // Mesh compact : seulement les couleurs utilisées ; subs[i] = couleur du sous-mesh i.
        public (Mesh, int[]) Construire(string nom)
        {
            var mesh = new Mesh { name = nom };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            var cles = new List<int>(tris.Keys);
            cles.Sort();
            mesh.subMeshCount = cles.Count;
            for (int i = 0; i < cles.Count; i++) mesh.SetTriangles(tris[cles[i]], i);
            mesh.RecalculateBounds();
            return (mesh, cles.ToArray());
        }
    }

    static Material Materiau(string nom, Color c)
    {
        string chemin = "Assets/Materials/Monde/" + nom + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m != null) return m;
        System.IO.Directory.CreateDirectory("Assets/Materials/Monde");
        m = new Material(Shader.Find("Standard")) { color = c };
        m.SetFloat("_Glossiness", 0.08f);
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }
}
