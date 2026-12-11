using UnityEngine;

// L'étoile volée par le magicien (blender/etoile_magique.py) : cristal doré qui tourne sur lui-même, entouré d'un
// halo de lumière qui palpite, de deux anneaux magiques qui tournent autour de lui et d'étincelles.
// Phase 1 : sertie dans le thorax du dragon (accrochée à l'os « Etoile », elle anime la statue).
// Brisure du dragon : elle s'arrache des débris et vole jusqu'à la main gauche du magicien (VolerVers).
// Phase 2 : elle flotte au-dessus de sa main comme un sort prêt à partir.
public class EtoileMagicien : MonoBehaviour
{
    [Tooltip("Main à suivre (vide : l'étoile reste à sa place, par exemple sertie dans le dragon)")]
    public Transform main;
    public float hauteur = 0.2f, taille = 1f;
    [Tooltip("Cristal (tourne sur lui-même)")]
    public Transform cristal;
    [Tooltip("Anneaux magiques (tournent autour de l'étoile, chacun sur son axe)")]
    public Transform[] anneaux = new Transform[0];
    [Tooltip("Matériau additif du halo et des étincelles (dégradé radial)")]
    public Material materiauHalo;
    public Color couleur = new Color(1f, 0.82f, 0.42f);
    public float tailleHalo = 1.4f, intensite = 1.6f, portee = 4f;

    Light lueur;
    Transform halo;
    Vector3 echelle;
    Quaternion[] axes;
    float vol = -1f, dureeVol, tailleDepart;
    Vector3 departVol;

    void Awake()
    {
        echelle = Vector3.one;
        lueur = new GameObject("Lueur").AddComponent<Light>();
        lueur.transform.SetParent(transform, false);
        lueur.type = LightType.Point;
        lueur.color = couleur;
        lueur.range = portee;
        lueur.intensity = intensite;
        lueur.shadows = LightShadows.None;
        axes = new Quaternion[anneaux.Length];
        for (int i = 0; i < anneaux.Length; i++)
            axes[i] = Quaternion.Euler(i == 0 ? 70f : -60f, i == 0 ? 0f : 35f, 0f);   // inclinaison propre à chaque anneau
        if (materiauHalo != null)
        {
            halo = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            halo.name = "Halo";
            Destroy(halo.GetComponent<Collider>());
            halo.SetParent(transform, false);
            var r = halo.GetComponent<Renderer>();
            r.sharedMaterial = materiauHalo;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Etincelles();
        }
    }

    // Petites étincelles dorées qui tournent autour de l'étoile et s'éteignent.
    void Etincelles()
    {
        var go = new GameObject("Etincelles");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        m.startSpeed = 0.15f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        m.startColor = new ParticleSystem.MinMaxGradient(couleur, Color.white);
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.maxParticles = 40;
        var em = ps.emission;
        em.rateOverTime = 18f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.35f;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.orbitalY = new ParticleSystem.MinMaxCurve(2.5f);
        vel.y = new ParticleSystem.MinMaxCurve(0.25f);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(couleur, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = materiauHalo;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    // L'étoile quitte sa place (thorax du dragon) et vole jusqu'à la main en décrivant un arc.
    public void VolerVers(Transform nouvelleMain, float duree, float nouvelleTaille)
    {
        tailleDepart = taille;
        taille = nouvelleTaille;
        transform.SetParent(nouvelleMain != null ? nouvelleMain.root : null, true);
        main = nouvelleMain;
        departVol = transform.position;
        dureeVol = Mathf.Max(0.05f, duree);
        vol = 0f;
    }

    void LateUpdate()
    {
        float t = Time.time;
        if (main != null)
        {
            Vector3 cible = main.position + Vector3.up * (hauteur + Mathf.Sin(t * 2.4f) * 0.025f);
            if (vol >= 0f)
            {
                vol += Time.deltaTime / dureeVol;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(vol));
                transform.position = Vector3.Lerp(departVol, cible, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
                if (vol >= 1f) vol = -1f;
            }
            else transform.position = cible;
            transform.rotation = Quaternion.identity;
        }
        // Le cristal tourne sur lui-même autour de son axe vertical ; les anneaux tournent chacun sur leur axe.
        if (cristal != null) cristal.localRotation = Quaternion.Euler(0f, t * 90f, 0f);
        for (int i = 0; i < anneaux.Length; i++)
            if (anneaux[i] != null) anneaux[i].localRotation = Quaternion.Euler(0f, t * (i == 0 ? 35f : -25f), 0f) * axes[i] * Quaternion.Euler(0f, t * (i == 0 ? 80f : -110f), 0f);
        // taille : taille dans le monde (indépendante de l'échelle du parent : os du dragon, magicien)
        float p = 1f + Mathf.Sin(t * 5f) * 0.06f;
        float tl = vol >= 0f ? Mathf.Lerp(tailleDepart, taille, Mathf.Clamp01(vol)) : taille;
        var parent = transform.parent;
        float ep = parent != null ? Mathf.Max(0.001f, parent.lossyScale.x) : 1f;
        transform.localScale = echelle * (tl * p / ep);
        if (lueur != null) lueur.intensity = intensite * (0.9f + Mathf.Sin(t * 5f) * 0.2f);
        if (halo != null)
        {
            var cam = Camera.main;
            if (cam != null) halo.rotation = Quaternion.LookRotation(halo.position - cam.transform.position, cam.transform.up);
            halo.localScale = Vector3.one * tailleHalo * (1f + Mathf.Sin(t * 3.3f) * 0.12f);
        }
    }
}
