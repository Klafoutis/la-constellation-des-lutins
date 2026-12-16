using System.Collections.Generic;
using UnityEngine;

// Effets et projectiles du boss de l'étage 2 (les quatre chefs gobelins) : lueurs additives, traînées, gerbes
// d'étincelles, plombs du fusil, flaque toxique des grenades, orbes, météores, piliers de lumière et lames volantes.
// Tout est construit en code à partir du matériau additif Resources/Effets/FeuAdditif (teinté par effet).
public static class EffetsChefs
{
    static Material baseAdditif;
    static readonly Dictionary<Color, Material> additifs = new Dictionary<Color, Material>();
    static readonly Dictionary<Color, Material> bandes = new Dictionary<Color, Material>();
    static Texture2D rond, bande;

    // Matériau additif teinté (partagé par couleur) : tache ronde douce (halos, étincelles).
    public static Material Additif(Color c) => Teinte(additifs, c, Rond);

    // Même chose avec un dégradé en travers seulement (traînées, lignes, faisceaux).
    public static Material Bande(Color c) => Teinte(bandes, c, Degrade);

    static Material Teinte(Dictionary<Color, Material> cache, Color c, Texture2D tex)
    {
        if (cache.TryGetValue(c, out var m) && m != null) return m;
        if (baseAdditif == null) baseAdditif = Resources.Load<Material>("Effets/FeuAdditif");
        m = baseAdditif != null ? new Material(baseAdditif) : new Material(Shader.Find("Sprites/Default"));
        m.mainTexture = tex;
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, c.a * 0.5f) * 1.6f);
        else m.color = c;
        cache[c] = m;
        return m;
    }

    static Texture2D Rond => rond != null ? rond : rond = Texture(64, (x, y) => Mathf.Sqrt(x * x + y * y));
    static Texture2D Degrade => bande != null ? bande : bande = Texture(64, (x, y) => Mathf.Abs(y));

    // Texture blanche dont l'alpha (et la couleur, pour l'additif) décroît avec la distance d au centre (0 à 1).
    static Texture2D Texture(int n, System.Func<float, float, float> distance)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Lueur" };
        var px = new Color[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Clamp01(distance((i + 0.5f) / n * 2f - 1f, (j + 0.5f) / n * 2f - 1f));
                float a = Mathf.Pow(1f - d, 2f) + 0.6f * Mathf.Pow(Mathf.Max(0f, 1f - d * 2.2f), 2f);
                a = Mathf.Clamp01(a);
                px[j * n + i] = new Color(a, a, a, a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    // Halo lumineux toujours face à la caméra.
    public static Transform Lueur(Transform parent, Vector3 local, Color c, float taille)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Lueur";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        go.transform.localScale = Vector3.one * taille;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = Additif(c);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.AddComponent<FaceCamera>();
        return go.transform;
    }

    // Traînée lumineuse derrière un projectile.
    public static TrailRenderer Trainee(GameObject go, Color c, float largeur, float duree)
    {
        var t = go.AddComponent<TrailRenderer>();
        t.sharedMaterial = Bande(c);
        t.time = duree;
        t.widthCurve = AnimationCurve.EaseInOut(0f, largeur, 1f, 0f);
        t.startColor = Color.white;
        t.endColor = new Color(1f, 1f, 1f, 0f);
        t.minVertexDistance = 0.08f;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.receiveShadows = false;
        return t;
    }

    // Gerbe d'étincelles (rafale unique), détruite à la fin.
    public static void Etincelles(Vector3 pos, Color c, int nombre, float vitesse, float taille = 0.12f, float gravite = 1f)
    {
        var go = new GameObject("Etincelles");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.2f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(vitesse * 0.4f, vitesse);
        main.startSize = new ParticleSystem.MinMaxCurve(taille * 0.5f, taille);
        main.startColor = c;
        main.gravityModifier = gravite;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)nombre) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.1f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Additif(c);
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 2.5f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    static Material matPoussiere;

    // Bouffée de poussière qui roule au ras du sol vers l'extérieur (pas, réceptions, coups au sol).
    public static void Poussiere(Vector3 sol, float rayon, int nombre)
    {
        var go = new GameObject("Poussiere");
        go.transform.position = sol + Vector3.up * 0.15f;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // cercle d'émission à plat
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
        main.startSpeed = 0f;
        float t = Mathf.Clamp(rayon * 0.6f, 0.35f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(t * 0.7f, t * 1.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.72f, 0.64f, 0.52f, 0.7f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)nombre) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = rayon * 0.4f;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.z = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
        vel.radial = new ParticleSystem.MinMaxCurve(rayon * 1.5f, rayon * 2.5f);
        var lim = ps.limitVelocityOverLifetime;
        lim.enabled = true;
        lim.dampen = 0.15f;
        lim.limit = 0.4f;
        var taille = ps.sizeOverLifetime;
        taille.enabled = true;
        taille.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.4f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (matPoussiere == null)
        {
            var volute = Resources.Load<Material>("Effets/Volute");
            matPoussiere = volute != null ? new Material(volute) : new Material(Shader.Find("Sprites/Default"));
        }
        r.sharedMaterial = matPoussiere;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    // Éclair bref (bouche du fusil, impact) : un halo qui grossit et s'éteint.
    public static void Eclair(Vector3 pos, Color c, float taille, float duree = 0.12f)
    {
        var go = new GameObject("Eclair");
        go.transform.position = pos;
        Lueur(go.transform, Vector3.zero, c, taille);
        go.AddComponent<Fondu>().Init(duree, taille);
    }

    // Plombs du fusil : la boule du prefab Projectile est cachée, remplacée par un noyau chaud et une traînée.
    public static void HabillerPlomb(Projectile p)
    {
        foreach (var r in p.GetComponentsInChildren<Renderer>()) r.enabled = false;
        Lueur(p.transform, Vector3.zero, new Color(1f, 0.75f, 0.3f, 1f), 0.8f);
        Lueur(p.transform, Vector3.zero, new Color(1f, 0.95f, 0.8f, 1f), 0.35f);
        Trainee(p.gameObject, new Color(1f, 0.55f, 0.15f, 0.8f), 0.22f, 0.15f);
    }

    // Grenade : traînée verte et fumée toxique pendant le vol.
    public static void HabillerGrenade(GameObject g)
    {
        Trainee(g, new Color(0.4f, 1f, 0.3f, 0.6f), 0.18f, 0.3f);
        Lueur(g.transform, Vector3.zero, new Color(0.35f, 1f, 0.3f, 0.7f), 0.7f);
    }
}

