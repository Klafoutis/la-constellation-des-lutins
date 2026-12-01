using System.Collections.Generic;
using UnityEngine;

// Étage 3 — lutin avec un dispositif électrique dans le dos.
// Il blesse au contact en permanence (petite décharge dès qu'on le touche). Il court vers le lutin
// le plus proche ; une fois tout près, sa bobine se charge et grossit (annonce) puis il libère
// une décharge autour de lui : plus de dégâts, dans un rayon plus large que le contact.
// Il faut donc frapper puis s'écarter (ou esquiver) quand sa bobine grossit.
public class LutinElectrique : Ennemi
{
    static readonly Color Electrique = new Color(0.45f, 0.85f, 1f);

    [Header("Contact")]
    [SerializeField] float degatsContact = 5f;
    [Tooltip("Distance de contact ajoutée au rayon du lutin électrique")]
    [SerializeField] float margeContact = 0.25f;

    [Header("Décharge")]
    [SerializeField] float rayonDecharge = 1.8f;
    [SerializeField] float dureeDecharge = 0.4f;
    [Tooltip("Bobine dans le dos (enfant) : grossit pendant la charge")]
    [SerializeField] Transform bobine;

    readonly HashSet<PlayerStats> touchesDecharge = new HashSet<PlayerStats>();
    float decharge; // temps restant de la décharge en cours
    float tCharge;  // temps passé à charger la bobine
    Transform aura;
    Vector3 tailleBobine = Vector3.one;

    void Reset()
    {
        vieMax = 45f;
        degats = 10f;      // dégâts de la décharge
        vitesse = 3f;
        portee = 1.4f;
        dureePreparation = 0.7f;
        dureeRecuperation = 1.2f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (bobine != null) tailleBobine = bobine.localScale;
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Décharge";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * 0.5f;
        var r = go.GetComponent<Renderer>();
        r.material.color = Electrique;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.SetActive(false);
        aura = go.transform;
    }

    protected override void Attaquer()
    {
        decharge = dureeDecharge;
        touchesDecharge.Clear();
        aura.gameObject.SetActive(true);
        LutinCamera.Shake(0.12f);
    }

    protected override Vector3 Comportement()
    {
        var deplacement = base.Comportement();

        if (decharge > 0f)
        {
            decharge -= Time.deltaTime;
            BlesserLutinsAutour(transform.position, rayonDecharge, Degats, touchesDecharge);
            float k = 1f - Mathf.Clamp01(decharge / dureeDecharge);
            float d = rayonDecharge * 2f * Mathf.Lerp(0.5f, 1f, k) * Random.Range(0.92f, 1.05f); // grésille
            aura.localScale = new Vector3(d, d * 0.5f, d) / Mathf.Max(0.01f, transform.lossyScale.x);
            if (decharge <= 0f) aura.gameObject.SetActive(false);
        }

        // Contact : petite décharge dès qu'un lutin le touche.
        BlesserLutinsAutour(transform.position, Rayon + margeContact, degatsContact * FacteurDifficulte);

        // La bobine grossit régulièrement pendant la charge (sans clignoter).
        tCharge = phase == Phase.Preparation ? tCharge + Time.deltaTime : 0f;
        if (bobine != null)
        {
            float k = Mathf.Clamp01(tCharge / Mathf.Max(0.01f, dureePreparation * MultiplicateurDureeAttaque));
            bobine.localScale = tailleBobine * (1f + k * 0.5f);
        }
        return deplacement;
    }

    protected override void OnMort()
    {
        decharge = 0f;
        if (aura != null) aura.gameObject.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Electrique;
        Gizmos.DrawWireSphere(transform.position, rayonDecharge);
    }
}
