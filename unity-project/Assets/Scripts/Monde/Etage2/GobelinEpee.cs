using System.Collections.Generic;
using UnityEngine;

// Étage 2 — petit gobelin à l'épée en fer oxydé.
// Il frappe comme le lutin : même combo de 3 coups d'épée (même balayage, CoupEpee), mêmes
// proportions de préparation / frappe / récupération (réglages du lutin), mais plus lent
// (« lenteur ») pour qu'on puisse l'esquiver. Avant le combo, il s'arrête (annonce).
// Petit élan vers l'avant pendant chaque frappe, comme le lutin.
// Animation : si un Animator est assigné, il reçoit les mêmes paramètres que celui du lutin
// (trigger « Attaque », int « Combo ») et le balayage fait par le code est coupé.
public class GobelinEpee : Ennemi
{
    [Header("Épée (même coup que le lutin)")]
    [Tooltip("Pivot de l'épée (enfant) : pivote pendant le coup, comme celle du lutin")]
    [SerializeField] Transform epee;
    [Tooltip("Animator du futur modèle (facultatif). Vide = balayage provisoire fait par le code")]
    [SerializeField] Animator animator;
    [SerializeField, Range(1, 3)] int coupsParCombo = 3;
    [Tooltip("Durées du coup du lutin multipliées par cette valeur (2,5 = 2,5 fois plus lent que le lutin)")]
    [SerializeField, Min(1f)] float lenteur = 2.5f;
    [Tooltip("Distance du centre du coup devant le gobelin")]
    [SerializeField] float allonge = 0.8f;
    [Tooltip("Rayon de la zone touchée")]
    [SerializeField] float rayonCoup = 0.7f;
    [Tooltip("Le 3e coup fait plus mal, comme celui du lutin")]
    [SerializeField] float multiplicateurDernierCoup = 1.5f;
    [Tooltip("Élan vers l'avant pendant la frappe (unités/s)")]
    [SerializeField] float elan = 3f;

    static readonly int AttaqueId = Animator.StringToHash("Attaque");
    static readonly int ComboId = Animator.StringToHash("Combo");
    static readonly Collider[] touches = new Collider[16];
    readonly HashSet<PlayerStats> dejaTouches = new HashSet<PlayerStats>();
    readonly HashSet<int> parametres = new HashSet<int>();

    bool enCombo;
    int coup;     // 0, 1, 2 : rang du coup dans le combo
    float t;

    void Reset()
    {
        vieMax = 30f;
        degats = 7f;
        vitesse = 3.2f;
        portee = 1.3f;
        dureePreparation = 0.45f;
        dureeRecuperation = 0.9f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            foreach (var p in animator.parameters) parametres.Add(p.nameHash);
        }
        if (epee != null) epee.localRotation = CoupEpee.Repos;
    }

    bool BalayageParLeCode => animator == null;

    // Fin de l'annonce : le combo commence (la récupération de base ne démarre qu'après le dernier coup).
    protected override void Attaquer()
    {
        enCombo = true;
        coup = 0;
        DebutCoup();
    }

    protected override Vector3 Comportement()
    {
        if (!enCombo) return base.Comportement();

        var s = LutinSettings.Default;
        float m = lenteur * MultiplicateurDureeAttaque;
        float w = s.attackWindup * m, a = s.attackActive * m;
        float r = (coup == 2 ? s.attackRecoveryFinisher : s.attackRecovery) * m;
        t += Time.deltaTime;

        // Pendant la préparation de chaque coup, il se tourne encore vers sa cible.
        if (t < w && cible != null) Tourner(Plat(cible.transform.position - transform.position));

        Vector3 deplacement = Vector3.zero;
        if (t >= w && t < w + a)
        {
            Frapper();
            deplacement = transform.forward * elan * MultiplicateurVitesse * ElanSelonDistance();
        }

        if (BalayageParLeCode && epee != null && t < w + a) epee.localRotation = CoupEpee.Pose(coup, t / (w + a));

        if (t >= w + a + r)
        {
            coup++;
            bool encorePres = cible != null && Plat(cible.transform.position - transform.position).magnitude < portee + 1.2f;
            if (coup < coupsParCombo && encorePres) DebutCoup();
            else FinCombo();
        }
        return deplacement;
    }

    void DebutCoup()
    {
        t = 0f;
        dejaTouches.Clear();
        if (animator != null)
        {
            if (parametres.Contains(ComboId)) animator.SetInteger(ComboId, coup);
            if (parametres.Contains(AttaqueId)) animator.SetTrigger(AttaqueId);
        }
    }

    void FinCombo()
    {
        enCombo = false;
        if (BalayageParLeCode && epee != null) epee.localRotation = CoupEpee.Repos;
        Changer(Phase.Recuperation, dureeRecuperation * MultiplicateurDureeAttaque);
    }

    // Pas d'élan si le lutin est déjà collé : il ne lui rentre pas dedans (comme le lutin).
    float ElanSelonDistance()
    {
        if (cible == null) return 1f;
        float gap = Plat(cible.transform.position - transform.position).magnitude - Rayon;
        return Mathf.Clamp01((gap - 0.5f) / 1f);
    }

    // Touche pendant toute la frappe, une seule fois par lutin et par coup.
    void Frapper()
    {
        Vector3 centre = transform.position + Vector3.up * 0.5f + transform.forward * allonge;
        int n = Physics.OverlapSphereNonAlloc(centre, rayonCoup, touches, ~0, QueryTriggerInteraction.Ignore);
        float d = Degats * (coup == 2 ? multiplicateurDernierCoup : 1f);
        for (int i = 0; i < n; i++)
        {
            var lutin = touches[i].GetComponentInParent<PlayerStats>();
            if (lutin == null || lutin.IsDead || !dejaTouches.Add(lutin)) continue;
            if (!lutin.IsInvincible) ImpactsGobelins.CoupEpee(lutin.transform.position + Vector3.up * 0.6f);
            lutin.TakeDamage(d, transform.position); // ignoré pendant l'esquive
        }
    }

    protected override void OnMort()
    {
        enCombo = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f + transform.forward * allonge, rayonCoup);
    }
}
