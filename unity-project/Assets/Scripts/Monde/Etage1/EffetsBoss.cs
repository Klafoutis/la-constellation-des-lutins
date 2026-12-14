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
        go.AddComponent<AnnonceSurOr>();   // posée sur le lit d'or de la salle du trésor
    }

    // Souffle de feu (Roman, 14/12 : « à améliorer ») : trois couches qui partent ensemble de la gueule.
    //  - corps : grosses volutes qui gonflent, du jaune vif au rouge puis à la fumée sombre, avec turbulence ;
    //  - cœur : jet additif blanc-jaune, étiré dans le sens du vol (langue de feu) ;
    //  - braises : étincelles additives rapides qui s'éparpillent et retombent.
    // Le système renvoyé est le corps : Play / Stop entraînent les deux autres (enfants). Lueur qui vacille.
    public static ParticleSystem Souffle(Transform tete, Material feu)
    {
        var volute = Resources.Load<Material>("Effets/Volute");
        var additif = Resources.Load<Material>("Effets/FeuAdditif");
        var go = new GameObject("Souffle de feu");
        go.transform.SetParent(tete, false);
        go.transform.localPosition = new Vector3(0f, -0.3f, 1.6f);

        // --- corps ---
        var ps = Couche(go, volute != null ? volute : feu, 220f, 400, new Vector2(0.6f, 0.85f), new Vector2(13f, 17f), new Vector2(0.8f, 1.3f), 15f, 0.35f);
        var main = ps.main;
        main.gravityModifier = -0.25f;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.4f, 2.2f), new Keyframe(1f, 4f)));
        Couleurs(ps, new[] { (new Color(1f, 0.95f, 0.7f), 0f), (new Color(1f, 0.62f, 0.12f), 0.25f), (new Color(0.9f, 0.25f, 0.05f), 0.55f),
                             (new Color(0.25f, 0.12f, 0.1f), 0.8f), (new Color(0.1f, 0.09f, 0.09f), 1f) },
                 new[] { (1f, 0f), (0.95f, 0.5f), (0.5f, 0.8f), (0f, 1f) });
        var bruit = ps.noise; bruit.enabled = true; bruit.strength = 1.6f; bruit.frequency = 0.9f; bruit.scrollSpeed = 1.5f; bruit.quality = ParticleSystemNoiseQuality.Low;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
        vel.speedModifier = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.35f));   // la flamme ralentit en s'étalant

        // --- cœur ---
        var coeur = Couche(Enfant(go, "Coeur"), additif != null ? additif : feu, 120f, 160, new Vector2(0.28f, 0.38f), new Vector2(17f, 21f), new Vector2(0.5f, 0.8f), 6f, 0.15f);
        var r = coeur.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.2f;
        var sz2 = coeur.sizeOverLifetime; sz2.enabled = true; sz2.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.8f, 1f, 2.2f));
        Couleurs(coeur, new[] { (new Color(1f, 1f, 0.85f), 0f), (new Color(1f, 0.75f, 0.3f), 0.5f), (new Color(1f, 0.35f, 0.05f), 1f) },
                 new[] { (1f, 0f), (0.8f, 0.6f), (0f, 1f) });

        // --- braises ---
        var braises = Couche(Enfant(go, "Braises"), additif != null ? additif : feu, 70f, 140, new Vector2(0.5f, 1.0f), new Vector2(10f, 20f), new Vector2(0.06f, 0.14f), 24f, 0.3f);
        var mb = braises.main; mb.gravityModifier = 0.6f;
        var rb = braises.GetComponent<ParticleSystemRenderer>();
        rb.renderMode = ParticleSystemRenderMode.Stretch; rb.velocityScale = 0.04f; rb.lengthScale = 1f;
        Couleurs(braises, new[] { (new Color(1f, 0.9f, 0.5f), 0f), (new Color(1f, 0.4f, 0.05f), 1f) }, new[] { (1f, 0f), (1f, 0.7f), (0f, 1f) });
        var bb = braises.noise; bb.enabled = true; bb.strength = 2.5f; bb.frequency = 1.5f; bb.quality = ParticleSystemNoiseQuality.Low;

        var l = new GameObject("Lueur").AddComponent<Light>();
        l.transform.SetParent(go.transform, false);
        l.transform.localPosition = new Vector3(0f, 0f, 3.5f);
        l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 12f; l.intensity = 0f;
        go.AddComponent<LueurSouffle>().Init(ps, l);
        return ps;
    }

    static GameObject Enfant(GameObject parent, string nom)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static ParticleSystem Couche(GameObject go, Material mat, float debit, int maxi, Vector2 vie, Vector2 vitesse, Vector2 taille, float angle, float rayon)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vie.x, vie.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(vitesse.x, vitesse.y);
        main.startSize = new ParticleSystem.MinMaxCurve(taille.x, taille.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxi;
        main.playOnAwake = false;
        var em = ps.emission; em.rateOverTime = debit;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = angle; sh.radius = rayon;
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    static void Couleurs(ParticleSystem ps, (Color c, float t)[] couleurs, (float a, float t)[] alphas)
    {
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        var ck = new GradientColorKey[couleurs.Length];
        for (int i = 0; i < ck.Length; i++) ck[i] = new GradientColorKey(couleurs[i].c, couleurs[i].t);
        var ak = new GradientAlphaKey[alphas.Length];
        for (int i = 0; i < ak.Length; i++) ak[i] = new GradientAlphaKey(alphas[i].a, alphas[i].t);
        g.SetKeys(ck, ak);
        col.color = g;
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
        float cible = ps.isEmitting ? 4f * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 12f, 0.3f)) : 0f;   // vacille
        l.intensity = Mathf.MoveTowards(l.intensity, cible, Time.deltaTime * 20f);
    }
}

// Objet sans parent qui disparaît avec son boss (annonces posées en coordonnées monde).
public class SuivreParent : MonoBehaviour
{
    public Transform parent;
    void Update() { if (parent == null) Destroy(gameObject); }
}