// Quad tourné vers la caméra.
public class FaceCamera : MonoBehaviour
{
    void LateUpdate()
    {
        var c = Camera.main;
        if (c != null) transform.rotation = c.transform.rotation;
    }
}

// Grossit puis s'éteint, et se détruit.
public class Fondu : MonoBehaviour
{
    float duree, taille, age;
    public void Init(float d, float t) { duree = d; taille = t; }

    void Update()
    {
        age += Time.deltaTime;
        float k = age / Mathf.Max(0.01f, duree);
        transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.4f, k);
        if (k >= 1f) Destroy(gameObject);
    }
}

// Flaque toxique laissée par la grenade du chef au fusil : bouillonne, empoisonne les lutins qui marchent dedans,
// puis se résorbe.
public class FlaqueToxique : MonoBehaviour
{
    float rayon, fin, debut, dps, tick;
    Transform disque, bord;
    ParticleSystem bulles;

    public static FlaqueToxique Creer(Vector3 centre, float rayon, float duree, float degatsParSeconde)
    {
        var go = new GameObject("Flaque toxique");
        go.transform.position = centre + Vector3.up * 0.09f;
        var f = go.AddComponent<FlaqueToxique>();
        f.rayon = rayon; f.debut = Time.time; f.fin = Time.time + duree; f.dps = degatsParSeconde;

        f.disque = Plat(go.transform, "Liquide", new Color(0.25f, 0.6f, 0.12f, 0.75f), 0.01f, false);
        f.bord = Plat(go.transform, "Halo", new Color(0.4f, 1f, 0.25f, 0.5f), 0.02f, true);

        // bulles qui montent et éclatent
        var b = new GameObject("Bulles");
        b.transform.SetParent(go.transform, false);
        b.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = b.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startColor = new Color(0.45f, 1f, 0.3f, 0.8f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 14f * rayon;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = rayon * 0.9f;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.3f));
        var r = b.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = EffetsChefs.Additif(new Color(0.4f, 1f, 0.3f, 0.6f));
        ps.Play();
        f.bulles = ps;
        return f;
    }

    static Transform Plat(Transform parent, string nom, Color c, float y, bool additif)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nom;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, y, 0f);
        var r = go.GetComponent<Renderer>();
        r.material = additif ? EffetsChefs.Additif(c) : new Material(Shader.Find("Sprites/Default")) { color = c, renderQueue = 3001 };
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    void Update()
    {
        float age = Time.time - debut, reste = fin - Time.time;
        if (reste <= 0f) { Destroy(gameObject); return; }
        // s'étale à l'arrivée, ondule, se résorbe à la fin
        float k = Mathf.Clamp01(age / 0.3f) * Mathf.Clamp01(reste / 0.6f);
        float d = rayon * 2f * k * (1f + 0.04f * Mathf.Sin(Time.time * 5f));
        disque.localScale = new Vector3(d, 0.01f, d);
        float db = d * (1.05f + 0.05f * Mathf.Sin(Time.time * 7f));
        bord.localScale = new Vector3(db, 0.01f, db);
        if (reste < 0.6f && bulles.isEmitting) bulles.Stop();

        tick -= Time.deltaTime;
        if (tick > 0f) return;
        tick = 0.5f;
        var m = LutinsManager.Instance;
        if (m == null) return;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            Vector3 v = p.transform.position - transform.position; v.y = 0f;
            if (v.magnitude < rayon * k) PoisonLutin.Appliquer(p, dps, 2f, false);
        }
    }
}

