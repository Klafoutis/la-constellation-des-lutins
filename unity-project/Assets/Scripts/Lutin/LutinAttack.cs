using System.Collections.Generic;
using UnityEngine;

// Bouton d'attaque (T17) : combo de 3 coups d'épée, repris du prototype ExemplePF.
// - Ciblage automatique : le lutin vise toujours l'ennemi réveillé le plus proche (un losange tourne
//   au-dessus de lui) et le regarde en se déplaçant (pas chassés).
// - Chaque coup : préparation → coup (petit élan vers la cible, touche) → récupération.
//   Ré-appuyer pendant le coup enchaîne le suivant ; le 3e coup est plus fort et plus long.
// - L'esquive peut annuler la fin d'un coup (récupération).
// - Coup qui touche : petit arrêt sur image (hit-stop) et tremblement de la caméra.
// Le même bouton sert à interagir : si un objet interactif est à portée et que l'interaction
// est possible, on interagit ; sinon on attaque.
[RequireComponent(typeof(PlayerStats), typeof(LutinInput), typeof(LutinController))]
public class LutinAttack : MonoBehaviour
{
    enum Phase { Aucune, Preparation, Coup, Recuperation }

    [Tooltip("Épée (enfant) : pivote pendant le coup")]
    [SerializeField] Transform sword;
    [Tooltip("Couches touchées par l'épée et la détection d'interaction")]
    [SerializeField] LayerMask hitLayers = ~0;

    PlayerStats stats;
    LutinInput input;
    LutinController controller;

    Phase phase;
    float timer;
    int combo;               // 0, 1, 2 : rang du coup dans l'enchaînement
    float comboWindowUntil;
    bool buffered;
    Transform marker;

    static readonly Collider[] hits = new Collider[32];
    readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();

    public bool IsAttacking => phase != Phase.Aucune;
    // L'esquive est permise hors attaque, ou pendant la récupération d'un coup.
    public bool CanDodge => phase == Phase.Aucune || phase == Phase.Recuperation;
    public int Combo => combo;
    // Cible visée automatiquement (ennemi ou brasero invocateur le plus proche), ou null.
    public ICible Target { get; private set; }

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

    // Négatif possible (champignon du bras) : au pire 4 fois plus lent.
    float SpeedFactor => 1f + Mathf.Max(-0.75f, stats.GetEffectTotal(ItemEffect.AttackSpeed));
    float Windup => stats.Settings.attackWindup / SpeedFactor;
    float Active => stats.Settings.attackActive / SpeedFactor;
    float Recovery => (combo == 2 ? stats.Settings.attackRecoveryFinisher : stats.Settings.attackRecovery) / SpeedFactor;
    // Durée totale du coup en cours (préparation + coup + récupération) : l'animation du coup est calée dessus.
    public float DureeCoup => Windup + Active + Recovery;

