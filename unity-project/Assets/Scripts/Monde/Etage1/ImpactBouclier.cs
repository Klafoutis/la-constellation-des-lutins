using System.Collections.Generic;
using UnityEngine;

// Étage 1 — conséquences du grand coup de bouclier dans la salle :
// - image d'impact : deux couronnes de dalles jaillissent du sol de travers, restent un court instant
//   en l'air, puis retombent et se fondent dans le sol ;
// - des éclats de pierre volent, rebondissent et s'émiettent ;
// - un anneau de poussière part du point d'impact au rythme de l'onde de choc ;
// - le décor fragile pris dans l'onde (statues dormantes) encaisse le choc.
public class ImpactBouclier : MonoBehaviour
{
    const float DureeTraces = 1.4f;    // dalles soulevées : jaillissent, tiennent, retombent
    const float DureeEclats = 1.8f;

    static Material pierre, poussiere;

    enum Sorte { Traces, Eclat, Anneau }
    Sorte sorte;
    float age, duree;
    Vector3 vitesse, rotation, taille;
    float sol, rayon;
    Material materiauAnneau;
    readonly List<Transform> dalles = new List<Transform>();
    readonly List<Quaternion> rotDalles = new List<Quaternion>();
    readonly List<float> hautDalles = new List<float>();

    public static void Creer(Vector3 centre, Vector3 avant, float rayonOnde, float dureeOnde, float degatsDecor)
    {
        Materiaux();
        var rnd = new System.Random(Mathf.RoundToInt(centre.x * 31f + centre.z * 17f) ^ Time.frameCount);
        float sol = centre.y;

        // Image d'impact : deux couronnes de dalles qui jaillissent du sol
        var traces = new GameObject("Impact du bouclier");
        traces.transform.position = new Vector3(centre.x, sol, centre.z);
        traces.transform.rotation = Quaternion.LookRotation(avant.sqrMagnitude > 0.01f ? avant : Vector3.forward);
        var it = traces.AddComponent<ImpactBouclier>();
        it.sorte = Sorte.Traces; it.duree = DureeTraces;
        foreach (var (nDalles, r0, haut, angle, taille) in new[] { (7, 0.45f, 0.32f, 48f, 0.5f), (12, 1.15f, 0.16f, 30f, 0.42f) })
        {
            for (int i = 0; i < nDalles; i++)
            {
                float a = (i + (float)rnd.NextDouble() * 0.6f) / nDalles * Mathf.PI * 2f;
                float r = r0 + (float)rnd.NextDouble() * 0.25f;
                float sx = taille * (0.8f + (float)rnd.NextDouble() * 0.4f);
                var d = Bloc("Dalle", traces.transform, new Vector3(sx, 0.12f, sx * 0.8f));
                d.localPosition = new Vector3(Mathf.Cos(a) * r, -0.06f, Mathf.Sin(a) * r);
                // Le bord tourné vers l'impact se soulève : la dalle bascule vers l'extérieur.
                var vers = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var axe = Vector3.Cross(Vector3.up, vers);
                it.rotDalles.Add(Quaternion.AngleAxis(-(angle * (0.7f + (float)rnd.NextDouble() * 0.5f)), axe) * Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f));
                it.hautDalles.Add(haut * (0.7f + (float)rnd.NextDouble() * 0.6f));
                d.localRotation = Quaternion.identity;
                it.dalles.Add(d);
            }
        }

        // Éclats de pierre
        for (int i = 0; i < 14; i++)
        {
            var e = Bloc("Eclat", null, Vector3.one * (0.07f + (float)rnd.NextDouble() * 0.1f));
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            e.position = centre + dir * 0.3f + Vector3.up * 0.1f;
            e.rotation = Random.rotation;
            var c = e.gameObject.AddComponent<ImpactBouclier>();
            c.sorte = Sorte.Eclat; c.duree = DureeEclats + (float)rnd.NextDouble() * 0.6f; c.sol = sol + e.localScale.y * 0.5f;
            c.vitesse = dir * (1.5f + (float)rnd.NextDouble() * 3f) + Vector3.up * (3f + (float)rnd.NextDouble() * 3.5f);
            c.rotation = Random.insideUnitSphere * 720f;
            c.taille = e.localScale;
        }