// Orbe magique du dernier chef : noyau brillant, halo, traînée ; en ligne droite ou à tête chercheuse
// (elle tourne doucement vers sa cible). Gerbe d'étincelles quand elle éclate.
public class Orbe : MonoBehaviour
{
    public static readonly Color Vert = new Color(0.35f, 1f, 0.6f, 1f);
    public static readonly Color Violet = new Color(0.75f, 0.4f, 1f, 1f);
    public static readonly Color Or = new Color(1f, 0.8f, 0.35f, 1f);

    Vector3 vitesse;
    float degats, fin, rayon, tailleHalo;
    bool chercheuse;
    Transform cible, halo;
    Color couleur;

    public static Orbe Creer(Vector3 pos, Vector3 vitesseInitiale, float degats, Material mat, bool chercheuse, PlayerStats cible)
        => Creer(pos, vitesseInitiale, degats, chercheuse ? Violet : Vert, chercheuse ? 0.55f : 0.4f, chercheuse, cible);

    public static Orbe Creer(Vector3 pos, Vector3 vitesseInitiale, float degats, Color c, float taille, bool chercheuse, PlayerStats cible)
    {
        var go = new GameObject("Orbe");
        go.transform.position = pos;
        var o = go.AddComponent<Orbe>();
        o.couleur = c;
        o.rayon = taille * 0.4f;
        // cœur plein et lumineux (lisible même sur un sol clair), halo doux autour
        var coeur = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(coeur.GetComponent<Collider>());
        coeur.transform.SetParent(go.transform, false);
        coeur.transform.localScale = Vector3.one * taille * 0.55f;
        var rc = coeur.GetComponent<Renderer>();
        rc.sharedMaterial = Plein(Color.Lerp(c, Color.white, 0.55f));
        rc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rc.receiveShadows = false;
        o.halo = EffetsChefs.Lueur(go.transform, Vector3.zero, new Color(c.r, c.g, c.b, 0.6f), taille * 1.9f);
        o.tailleHalo = taille * 1.9f;
        EffetsChefs.Trainee(go, new Color(c.r, c.g, c.b, 0.5f), taille * 0.6f, 0.18f);
        o.vitesse = vitesseInitiale; o.degats = degats; o.chercheuse = chercheuse;
        o.cible = cible != null ? cible.transform : null;
        o.fin = Time.time + (chercheuse ? 5f : 4f);
        return o;
    }

    void Update()
    {
        if (Time.time > fin) { Eclater(); return; }
        halo.localScale = Vector3.one * tailleHalo * (1f + 0.06f * Mathf.Sin(Time.time * 12f));
        if (chercheuse && cible != null)
        {
            Vector3 vers = cible.position + Vector3.up * 0.6f - transform.position; vers.y = 0f;
            vitesse = Vector3.RotateTowards(vitesse, vers.normalized * vitesse.magnitude, 1.6f * Time.deltaTime, 0f);
        }
        Vector3 pas = vitesse * Time.deltaTime;
        if (pas.sqrMagnitude > 0f &&
            Physics.SphereCast(transform.position, rayon, pas.normalized, out var hit, pas.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            var lutin = hit.collider.GetComponentInParent<PlayerStats>();
            if (lutin != null)
            {
                if (!lutin.IsInvincible) { lutin.TakeDamage(degats, transform.position); Eclater(); return; }
            }
            else if (hit.collider.GetComponentInParent<Ennemi>() == null) { Eclater(); return; }
        }
        transform.position += pas;
    }

    static readonly Dictionary<Color, Material> pleins = new Dictionary<Color, Material>();
    static Material Plein(Color c)
    {
        if (pleins.TryGetValue(c, out var m) && m != null) return m;
        m = new Material(Shader.Find("Sprites/Default")) { color = c };
        return pleins[c] = m;
    }

    void Eclater()
    {
        EffetsChefs.Etincelles(transform.position, couleur, 6, 3f, 0.12f, 0.3f);
        EffetsChefs.Eclair(transform.position, couleur, 1.2f, 0.15f);
        Destroy(gameObject);
    }
}

// Météore de la pluie d'étoiles : tombe du ciel en diagonale sur une marque au sol et éclate.
public class Meteore : MonoBehaviour
{
    Vector3 depart, arrivee;
    float t, duree, degats, rayon;
    Transform marque;

