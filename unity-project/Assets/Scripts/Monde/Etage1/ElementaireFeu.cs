using UnityEngine;

// Étage 1 — élémentaire de feu : une flamme qui court au sol et éclaire autour d'elle.
// Il n'a pas de coup à préparer : il file sur le lutin le plus proche, en serpentant, et le brûle au contact.
// Après avoir brûlé quelqu'un, il s'écarte un court instant puis revient à la charge (il ne reste pas collé).
// En courant, la flamme se penche vers l'arrière et laisse derrière elle une traînée de petites flammes
// qui s'éteignent vite (visuel seulement, elles ne blessent pas). Peu de vie, il vole loin quand on le frappe.
// La lumière (Light enfant) vacille comme une flamme et s'éteint à sa mort.
// L'invincibilité du lutin après un coup évite qu'il perde de la vie à chaque image.
public class ElementaireFeu : Ennemi
{
    [Header("Brûlure au contact")]
    [Tooltip("Distance de contact ajoutée au rayon de la flamme")]
    [SerializeField] float margeContact = 0.2f;
    [Tooltip("Temps pendant lequel il s'écarte après avoir brûlé un lutin (s)")]
    [SerializeField] float dureeEcart = 0.6f;

    [Header("Course")]
    [Tooltip("Serpente sur le côté pendant l'approche (0 = tout droit)")]
    [SerializeField] float amplitudeOndulation = 0.6f;
    [Tooltip("Ondulations par seconde")]
    [SerializeField] float frequenceOndulation = 1.2f;

    [Header("Flamme")]
    [Tooltip("Flamme (enfant) : vacille et se penche vers l'arrière quand il court")]
    [SerializeField] Transform flamme;
    [Tooltip("Inclinaison maximale de la flamme en pleine course (degrés)")]
    [SerializeField] float inclinaisonMax = 30f;

    [Header("Traînée de feu")]
    [Tooltip("Temps entre deux petites flammes laissées au sol (s). 0 = pas de traînée")]
    [SerializeField] float intervalleTrainee = 0.08f;
    [Tooltip("Durée de vie d'une petite flamme de la traînée (s)")]
    [SerializeField] float dureeTrainee = 0.5f;
    [SerializeField] float tailleTrainee = 0.3f;

    [Header("Lumière")]
    [SerializeField] Light lumiere;
    [Tooltip("Variation de l'intensité de la lumière (0 = fixe)")]
    [SerializeField, Range(0f, 1f)] float vacillement = 0.3f;

    float ecartJusqua;
    float graine;
    float intensiteBase;
    float prochaineTrainee;
    float inclinaison;
    Vector3 tailleFlamme = Vector3.one;
    Quaternion reposFlamme = Quaternion.identity;

    void Reset()
    {
        vieMax = 15f;
        degats = 6f;       // brûlure au contact
        vitesse = 4f;
        portee = 0f;       // jamais d'arrêt : il file au contact
        forceRecul = 9f;
        dureeEtourdi = 0.4f;
    }

    protected override void Awake()
    {
        base.Awake();
        graine = Random.Range(0f, 100f);
        if (lumiere == null) lumiere = GetComponentInChildren<Light>();
        if (lumiere != null) intensiteBase = lumiere.intensity;
        if (flamme != null)
        {
            tailleFlamme = flamme.localScale;
            reposFlamme = flamme.localRotation;
        }
    }

    // Toujours en mouvement : vers le lutin (en serpentant), ou à l'écart juste après l'avoir brûlé.
    protected override Vector3 Direction(Vector3 versCible)
    {
        if (versCible.sqrMagnitude < 0.0001f) return transform.forward;
        Vector3 vers = versCible.normalized;
        if (Time.time < ecartJusqua) return -vers;
        Vector3 cote = new Vector3(vers.z, 0f, -vers.x);
        float ondulation = Mathf.Sin((Time.time + graine) * frequenceOndulation * Mathf.PI * 2f) * amplitudeOndulation;
        return (vers + cote * ondulation).normalized;
    }

    // Pas de coup préparé : tout passe par le contact.
    protected override void Attaquer() { }

    protected override Vector3 Comportement()
    {
        var deplacement = base.Comportement();
        if (BlesserLutinsAutour(transform.position, Rayon + margeContact, Degats))
            ecartJusqua = Time.time + dureeEcart;
        return deplacement;
    }

    // Visuel : la flamme vacille et se penche en courant, laisse une traînée ; la lumière vacille (et s'éteint à la mort).
    void LateUpdate()
    {
        float t = (Time.time + graine) * 9f;
        float vitesseSol = EstMort || corps == null || !corps.enabled ? 0f : Plat(corps.velocity).magnitude;

        if (flamme != null && !EstMort)
        {
            float bx = Mathf.PerlinNoise(t, graine) * 2f - 1f;
            float by = Mathf.PerlinNoise(graine, t) * 2f - 1f;
            flamme.localScale = Vector3.Scale(tailleFlamme, new Vector3(1f + bx * 0.12f, 1f + by * 0.25f, 1f + bx * 0.12f));
            float voulue = Mathf.Clamp01(vitesseSol / Mathf.Max(0.1f, vitesse)) * inclinaisonMax;
            inclinaison = Mathf.Lerp(inclinaison, voulue, 1f - Mathf.Exp(-10f * Time.deltaTime));
            flamme.localRotation = reposFlamme * Quaternion.Euler(-inclinaison, 0f, 0f); // le haut part vers l'arrière
        }

        if (intervalleTrainee > 0f && vitesseSol > 0.5f && Time.time >= prochaineTrainee)
        {
            prochaineTrainee = Time.time + intervalleTrainee;
            FlammeAuSol.Creer(transform.position, tailleTrainee, rendu != null ? rendu.sharedMaterial : null, dureeTrainee);
        }

        if (lumiere == null) return;
        if (EstMort)
        {
            lumiere.intensity = Mathf.MoveTowards(lumiere.intensity, 0f, intensiteBase * 3f * Time.deltaTime);
            return;
        }
        float bruit = Mathf.PerlinNoise(t, graine + 7f) * 2f - 1f;
        lumiere.intensity = intensiteBase * (1f + bruit * vacillement);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.4f, Rayon + margeContact);
    }
}
