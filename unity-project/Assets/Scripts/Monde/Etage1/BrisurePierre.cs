using System.Collections.Generic;
using UnityEngine;

// Étage 1 — une statue (ennemie ou dormante) se brise : son modèle disparaît et laisse place à des morceaux de
// pierre à facettes, de la même teinte que la statue (case de la palette), qui volent, rebondissent au sol,
// puis s'enfoncent et disparaissent. Les statues moussues lâchent aussi des morceaux de mousse.
public class BrisurePierre : MonoBehaviour
{
    // Cases de la palette des modèles (palette_lutins.png, 8 x 4 cases de 128 x 256 px).
    static readonly Vector2Int CasePierre = new Vector2Int(1, 0), CasePierreSombre = new Vector2Int(0, 0), CaseMousse = new Vector2Int(5, 3);
    static readonly Dictionary<int, Mesh> maillages = new Dictionary<int, Mesh>();

    const float DureeVol = 1.1f, DureeFonte = 0.7f;

    Vector3 vitesse, spin, taille;
    float age, sol;

    // Brise tous les rendus de « racine » (désactivés), en morceaux tirés dans leurs volumes.
    // mousse : part des morceaux couverts de mousse (statues dormantes).
    public static void Briser(GameObject racine, float mousse = 0f, float force = 1f)
    {
        Briser(racine, force, () => Random.value < mousse ? CaseMousse : (Random.value < 0.3f ? CasePierreSombre : CasePierre));
    }

    // Même brisure avec d'autres teintes : une case de la palette tirée au hasard dans « cases » pour chaque morceau
    // (brasero : fer, charbon et braises).
    public static void Briser(GameObject racine, Vector2Int[] cases, float force = 1f)
    {
        if (cases == null || cases.Length == 0) { Briser(racine, 0f, force); return; }
        Briser(racine, force, () => cases[Random.Range(0, cases.Length)]);
    }

    // Même brisure pour un décor qui n'est pas peint avec la palette (packs KayKit) : les morceaux prennent
    // les cases demandées de « paletteDefaut » (Palette.mat).
    public static void Briser(GameObject racine, Vector2Int[] cases, float force, Material paletteDefaut)
    {
        if (cases == null || cases.Length == 0) cases = new[] { CasePierre, CasePierreSombre };
        Briser(racine, force, () => cases[Random.Range(0, cases.Length)], paletteDefaut);
    }

    // Brisure aux couleurs exactes de l'objet (décors de l'étage 2) : chaque morceau prend une couleur relevée
    // sur le modèle lui-même (uvs[i] dans materiaux[i], relevés dans l'éditeur par DecorCassable).
    public static void Briser(GameObject racine, float force, Vector2[] uvs, Material[] materiaux)
    {
        if (uvs == null || materiaux == null || uvs.Length == 0 || uvs.Length != materiaux.Length) { Briser(racine, 0f, force); return; }
        Briser(racine, force, () => CasePierre, null, () =>
        {
            int k = Random.Range(0, uvs.Length);
            return (MaillageUV(uvs[k], Random.Range(0, 3)), materiaux[k]);
        });
    }

    // Géant (boss) : beaucoup plus de morceaux, et plus gros, que pour une statue.
    public static void BriserGeant(GameObject racine, int nombre, float tailleMax, float force = 1f)
    {
        Briser(racine, force, () => Random.value < 0.3f ? CasePierreSombre : CasePierre, null, null, nombre, tailleMax);
    }

