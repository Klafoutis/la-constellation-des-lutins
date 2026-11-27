using System.Collections.Generic;
using UnityEngine;

// Bouton d'attaque (T17) : coup d'épée au corps à corps devant le lutin.
// Le même bouton sert à interagir : si un objet interactif est à portée et que l'interaction
// est possible, on interagit ; sinon on attaque.
[RequireComponent(typeof(PlayerStats), typeof(LutinInput), typeof(LutinController))]
public class LutinAttack : MonoBehaviour
{
    [Tooltip("Épée (enfant) : pivote pendant le coup")]
    [SerializeField] Transform sword;
    [SerializeField] float swingDuration = 0.15f;
    [Tooltip("Couches touchées par l'épée et la détection d'interaction")]
    [SerializeField] LayerMask hitLayers = ~0;

    PlayerStats stats;
    LutinInput input;
    LutinController controller;
    float nextAttackTime;
    float swingTimer;

    static readonly Collider[] hits = new Collider[32];
    readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();

    public bool IsAttacking => swingTimer > 0f;

    // Pour l'animation et les sons : un coup d'épée part / le lutin interagit avec un objet.
    public event System.Action<LutinAttack> Attacked;
    public event System.Action<LutinAttack> Interacted;
    // Un coup d'épée touche une cible (effets des objets : brûlure, gel, magie astrale…).
    public event System.Action<LutinAttack, IDamageable, Collider> HitLanded;

    public PlayerStats Stats => stats;
    public Transform Sword => sword;

    // Portée réelle, objets compris (huile de girafe, champignon du bras).
    public float Reach => (stats != null ? stats.Settings : LutinSettings.Default).attackReach + RangeBonus;
    public float Radius => (stats != null ? stats.Settings : LutinSettings.Default).attackRadius + RangeBonus * 0.5f;
    float RangeBonus => stats != null ? Mathf.Max(0f, stats.GetEffectTotal(ItemEffect.AttackRange)) : 0f;

    // Balayage de l'épée fait par le code. LutinAnimator le coupe quand de vraies animations sont branchées.
    public bool ProceduralVisuals { get; set; } = true;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        input = GetComponent<LutinInput>();
        controller = GetComponent<LutinController>();
    }

    void Update()
    {
        UpdateSwingVisual();

        if (!input.AttackPressed || stats.IsDead || controller.IsDodging) return;

        if (TryInteract()) return;

        if (Time.time >= nextAttackTime)
            Attack();
    }

    bool TryInteract()
    {
        var s = stats.Settings;
        int count = Physics.OverlapSphereNonAlloc(transform.position, s.interactRadius, hits, hitLayers, QueryTriggerInteraction.Collide);

        IInteractable best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            var interactable = hits[i].GetComponentInParent<IInteractable>();
            if (interactable == null || !interactable.CanInteract(stats)) continue;
            float d = (hits[i].transform.position - transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = interactable; }
        }

        if (best == null) return false;
        Interacted?.Invoke(this);
        best.Interact(stats);
        return true;
    }

    void Attack()
    {
        var s = stats.Settings;
        // Négatif possible (champignon du bras) : au pire 4 fois plus lent.
        float speedBonus = Mathf.Max(-0.75f, stats.GetEffectTotal(ItemEffect.AttackSpeed));
        nextAttackTime = Time.time + s.attackCooldown / (1f + speedBonus);
        swingTimer = swingDuration;
        Attacked?.Invoke(this);

        float damage = s.attackDamage + stats.GetEffectTotal(ItemEffect.AttackDamage);
        Vector3 center = transform.position + controller.Facing * Reach;
        int count = Physics.OverlapSphereNonAlloc(center, Radius, hits, hitLayers, QueryTriggerInteraction.Collide);

        alreadyHit.Clear();
        for (int i = 0; i < count; i++)
        {
            var target = hits[i].GetComponentInParent<IDamageable>();
            if (target == null || !alreadyHit.Add(target)) continue; // un seul coup par cible
            target.TakeHit(damage, stats);
            HitLanded?.Invoke(this, target, hits[i]);
        }
    }

    // Visuel provisoire : l'épée balaie de gauche à droite.
    void UpdateSwingVisual()
    {
        if (swingTimer > 0f) swingTimer -= Time.deltaTime;
        if (sword == null || !ProceduralVisuals) return;
        if (swingTimer > 0f)
        {
            float t = 1f - Mathf.Clamp01(swingTimer / swingDuration);
            sword.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-70f, 70f, t), 0f);
        }
        else
        {
            sword.localRotation = Quaternion.identity;
        }
    }

    void OnDrawGizmosSelected()
    {
        var s = stats != null ? stats.Settings : LutinSettings.Default;
        Vector3 forward = controller != null ? controller.Facing : transform.forward;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + forward * (stats != null ? Reach : s.attackReach), stats != null ? Radius : s.attackRadius);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, s.interactRadius);
    }
}