    // Balayage de l'épée fait par le code. LutinAnimator le coupe quand de vraies animations sont branchées.
    public bool ProceduralVisuals { get; set; } = true;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        input = GetComponent<LutinInput>();
        controller = GetComponent<LutinController>();
    }

    // Dans Start et pas dans Awake : LutinAnimator coupe les visuels provisoires dans son Awake
    // (avec le modèle animé, l'épée est l'os de la main, que l'animation oriente).
    void Start()
    {
        if (sword != null && ProceduralVisuals) sword.localRotation = CoupEpee.Repos;
    }

    void OnEnable() => stats.Died += OnDied;
    void OnDisable() => stats.Died -= OnDied;

    void OnDestroy()
    {
        if (marker != null) Destroy(marker.gameObject);
    }

    void OnDied(PlayerStats _) => Cancel();

    void Update()
    {
        if (stats.IsDead || Time.deltaTime <= 0f) return;
        UpdateTarget();

        if (phase != Phase.Aucune)
        {
            UpdateAttack();
            return;
        }

        if (!input.AttackPressed || controller.IsDodging) return;
        if (TryInteract()) return;
        StartAttack();
    }

    // ---------- Ciblage automatique ----------

    // Ennemi réveillé le plus proche, sans changer de cible pour un écart minime (hystérésis d'1 unité).
    void UpdateTarget()
    {
        float maxDist = stats.Settings.autoTargetRange + RangeBonus;
        ICible best = null;
        float bestDist = float.MaxValue, currentDist = float.MaxValue;
        if (!Cibles.Valide(Target)) Target = null;
        // Boss prioritaire (dragon de l'étage 1) : toujours visé, sauf quand un autre ennemi (élémentaire) est à portée.
        var boss = BossBase.Actuel;
        bool prioritaire = boss != null && boss.CiblePrioritaire && !boss.EstMort && boss.EstReveille;
        foreach (var e in Ennemi.Tous)
        {
            if (e == null || e.EstMort || !e.EstReveille) continue; // pas de cible à travers les murs d'une salle voisine
            if (prioritaire && e == boss) continue;
            Comparer(e, maxDist, ref best, ref bestDist, ref currentDist);
        }
        if (prioritaire && best == null) { Target = boss; return; }
        foreach (var c in Cibles.Autres)
            if (Cibles.Valide(c)) Comparer(c, maxDist, ref best, ref bestDist, ref currentDist);
        if (Target != null && currentDist < float.MaxValue && best != Target && bestDist > currentDist - 1f) return;
        Target = best;
    }

    void Comparer(ICible c, float maxDist, ref ICible best, ref float bestDist, ref float currentDist)
    {
        Vector3 d = c.transform.position - transform.position;
        d.y = 0f;
        float dist = d.magnitude - c.Rayon;
        if (dist > maxDist) return;
        if (c == Target) currentDist = dist;
        if (dist < bestDist) { bestDist = dist; best = c; }
    }

    // Direction vers la cible (à plat), ou zéro.
    public Vector3 DirectionToTarget()
    {
        if (!Cibles.Valide(Target)) return Vector3.zero;
        Vector3 d = Target.transform.position - transform.position;
        d.y = 0f;
        return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.zero;
    }

    void LateUpdate()
    {
        bool show = Cibles.Valide(Target) && !stats.IsDead;
        if (marker == null)
        {
            if (!show) return;
            marker = CreateMarker();
        }
        if (show != marker.gameObject.activeSelf) marker.gameObject.SetActive(show);
        if (!show) return;
        float bob = Mathf.Sin(Time.unscaledTime * 5f) * 0.1f;
        marker.position = Target.transform.position + Vector3.up * (Target.Hauteur + 0.55f + bob + (stats.PlayerIndex - 1) * 0.45f);
        marker.rotation = Quaternion.Euler(45f, Time.unscaledTime * 180f, 45f);
    }

    Transform CreateMarker()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Cible P" + stats.PlayerIndex;
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = Vector3.one * 0.25f;
        var r = go.GetComponent<Renderer>();
        r.material.color = stats.PlayerIndex == 1 ? new Color(0.95f, 0.6f, 0.45f) : new Color(0.45f, 0.75f, 0.9f);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    // ---------- Interaction ----------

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

    // ---------- Combo ----------

    void StartAttack()
    {
        combo = Time.time < comboWindowUntil ? (combo + 1) % 3 : 0;
        phase = Phase.Preparation;
        timer = 0f;
        buffered = false;
        alreadyHit.Clear();

        // On frappe toujours vers la cible ; sans cible, vers le joystick ou devant soi.
        UpdateTarget();
        Vector3 dir = DirectionToTarget();
        controller.FaceNow(dir != Vector3.zero ? dir : controller.MoveDirection);
        Attacked?.Invoke(this);
    }

    void UpdateAttack()
    {
        float before = timer;
        timer += Time.deltaTime;
        float w = Windup, a = Active, r = Recovery;

        if (timer > w * 0.5f && input.AttackPressed) buffered = true;

        // Le coup touche pendant toute la phase active ; si une image très longue la saute, il touche quand même une fois.
        bool overlapsActive = before < w + a && timer >= w;
        if (timer < w) phase = Phase.Preparation;
        else if (timer < w + a) phase = Phase.Coup;
        else phase = Phase.Recuperation;
        if (overlapsActive) DoHit();

        UpdateSwingVisual(w, a);

        if (timer >= w + a + r)
        {
            comboWindowUntil = Time.time + stats.Settings.comboWindow;
            if (buffered && combo < 2) StartAttack();
            else
            {
                if (combo == 2) comboWindowUntil = 0f;
                EndAttack();
            }
        }
    }

    // Vitesse ajoutée par le coup (petit élan vers l'avant pendant la frappe), lue par LutinController.
    public Vector3 LungeVelocity
    {
        get
        {
            if (phase != Phase.Coup) return Vector3.zero;
            float lunge = stats.Settings.attackLunge * (combo == 2 ? 1.5f : 1f);
            if (Cibles.Valide(Target))
            {
                // Pas d'élan si l'ennemi est déjà à portée : on ne lui rentre pas dedans.
                Vector3 d = Target.transform.position - transform.position;
                d.y = 0f;
                float gap = d.magnitude - Target.Rayon;
                lunge *= Mathf.Clamp01((gap - 0.8f) / 1.2f);
            }
            return controller.Facing * lunge;
        }
    }

    void DoHit()
    {
        var s = stats.Settings;
        float damage = (s.attackDamage + stats.GetEffectTotal(ItemEffect.AttackDamage)) * (combo == 2 ? s.finisherMultiplier : 1f);
        // Zone touchée à mi-hauteur du lutin, devant lui (comme dans ExemplePF).
        Vector3 center = transform.position + Vector3.up * 0.6f + controller.Facing * Reach;
        int count = Physics.OverlapSphereNonAlloc(center, Radius, hits, hitLayers, QueryTriggerInteraction.Collide);

        bool any = false;
        for (int i = 0; i < count; i++)
        {
            var target = hits[i].GetComponentInParent<IDamageable>();
            if (target == null || !alreadyHit.Add(target)) continue; // un seul coup par cible et par coup
            if (target is Ennemi e && e.EstMort) continue;
            target.TakeHit(damage, stats);
            if (target is Ennemi touche) touche.Repousser(transform.position);
            HitLanded?.Invoke(this, target, hits[i]);
            any = true;
        }
        if (any)
        {
            HitStop.Declencher(combo == 2 ? 0.08f : 0.045f);
            LutinCamera.Shake(combo == 2 ? 0.35f : 0.18f);
        }
    }

    // L'esquive (ou la mort) interrompt le coup.
    public void Cancel()
    {
        if (phase == Phase.Aucune) return;
        EndAttack();
    }

    void EndAttack()
    {
        phase = Phase.Aucune;
        timer = 0f;
        if (sword != null && ProceduralVisuals) sword.localRotation = CoupEpee.Repos;
    }

    // Visuel provisoire : l'épée balaie, alternativement de droite à gauche puis de gauche à droite ;
    // le 3e coup part de plus haut. Même balayage pour le petit gobelin à l'épée (CoupEpee).
    void UpdateSwingVisual(float w, float a)
    {
        if (sword == null || !ProceduralVisuals) return;
        if (phase == Phase.Recuperation) return; // l'épée reste en fin de balayage
        sword.localRotation = CoupEpee.Pose(combo, timer / (w + a));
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