    static void Briser(GameObject racine, float force, System.Func<Vector2Int> tirerCase, Material paletteDefaut = null,
                       System.Func<(Mesh, Material)> tirerCouleur = null, int nombreMax = 34, float tailleMax = 0.32f)
    {
        Material palette = null;
        var boites = new List<Bounds>();
        foreach (var r in racine.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            var m = r.sharedMaterial;
            if (palette == null && m != null && m.mainTexture != null && m.mainTexture.name.StartsWith("palette")) palette = m;
            if (r.bounds.size.sqrMagnitude > 0.0004f) boites.Add(r.bounds);
            r.enabled = false;
        }
        if (palette == null) palette = paletteDefaut;
        if ((palette == null && tirerCouleur == null) || boites.Count == 0) return;
        var tout = boites[0];
        foreach (var b in boites) tout.Encapsulate(b);
        float volume = tout.size.x * tout.size.y * tout.size.z;
        int n = Mathf.Clamp(Mathf.RoundToInt(volume * 22f), 10, nombreMax);
        float tailleType = Mathf.Clamp(Mathf.Pow(volume / n, 1f / 3f) * 0.75f, 0.06f, tailleMax);
        Vector3 centre = tout.center;
        float sol = racine.transform.position.y;
        for (int i = 0; i < n; i++)
        {
            var b = boites[Random.Range(0, boites.Count)];
            var p = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
            var go = new GameObject("Morceau de pierre");
            go.transform.position = p;
            go.transform.rotation = Random.rotation;
            var mr = go.AddComponent<MeshRenderer>();
            if (tirerCouleur != null)
            {
                var (mesh, mat) = tirerCouleur();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                mr.sharedMaterial = mat;
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = Maillage(tirerCase(), Random.Range(0, 3));
                mr.sharedMaterial = palette;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = go.AddComponent<BrisurePierre>();
            m.taille = Vector3.one * tailleType * Random.Range(0.6f, 1.5f);
            go.transform.localScale = m.taille;
            var dehors = p - centre; dehors.y = 0f;
            m.vitesse = (dehors.normalized * Random.Range(0.6f, 2.6f) + Vector3.up * Random.Range(1f, 3.5f) * (p.y - sol + 0.3f) / Mathf.Max(0.5f, tout.size.y)) * force;
            m.spin = Random.insideUnitSphere * 540f;
            m.sol = sol;
            m.age = -Random.Range(0f, 0.08f); // pas tous au même instant
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age < 0f) return;
        if (age < DureeVol + DureeFonte)
        {
            vitesse += Physics.gravity * Time.deltaTime;
            var p = transform.position + vitesse * Time.deltaTime;
            float bas = sol + taille.y * 0.35f;
            if (p.y < bas)
            {
                p.y = bas;
                vitesse = new Vector3(vitesse.x * 0.5f, Mathf.Abs(vitesse.y) * 0.25f, vitesse.z * 0.5f);
                spin *= 0.5f;
                if (vitesse.y < 0.3f) vitesse.y = 0f;
            }
            transform.position = p;
            transform.Rotate(spin * Time.deltaTime, Space.World);
        }
        // Les morceaux s'enfoncent dans le sol en rapetissant, puis disparaissent.
        float k = Mathf.Clamp01((age - DureeVol) / DureeFonte);
        if (k > 0f)
        {
            transform.localScale = taille * (1f - k);
            sol -= Time.deltaTime * 0.3f;
        }
        if (k >= 1f) Destroy(gameObject);
    }

    static readonly Dictionary<long, Mesh> maillagesUV = new Dictionary<long, Mesh>();

    // Même caillou, toutes ses UV sur un seul point (une couleur relevée sur le modèle brisé).
    static Mesh MaillageUV(Vector2 uv, int variante)
    {
        long cle = ((long)Mathf.RoundToInt(uv.x * 4096f) * 8192L + Mathf.RoundToInt(uv.y * 4096f)) * 4L + variante;
        if (maillagesUV.TryGetValue(cle, out var m) && m != null) return m;
        m = Object.Instantiate(Maillage(CasePierre, variante));
        var uvs = new Vector2[m.vertexCount];
        for (int i = 0; i < uvs.Length; i++) uvs[i] = uv;
        m.uv = uvs;
        m.name = "Morceau";
        maillagesUV[cle] = m;
        return m;
    }

    // Caillou à facettes : un octaèdre déformé, toutes ses UV sur une case de la palette (dégradé de la case).
    static Mesh Maillage(Vector2Int casePalette, int variante)
    {
        int cle = casePalette.x * 100 + casePalette.y * 10 + variante;
        if (maillages.TryGetValue(cle, out var m) && m != null) return m;
        var rnd = new System.Random(cle * 7919 + 3);
        Vector3[] pts =
        {
            new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, -1, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1),
            new Vector3(0.6f, 0.6f, 0.6f), new Vector3(-0.6f, -0.6f, 0.6f), new Vector3(0.6f, -0.6f, -0.6f), new Vector3(-0.6f, 0.6f, -0.6f)
        };
        for (int i = 0; i < pts.Length; i++) pts[i] *= 0.4f + (float)rnd.NextDouble() * 0.25f;
        int[][] faces =
        {
            new[] { 2, 4, 0 }, new[] { 2, 1, 4 }, new[] { 2, 5, 1 }, new[] { 2, 0, 5 },
            new[] { 3, 0, 4 }, new[] { 3, 4, 1 }, new[] { 3, 1, 5 }, new[] { 3, 5, 0 },
        };
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        float u = (casePalette.x * 128 + 64) / 1024f;
        for (int f = 0; f < faces.Length; f++)
        {
            float teinte = 0.35f + (float)rnd.NextDouble() * 0.45f;
            var uvFace = new Vector2(u, 1f - (casePalette.y * 256 + 10 + teinte * 236) / 1024f);
            foreach (int i in faces[f]) { t.Add(v.Count); v.Add(pts[i]); uv.Add(uvFace); }
        }
        m = new Mesh { name = "Caillou" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        maillages[cle] = m;
        return m;
    }
}