    public static void Creer(Vector3 sol, float delai, float degats, float rayon, Transform marque)
    {
        var go = new GameObject("Météore");
        var m = go.AddComponent<Meteore>();
        m.arrivee = sol + Vector3.up * 0.2f;
        m.depart = sol + new Vector3(-3f, 12f, -3f);
        m.duree = delai; m.degats = degats; m.rayon = rayon; m.marque = marque;
        go.transform.position = m.depart;
        EffetsChefs.Lueur(go.transform, Vector3.zero, new Color(1f, 0.95f, 0.8f, 1f), 0.6f);
        EffetsChefs.Lueur(go.transform, Vector3.zero, Orbe.Or, 1.6f);
        EffetsChefs.Trainee(go, new Color(1f, 0.7f, 0.3f, 0.8f), 0.6f, 0.35f);
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / duree);
        transform.position = Vector3.Lerp(depart, arrivee, k * k);
        if (marque != null) EffetsBoss.Pulser(marque, k);
        if (k < 1f) return;
        if (marque != null) Destroy(marque.gameObject);
        EffetsChefs.Etincelles(arrivee, Orbe.Or, 24, 7f, 0.2f, 1.5f);
        ImpactBouclier.Creer(arrivee, Vector3.forward, rayon * 1.6f, 0.3f, 0f);
        EffetsChefs.Eclair(arrivee, Orbe.Or, rayon * 2.5f, 0.2f);
        LutinCamera.Shake(0.15f);
        var m = LutinsManager.Instance;
        if (m != null)
            foreach (var p in m.Players)
            {
                if (p == null || p.IsDead || p.IsInvincible) continue;
                Vector3 v = p.transform.position - arrivee; v.y = 0f;
                if (v.magnitude < rayon) p.TakeDamage(degats, arrivee);
            }
        Destroy(gameObject);
    }
}

// Lame volante de l'épée : croissant de lumière qui file au ras du sol et blesse au passage (une fois par lutin).
public class LameVolante : MonoBehaviour
{
    Vector3 vitesse;
    float degats, fin, largeur;
    readonly HashSet<PlayerStats> touches = new HashSet<PlayerStats>();

    public static void Creer(Vector3 pos, Vector3 vitesse, float degats, float largeur)
    {
        var go = new GameObject("Lame volante");
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vitesse));
        var l = go.AddComponent<LameVolante>();
        l.vitesse = vitesse; l.degats = degats; l.largeur = largeur; l.fin = Time.time + 1.6f;
        // croissant : arc de points vus de dessus, rendu par un LineRenderer additif épais au centre
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.positionCount = 13;
        for (int i = 0; i < 13; i++)
        {
            float a = Mathf.Lerp(-70f, 70f, i / 12f) * Mathf.Deg2Rad;
            lr.SetPosition(i, new Vector3(Mathf.Sin(a) * largeur * 0.5f, 0.35f, (Mathf.Cos(a) - 1f) * largeur * 0.3f));
        }
        lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(0.5f, 0.45f), new Keyframe(1f, 0.05f));
        lr.alignment = LineAlignment.View;
        lr.sharedMaterial = EffetsChefs.Bande(new Color(0.75f, 0.9f, 1f, 0.9f));
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        EffetsChefs.Trainee(go, new Color(0.6f, 0.8f, 1f, 0.5f), largeur * 0.6f, 0.15f);
    }

    void Update()
    {
        if (Time.time > fin) { Destroy(gameObject); return; }
        Vector3 pas = vitesse * Time.deltaTime;
        if (Physics.Raycast(transform.position + Vector3.up * 0.35f, vitesse.normalized, out var hit, pas.magnitude + 0.2f, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<PlayerStats>() == null && hit.collider.GetComponentInParent<Ennemi>() == null)
        {
            EffetsChefs.Etincelles(hit.point, new Color(0.7f, 0.9f, 1f), 12, 5f);
            Destroy(gameObject);
            return;
        }
        transform.position += pas;
        var m = LutinsManager.Instance;
        if (m == null) return;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead || p.IsInvincible || touches.Contains(p)) continue;
            Vector3 v = transform.InverseTransformPoint(p.transform.position);
            if (Mathf.Abs(v.x) < largeur * 0.5f && Mathf.Abs(v.z) < 0.6f) { touches.Add(p); p.TakeDamage(degats, transform.position); }
        }
    }
}

