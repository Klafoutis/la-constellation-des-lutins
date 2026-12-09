using UnityEngine;

// Étage 2 — gobelin très grand aux très longs bras.
// De loin : il se penche, arrache un pavé du sol (le pavé monte dans sa main pendant l'annonce,
// un trou reste par terre) et le lance en cloche sur le lutin. Le pavé retombe là où le lutin
// allait (un peu d'anticipation) ; un disque au sol montre où il va tomber.
// De près : ses longs bras balaient tout ce qui est devant lui (large zone, il faut s'éloigner ou esquiver).
// Il ne fuit pas : trop près, il préfère le balayage.
public class GobelinPaves : Ennemi
{
    enum Mode { Lancer, Balayage }

    [Header("Pavé")]
    [SerializeField] ProjectileEnCloche pave;
    [Tooltip("Main (enfant) où le pavé apparaît pendant l'annonce")]
    [SerializeField] Transform main;
    [Tooltip("Pavé visible dans la main pendant l'annonce (enfant, caché le reste du temps)")]
    [SerializeField] Transform paveEnMain;
    [Tooltip("Temps de vol du pavé : base + par unité de distance (s)")]
    [SerializeField] float dureeVolBase = 0.55f;
    [SerializeField] float dureeVolParUnite = 0.05f;
    [Tooltip("Part du déplacement du lutin anticipée (0 = vise où il est, 1 = où il sera)")]
    [SerializeField, Range(0f, 1f)] float anticipation = 0.5f;

    [Header("Balayage des longs bras")]
    [Tooltip("En dessous de cette distance, il balaie au lieu de lancer")]
    [SerializeField] float porteeBras = 2.6f;
    [Tooltip("Demi-angle de la zone balayée devant lui (degrés)")]
    [SerializeField] float angleBalayage = 75f;
    [SerializeField] float multiplicateurBalayage = 0.8f;
    [Tooltip("Bras (enfants) : se lèvent pendant l'annonce et s'abattent au balayage")]
    [SerializeField] Transform brasGauche, brasDroit;
    [Tooltip("Modèle animé : reçoit Mode (0 = lancer, 1 = balayage) ; les clips d'annonce et d'attaque en dépendent")]
    [SerializeField] Animator animator;
    [Tooltip("Délai avant que le pavé apparaisse dans la main pendant l'annonce (le temps de se pencher)")]
    [SerializeField] float delaiPaveEnMain = 0.45f;

    Mode mode;
    float animBras; // 0 = bras baissés, 1 = levés
    Quaternion reposGauche, reposDroit;
    float tempsAnnonce;
    static readonly int ModeId = Animator.StringToHash("Mode");

    void Reset()
    {
        vieMax = 60f;
        degats = 14f;
        vitesse = 1.8f;
        portee = 8f;
        dureePreparation = 0.9f;
        dureeRecuperation = 1.6f;
        forceRecul = 3f;
        dureeEtourdi = 0.15f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (paveEnMain != null) paveEnMain.gameObject.SetActive(false);
        if (brasGauche != null) reposGauche = brasGauche.localRotation;
        if (brasDroit != null) reposDroit = brasDroit.localRotation;
    }

    // Trop loin : avance. À portée de lancer : reste sur place.
    protected override Vector3 Direction(Vector3 versCible) =>
        versCible.magnitude > portee ? versCible.normalized : Vector3.zero;

    // Choisit son attaque au moment de l'annonce.
    protected override bool PeutAttaquer(Vector3 versCible)
    {
        mode = versCible.magnitude < porteeBras ? Mode.Balayage : Mode.Lancer;
        if (animator != null) animator.SetInteger(ModeId, (int)mode);
        return true;
    }

    protected override Vector3 Comportement()
    {
        var deplacement = base.Comportement();
        MettreAJourVisuel();
        return deplacement;
    }

    protected override void Attaquer()
    {
        if (paveEnMain != null) paveEnMain.gameObject.SetActive(false);
        animBras = -0.6f; // bras abattus
        if (cible == null) return;
        if (mode == Mode.Balayage) Balayer();
        else LancerPave();
    }

    void LancerPave()
    {
        if (pave == null) return;
        Vector3 depart = main != null ? main.position : transform.position + Vector3.up * 2.4f;
        Vector3 vise = cible.transform.position;
        float distance = Plat(vise - depart).magnitude;
        float duree = dureeVolBase + distance * dureeVolParUnite;
        var cc = cible.GetComponent<CharacterController>();
        if (cc != null) vise += Plat(cc.velocity) * duree * anticipation;

        var p = Instantiate(pave, depart, Random.rotation);
        p.Lancer(vise, duree, Degats, FacteurDifficulte);
        Trou();
    }

    void Balayer()
    {
        var m = LutinsManager.Instance;
        if (m == null) return;
        LutinCamera.Shake(0.15f);
        ImpactsGobelins.Balayage(transform.position, transform.forward, porteeBras, angleBalayage);
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead || p.IsInvincible) continue;
            Vector3 d = Plat(p.transform.position - transform.position);
            if (d.magnitude > porteeBras + 0.6f) continue;
            if (d.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, d) > angleBalayage) continue;
            p.TakeDamage(Degats * multiplicateurBalayage, transform.position);
        }
    }

    // Visuel provisoire : le pavé apparaît dans la main pendant l'annonce, les bras se lèvent puis s'abattent.
    void MettreAJourVisuel()
    {
        bool prepare = phase == Phase.Preparation;
        tempsAnnonce = prepare ? tempsAnnonce + Time.deltaTime : 0f;
        if (paveEnMain != null)
        {
            bool montrer = prepare && mode == Mode.Lancer && tempsAnnonce >= (animator != null ? delaiPaveEnMain : 0f);
            if (paveEnMain.gameObject.activeSelf != montrer) paveEnMain.gameObject.SetActive(montrer);
        }
        float voulu = prepare ? 1f : 0f;
        animBras = Mathf.MoveTowards(animBras, voulu, Time.deltaTime * (prepare ? 1.5f : 3f));
        float angle = Mathf.Clamp(animBras, -0.6f, 1f) * 110f; // bras pendants : levés vers l'arrière, abattus vers l'avant
        if (brasGauche != null) brasGauche.localRotation = reposGauche * Quaternion.Euler(angle, 0f, 0f);
        if (brasDroit != null) brasDroit.localRotation = reposDroit * Quaternion.Euler(angle, 0f, 0f);
    }

    // Trou provisoire à ses pieds, là où il a arraché le pavé (disparaît après quelques secondes).
    void Trou()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Trou de pavé";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = transform.position + transform.forward * 0.9f + Vector3.up * 0.02f;
        go.transform.localScale = new Vector3(0.7f, 0.005f, 0.5f);
        go.transform.rotation = transform.rotation;
        var r = go.GetComponent<Renderer>();
        r.material.color = new Color(0.12f, 0.1f, 0.09f);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go, 6f);
    }

    protected override void OnMort()
    {
        if (paveEnMain != null) paveEnMain.gameObject.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, porteeBras);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, portee);
    }
}
