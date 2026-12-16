using System.Collections.Generic;
using UnityEngine;

// Salle du boss de l'étage 2 : l'ancienne bibliothèque des gnomes, pillée par les gobelins (Roman, 16/12).
// Lore : seuls les quatre chefs savent qu'une porte et un escalier secrets, cachés dans cette bibliothèque, montent
// dans la tour (les gobelins ont détruit l'escalier qui menait à l'étage des gnomes).
// - Salle « sombre » : la lumière vient des chandeliers (imaginaires, comme à l'étage 1) toujours allumés au-dessus
//   du centre, qui vacillent ; les braises du feu éteint rougeoient et fument.
// - Pages : quelques pages tourbillonnent dans la fumée du feu ; les coups de marteau en soulèvent d'autres
//   (Souffle, appelé par le boss).
// - Trône : les chefs y sont assis au début (BossEtage2 lit PointTrone, PointReception, livreLecture).
// - Porte secrète : le rayonnage du fond pivote vers l'escalier quand la barrière s'ouvre (étoile récupérée).
public class SalleBibliotheque : MonoBehaviour
{
    [Header("Lumières")]
    [SerializeField] Light[] chandeliers = new Light[0];
    [SerializeField] Light braises;
    [SerializeField] Light grimoire;

    [Header("Feu éteint")]
    [SerializeField] Transform feu;
    [SerializeField] Material fumee;

    [Header("Pages")]
    [SerializeField] Mesh page;
    [SerializeField] Material papier;

    [Header("Trône des chefs")]
    [Tooltip("Assise du trône : le boss y est posé au début (repère de la salle)")]
    [SerializeField] Vector3 trone = new Vector3(0f, 0.8f, 6.1f);
    [Tooltip("Où les chefs se reçoivent en sautant du trône")]
    [SerializeField] Vector3 reception = new Vector3(0f, 0f, 3.9f);
    [SerializeField] GameObject livreLecture;

    [Header("Porte secrète")]
    [SerializeField] Transform battant;
    [SerializeField] Porte barriere;
    [SerializeField] float angleOuverture = -96f, dureeOuverture = 2.8f;
    [Tooltip("Modèle de l'escalier secret : caché tant que la porte est fermée (il dépasse du mur du fond)")]
    [SerializeField] GameObject escalier;

    [Header("Côtés (la salle peut être tournée)")]
    [Tooltip("0 : mezzanine à droite, 1 : meubles bas à gauche, 2 : mezzanine à gauche, 3 : meubles bas à droite")]
    [SerializeField] GameObject[] cotes = new GameObject[0];

    static readonly List<SalleBibliotheque> salles = new List<SalleBibliotheque>();
    float[] intensites;
    ParticleSystem pagesAmbiance, pagesSouffle;
    float ouverture;
    bool poussiere;

    public Vector3 PointTrone => transform.TransformPoint(trone);
    public Vector3 PointReception => transform.TransformPoint(reception);
    public GameObject LivreLecture => livreLecture;

    public static SalleBibliotheque De(Component c)
    {
        var s = c != null ? c.GetComponentInParent<Salle>() : null;
        return s != null ? s.GetComponent<SalleBibliotheque>() : null;
    }

    void OnEnable() { if (!salles.Contains(this)) salles.Add(this); }
    void OnDisable() => salles.Remove(this);

    void Awake()
    {
        intensites = new float[chandeliers.Length];
        for (int i = 0; i < chandeliers.Length; i++) if (chandeliers[i] != null) intensites[i] = chandeliers[i].intensity;
        if (feu != null) Fumee();
        if (page != null && papier != null)
        {
            pagesAmbiance = Pages("Pages (fumée)", true);
            pagesSouffle = Pages("Pages (coups)", false);
        }
    }

    // (dans Start : le générateur tourne la salle après l'avoir instanciée)
    void Start()
    {
        // La caméra regarde vers +x +z : les murs de ce côté sont hauts, les autres bas. La mezzanine va contre le
        // mur haut (à droite si la salle a son cap en +z, à gauche si elle est tournée vers +x).
        if (cotes.Length == 4)
        {
            var d = transform.TransformDirection(Vector3.right);
            bool droite = d.x + d.z >= 0f;
            for (int i = 0; i < 4; i++) if (cotes[i] != null) cotes[i].SetActive((i < 2) == droite);
        }
        if (escalier != null) escalier.SetActive(false);
    }