        // Anneau de poussière qui suit l'onde de choc
        var an = new GameObject("Onde de poussiere");
        an.transform.position = new Vector3(centre.x, sol + 0.05f, centre.z);
        an.AddComponent<MeshFilter>().sharedMesh = Anneau(48, 0.82f);
        var ra = an.AddComponent<MeshRenderer>();
        var m = new Material(poussiere);
        ra.sharedMaterial = m;
        ra.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var ca = an.AddComponent<ImpactBouclier>();
        ca.sorte = Sorte.Anneau; ca.duree = Mathf.Max(0.25f, dureeOnde) * 1.6f; ca.rayon = rayonOnde; ca.materiauAnneau = m;
        ca.Mettre(0f);

        // Le décor fragile encaisse le choc (statues dormantes, qui se fissurent et peuvent tomber).
        if (degatsDecor > 0f)
        {
            var vus = new HashSet<StatueDormante>();
            foreach (var col in Physics.OverlapSphere(centre, rayonOnde, ~0, QueryTriggerInteraction.Ignore))
            {
                var s = col.GetComponentInParent<StatueDormante>();
                if (s != null && vus.Add(s)) s.TakeHit(degatsDecor, null);
            }
        }
    }

    static Transform Bloc(string nom, Transform parent, Vector3 echelle)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = pierre;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localScale = echelle;
        return go.transform;
    }

    static void Materiaux()
    {
        if (pierre != null) return;
        var std = Shader.Find("Standard");
        pierre = new Material(std) { color = new Color(0.5f, 0.49f, 0.46f) };
        pierre.SetFloat("_Glossiness", 0.05f);
        poussiere = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.62f, 0.58f, 0.52f, 0.7f) };
    }

    // Anneau plat de rayon 1 (intérieur = interieur).
    static Mesh Anneau(int n, float interieur)
    {
        var v = new Vector3[n * 2];
        var t = new int[n * 6];
        for (int k = 0; k < n; k++)
        {
            float a = k * Mathf.PI * 2f / n;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            v[k * 2] = d * interieur;
            v[k * 2 + 1] = d;
            int k2 = (k + 1) % n;
            t[k * 6] = k * 2; t[k * 6 + 1] = k2 * 2; t[k * 6 + 2] = k * 2 + 1;
            t[k * 6 + 3] = k * 2 + 1; t[k * 6 + 4] = k2 * 2; t[k * 6 + 5] = k2 * 2 + 1;
        }
        var m = new Mesh { name = "Anneau" };
        m.vertices = v;
        m.triangles = t;
        m.RecalculateNormals();
        return m;
    }

    void Update()
    {
        age += Time.deltaTime;
        switch (sorte)
        {
            case Sorte.Traces:
                // Jaillissement éclair (0,06 s), tenue en l'air (image d'impact), puis retombée et fonte dans le sol.
                float monte = Mathf.Clamp01(age / 0.06f);
                float retombe = Mathf.Clamp01((age - 0.3f) / 0.35f);
                float fond = Mathf.Clamp01((age - 0.65f) / (duree - 0.65f));
                float k = monte * (1f - retombe * retombe);
                for (int i = 0; i < dalles.Count; i++)
                {
                    dalles[i].localRotation = Quaternion.Slerp(Quaternion.identity, rotDalles[i], k);
                    var p = dalles[i].localPosition;
                    dalles[i].localPosition = new Vector3(p.x, -0.06f + hautDalles[i] * k - fond * 0.12f, p.z);
                }
                break;
            case Sorte.Eclat:
                vitesse += Physics.gravity * Time.deltaTime;
                var pos = transform.position + vitesse * Time.deltaTime;
                if (pos.y < sol)
                {
                    pos.y = sol;
                    vitesse = new Vector3(vitesse.x * 0.45f, -vitesse.y * 0.3f, vitesse.z * 0.45f);
                    rotation *= 0.5f;
                }
                transform.position = pos;
                transform.Rotate(rotation * Time.deltaTime, Space.World);
                float s = 1f - Mathf.Clamp01((age - (duree - 0.5f)) / 0.5f);
                transform.localScale = taille * s;
                break;
            case Sorte.Anneau:
                Mettre(Mathf.Clamp01(age / duree));
                break;
        }
        if (age >= duree) Destroy(gameObject);
    }

    void Mettre(float k)
    {
        float r = Mathf.Lerp(0.3f, rayon, 1f - (1f - k) * (1f - k));
        transform.localScale = new Vector3(r, 1f, r);
        if (materiauAnneau != null)
        {
            var c = materiauAnneau.color;
            c.a = 0.7f * (1f - k);
            materiauAnneau.color = c;
        }
    }

    void OnDestroy()
    {
        if (materiauAnneau != null) Destroy(materiauAnneau);
        if (sorte == Sorte.Anneau) { var a = GetComponent<MeshFilter>(); if (a != null) Destroy(a.sharedMesh); }
    }
}
