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
    [Tooltip("Élastiques (pivot à la pointe de la fourche, bande tendue vers la poche au repos) : suivent la poche")]
    [SerializeField] Transform[] elastiques;
    [Tooltip("Distance dont la poche recule quand l'élastique est tendu")]
    [SerializeField] float tension = 0.35f;
    [SerializeField] float vitesseCaillou = 11f;
    [Tooltip("Part du déplacement du lutin anticipée (0 = vise où il est, 1 = où il sera)")]
    [SerializeField, Range(0f, 1f)] float anticipation = 0.3f;
    [Tooltip("En dessous de cette distance, il recule au lieu de tirer")]
    [SerializeField] float distanceMin = 3.5f;

    Vector3 reposPoche;
    float tPreparation;
    float tRecul; // 1 au tir, redescend à 0
    MarcheStatue marche;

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
        marche = GetComponent<MarcheStatue>();
        if (caillouEnPoche != null) caillouEnPoche.SetActive(false);
        PreparerElastiques();
    }

    // Chaque élastique passe sous un support orienté de sa pointe vers la poche : tourner le support et l'allonger
    // sur son axe z suffit à garder la bande tendue entre la fourche et la poche.
    Transform[] supports;
    float[] longueursRepos;
    void PreparerElastiques()
    {
        if (elastiques == null || poche == null) return;
        supports = new Transform[elastiques.Length];
        longueursRepos = new float[elastiques.Length];
        for (int i = 0; i < elastiques.Length; i++)
        {
            var e = elastiques[i];
            if (e == null) continue;
            Vector3 vers = e.parent.InverseTransformPoint(poche.position) - e.localPosition;
            var s = new GameObject(e.name + " (tension)").transform;
            s.SetParent(e.parent, false);
            s.localPosition = e.localPosition;
            s.localRotation = Quaternion.LookRotation(vers);
            e.SetParent(s, true);
            supports[i] = s;
            longueursRepos[i] = Mathf.Max(0.001f, vers.magnitude);
        }
    }

    void SuivreElastiques()
    {
        if (supports == null) return;
        for (int i = 0; i < supports.Length; i++)
        {
            var s = supports[i];
            if (s == null) continue;
            Vector3 vers = s.parent.InverseTransformPoint(poche.position) - s.localPosition;
            if (vers.sqrMagnitude < 1e-6f) continue;
            s.localRotation = Quaternion.LookRotation(vers);
            s.localScale = new Vector3(1f, 1f, vers.magnitude / longueursRepos[i]);
        }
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
        tRecul = 1f;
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
        tRecul = Mathf.MoveTowards(tRecul, 0f, Time.deltaTime / 0.45f);
        // Au lâcher, la poche file vers l'avant, dépasse la fourche et rebondit avant de se calmer.
        float r = 1f - tRecul;
        float rebond = tRecul > 0f ? Mathf.Sin(r * Mathf.PI * 3f) * tRecul * 0.22f : 0f;
        poche.localPosition = reposPoche + Vector3.back * tension * k + Vector3.forward * rebond;
        if (marche != null)
        {
            // Il s'arc-boute en arrière en tendant l'élastique (avec un léger tremblement), puis le tir le
            // secoue : à-coup en arrière, petit saut, et il revient d'aplomb.
            float tremble = Mathf.Sin(Time.time * 60f) * 1.2f * Mathf.Max(0f, k - 0.7f) / 0.3f;
            float secousse = tRecul * tRecul;
            marche.Poser(-10f * k + tremble - 16f * secousse + 6f * Mathf.Sin(r * Mathf.PI) * tRecul,
                         -0.04f * k + 0.05f * Mathf.Sin(r * Mathf.PI) * tRecul,
                         4f * k);
        }
        SuivreElastiques();
    }

    protected override void OnMort()
    {
        if (caillouEnPoche != null) caillouEnPoche.SetActive(false);
    }
}