    // ---------------------------------------------------------------- fumée du feu éteint
    void Fumee()
    {
        var go = new GameObject("Fumee");
        go.transform.SetParent(feu, false);
        go.transform.localPosition = Vector3.up * 0.15f;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.loop = true; m.playOnAwake = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 6.5f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.4f, 0.4f, 0.32f), new Color(0.3f, 0.29f, 0.3f, 0.24f));
        m.maxParticles = 40;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission; e.rateOverTime = 3.2f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.45f;
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.12f); v.y = new ParticleSystem.MinMaxCurve(0.35f, 0.6f); v.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.12f);
        var taille = ps.sizeOverLifetime; taille.enabled = true;
        taille.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2.6f));
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = fumee;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingFudge = 2f;
        ps.Play();
    }

    // ---------------------------------------------------------------- pages
    ParticleSystem Pages(string nom, bool ambiance)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(ambiance && feu != null ? feu : transform, false);
        go.transform.localPosition = ambiance ? Vector3.up * 0.3f : Vector3.zero;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.loop = ambiance; m.playOnAwake = ambiance;
        m.startLifetime = ambiance ? new ParticleSystem.MinMaxCurve(5f, 7f) : new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
        m.startSpeed = 0f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.1f);
        m.startRotation3D = true;
        m.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.gravityModifier = ambiance ? 0.012f : 0.09f;
        m.maxParticles = ambiance ? 14 : 80;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission; e.rateOverTime = ambiance ? 0.9f : 0f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = ambiance ? 0.6f : 0.4f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
        // (Unity veut le même mode pour x, y, z et pour les trois vitesses orbitales : tout en courbes)
        var zero = AnimationCurve.Constant(0f, 1f, 0f);
        v.x = new ParticleSystem.MinMaxCurve(1f, zero);
        v.z = new ParticleSystem.MinMaxCurve(1f, zero);
        v.orbitalX = new ParticleSystem.MinMaxCurve(1f, zero);
        v.orbitalZ = new ParticleSystem.MinMaxCurve(1f, zero);
        if (ambiance)
        {
            // les pages montent en tournant au-dessus du feu, puis retombent loin de lui
            v.orbitalY = new ParticleSystem.MinMaxCurve(1.2f, AnimationCurve.Constant(0f, 1f, 1f));
            v.radial = new ParticleSystem.MinMaxCurve(0.25f, AnimationCurve.Constant(0f, 1f, 1f));
            v.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, -0.6f));
        }
        else
        {
            v.radial = new ParticleSystem.MinMaxCurve(1.8f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            v.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 3.2f, 1f, -0.4f));
            v.orbitalY = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0.8f));
        }
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
        rot.x = new ParticleSystem.MinMaxCurve(-3f, 3f); rot.y = new ParticleSystem.MinMaxCurve(-2f, 2f); rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
        var bruit = ps.noise; bruit.enabled = true; bruit.strength = ambiance ? 0.25f : 0.5f; bruit.frequency = 0.6f;
        var taille = ps.sizeOverLifetime; taille.enabled = true;
        var courbe = new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.08f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f));
        taille.size = new ParticleSystem.MinMaxCurve(1f, courbe);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = page;
        r.sharedMaterial = papier;
        r.alignment = ParticleSystemRenderSpace.Local;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (ambiance) ps.Play();
        return ps;
    }

    // Un coup qui frappe le sol de la bibliothèque soulève des pages autour de lui.
    public static void Souffle(Vector3 point, float rayon)
    {
        foreach (var s in salles)
        {
            if (s == null || s.pagesSouffle == null) continue;
            var l = s.transform.InverseTransformPoint(point);
            if (Mathf.Abs(l.x) > 14f || Mathf.Abs(l.z) > 14f) continue;
            s.pagesSouffle.transform.position = point + Vector3.up * 0.1f;
            var sh = s.pagesSouffle.shape; sh.radius = rayon * 0.6f;
            s.pagesSouffle.Emit(Mathf.RoundToInt(5 + rayon * 3f));
            return;
        }
    }

    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < chandeliers.Length; i++)
            if (chandeliers[i] != null)
                chandeliers[i].intensity = intensites[i] * (0.9f + 0.1f * Mathf.PerlinNoise(t * 2.6f, i * 3.7f));
        if (braises != null) braises.intensity = 0.9f * (0.55f + 0.45f * Mathf.PerlinNoise(t * 1.3f, 9.1f));
        if (grimoire != null) grimoire.intensity = 0.7f * (0.75f + 0.25f * Mathf.Sin(t * 1.7f));

        // Porte secrète : suit la barrière de l'escalier.
        float cible = barriere != null && barriere.EstOuverte ? 1f : 0f;
        if (Mathf.Approximately(ouverture, cible)) return;
        if (cible > ouverture && !poussiere)
        {
            poussiere = true;
            if (escalier != null) escalier.SetActive(true);
            LutinCamera.Shake(0.3f);
            if (battant != null) EffetsChefs.Poussiere(battant.position + battant.right * 1.2f, 1.6f, 14);
        }
        ouverture = Mathf.MoveTowards(ouverture, cible, Time.deltaTime / dureeOuverture);
        float o = Mathf.SmoothStep(0f, 1f, ouverture);
        // un petit à-coup au départ (le mécanisme gnome se déverrouille), puis le rayonnage pivote vers l'escalier
        float deverrou = ouverture < 0.12f ? Mathf.Sin(ouverture / 0.12f * Mathf.PI) * 0.03f : 0f;
        if (battant != null) battant.localRotation = Quaternion.Euler(0f, angleOuverture * o + deverrou * 60f, 0f);
    }
}
