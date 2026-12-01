using UnityEngine;

// Étage 1 — statue de pierre d'un enfant avec un lance-pierre.
// Il garde ses distances (il recule si on s'approche), s'arrête et tend l'élastique (annonce : la
// pierre recule dans la poche du lance-pierre), puis tire une petite pierre en ligne droite, en visant
// un peu devant le lutin s'il bouge. Les pierres sont des projectiles normaux (l'esquive passe à
// travers, le joyau orbital et le hibou peuvent les détruire).
public class StatueLancePierre : Ennemi
{
    [Header("Lance-pierre")]
    [SerializeField] Projectile caillou;
    [Tooltip("Poche de l'élastique (enfant) : recule pendant l'annonce, départ de la pierre")]
    [SerializeField] Transform poche;
    [Tooltip("Pierre visible dans la poche pendant l'annonce (enfant, cachée le reste du temps)")]
    [SerializeField] GameObject caillouEnPoche;
    [Tooltip("Distance dont la poche recule quand l'élastique est tendu")]
    [SerializeField] float tension = 0.35f;
    [SerializeField] float vitesseCaillou = 11f;
    [Tooltip("Part du déplacement du lutin anticipée (0 = vise où il est, 1 = où il sera)")]
    [SerializeField, Range(0f, 1f)] float anticipation = 0.3f;
    [Tooltip("En dessous de cette distance, il recule au lieu de tirer")]
    [SerializeField] float distanceMin = 3.5f;

    Vector3 reposPoche;
    float tPreparation;

    void Reset()
    {
        vieMax = 20f;
        degats = 6f;       // par pierre
        vitesse = 2.6f;
        portee = 7f;
        dureePreparation = 0.65f;
        dureeRecuperation = 1.3f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (poche != null) reposPoche = poche.localPosition;
        if (caillouEnPoche != null) caillouEnPoche.SetActive(false);
    }

    // Trop loin : avance. Trop près : recule. Entre les deux : reste et tire.
    protected override Vector3 Direction(Vector3 versCible)
    {
        float d = versCible.magnitude;
        if (d > portee) return versCible.normalized;
        if (d < distanceMin) return -versCible.normalized;
        return Vector3.zero;
    }

    protected override Vector3 Comportement()
    {
        var deplacement = base.Comportement();
        MettreAJourElastique();
        return deplacement;
    }

    protected override void Attaquer()
    {
        if (caillouEnPoche != null) caillouEnPoche.SetActive(false);
        if (caillou == null || cible == null) return;
        Vector3 depart = poche != null ? poche.position : transform.position + Vector3.up * 0.7f + transform.forward * 0.5f;
        Vector3 vise = cible.transform.position + Vector3.up * 0.6f;
        var cc = cible.GetComponent<CharacterController>();
        if (cc != null) vise += Plat(cc.velocity) * (Plat(vise - depart).magnitude / vitesseCaillou) * anticipation;
        Vector3 dir = Plat(vise - depart).normalized;
        if (dir == Vector3.zero) dir = transform.forward;
        var p = Instantiate(caillou, depart, Quaternion.LookRotation(dir));
        p.Lancer(dir * vitesseCaillou, Degats);
    }

    // Visuel provisoire : la pierre apparaît dans la poche, qui recule à mesure que l'élastique se tend.
    void MettreAJourElastique()
    {
        bool prepare = phase == Phase.Preparation;
        tPreparation = prepare ? tPreparation + Time.deltaTime : 0f;
        if (caillouEnPoche != null && caillouEnPoche.activeSelf != prepare) caillouEnPoche.SetActive(prepare);
        if (poche == null) return;
        float k = prepare ? Mathf.Clamp01(tPreparation / Mathf.Max(0.01f, dureePreparation * MultiplicateurDureeAttaque)) : 0f;
        poche.localPosition = reposPoche + Vector3.back * tension * k;
    }

    protected override void OnMort()
    {
        if (caillouEnPoche != null) caillouEnPoche.SetActive(false);
    }
}
