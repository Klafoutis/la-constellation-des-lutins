using UnityEngine;

// Effets visuels du boss de l'étage 1 : annonces au sol (cône du souffle, ligne de la colonne) et souffle de feu
// (particules billboard, matériau de volute en teintes de feu).
public static class EffetsBoss
{
    static readonly Color Annonce = new Color(0.85f, 0.18f, 0.1f, 0.35f);
    static Material marqueur;

    static Material Marqueur
    {
        get
        {
            if (marqueur == null) marqueur = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3001 };
            return marqueur;
        }
    }

    // Secteur plat devant le boss (avant = +z local), de la gueule jusqu'au bout du souffle.
    public static Transform Cone(Transform boss, float portee, float angle, float depart = 4f)
    {
        var go = new GameObject("Annonce souffle");
        go.transform.SetParent(boss, false);
        go.transform.localPosition = new Vector3(0f, 0.06f, depart - 1.5f);
        var mesh = new Mesh { name = "Cone" };
        const int n = 16;
        var v = new Vector3[n + 2];
        var tri = new int[n * 3];
        v[0] = Vector3.zero;
        float r = portee + 1.5f;
        for (int i = 0; i <= n; i++)
        {
            float a = Mathf.Lerp(-angle, angle, i / (float)n) * Mathf.Deg2Rad;
            v[i + 1] = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
        }
        for (int i = 0; i < n; i++) { tri[i * 3] = 0; tri[i * 3 + 1] = i + 1; tri[i * 3 + 2] = i + 2; }
        mesh.vertices = v; mesh.triangles = tri; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        Rendu(go);
        go.SetActive(false);
        return go.transform;
    }

    // Ligne au sol (colonne de roche), placée chaque image par Viser.
    public static Transform Ligne(Transform boss)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Annonce colonne";
        Object.Destroy(go.GetComponent<Collider>());
        Rendu(go);
        go.SetActive(false);
        go.AddComponent<SuivreParent>().parent = boss;
        return go.transform;
    }

    public static void Viser(Transform ligne, Vector3 depuis, Vector3 vers)
    {
        Vector3 d = vers - depuis; d.y = 0f;
        if (d.sqrMagnitude < 0.01f) d = Vector3.forward;
        ligne.gameObject.SetActive(true);
        ligne.position = new Vector3((depuis.x + vers.x) * 0.5f, depuis.y + 0.06f, (depuis.z + vers.z) * 0.5f);
        ligne.rotation = Quaternion.LookRotation(d.normalized) * Quaternion.Euler(90f, 0f, 0f);
        ligne.localScale = new Vector3(1.3f, d.magnitude, 1f);
    }

    // Annonce qui s'intensifie à mesure que l'attaque approche (k de 0 à 1).
    public static void Pulser(Transform annonce, float k)
    {
        var r = annonce.GetComponent<Renderer>();
        if (r == null) return;
        var c = Annonce;
        c.a = Mathf.Lerp(0.12f, 0.5f, k) * (0.8f + 0.2f * Mathf.Sin(Time.time * 18f));
        r.material.color = c;
    }

    static void Rendu(GameObject go)
    {
        var r = go.GetComponent<MeshRenderer>();
        if (r == null) r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = Marqueur;
        r.material.color = Annonce;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // Souffle de feu : jet continu de bouffées qui gonflent en filant devant la gueule (avant de la tête = +z).
    public static ParticleSystem Souffle(Transform tete, Material feu)
    {
        var volute = Resources.Load<Material>("Effets/Volute");
        var go = new GameObject("Souffle de feu");
        go.transform.SetParent(tete, false);
        go.transform.localPosition = new Vector3(0f, -0.3f, 1.6f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(14f, 18f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f), new Color(1f, 0.55f, 0.15f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 220;
        main.playOnAwake = false;
        main.gravityModifier = -0.15f;
        var em = ps.emission;
        em.rateOverTime = 140f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 16f;
        sh.radius = 0.3f;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.8f, 1f, 3.2f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.35f),
                          new GradientColorKey(new Color(0.55f, 0.15f, 0.05f), 0.75f), new GradientColorKey(new Color(0.15f, 0.12f, 0.12f), 1f) },
                  new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = volute != null ? volute : feu;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var l = new GameObject("Lueur").AddComponent<Light>();
        l.transform.SetParent(go.transform, false);
        l.transform.localPosition = new Vector3(0f, 0f, 3f);
        l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 10f; l.intensity = 0f;
        go.AddComponent<LueurSouffle>().Init(ps, l);
        return ps;
    }
}

// La lueur du souffle suit l'émission (s'allume quand il crache).
public class LueurSouffle : MonoBehaviour
{
    ParticleSystem ps;
    Light l;
    public void Init(ParticleSystem p, Light lumiere) { ps = p; l = lumiere; }
    void Update()
    {
        if (l == null || ps == null) return;
        l.intensity = Mathf.MoveTowards(l.intensity, ps.isEmitting ? 3f : 0f, Time.deltaTime * 12f);
    }
}

// Objet sans parent qui disparaît avec son boss (annonces posées en coordonnées monde).
public class SuivreParent : MonoBehaviour
{
    public Transform parent;
    void Update() { if (parent == null) Destroy(gameObject); }
}
