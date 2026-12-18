using UnityEngine;

// Déplacement isométrique 8 directions (T15), esquive avec frames d'invincibilité (T18) :
// l'esquive est un rapetissement (le lutin rétrécit puis reprend sa taille en glissant),
// effets du poids sur la vitesse et l'esquive (T20), mort et retour du lutin (T40).
[RequireComponent(typeof(CharacterController), typeof(PlayerStats), typeof(LutinInput))]
public class LutinController : MonoBehaviour
{
    [Tooltip("Modèle visuel du lutin (enfant) : rapetisse pendant l'esquive, se couche à la mort")]
    [SerializeField] Transform visual;

    CharacterController body;
    PlayerStats stats;
    LutinInput input;
    LutinAttack attack;
    Vector3 knockback;
    Vector3 moveDirection;
    bool blinking;
    Transform cam;

    float verticalSpeed;
    Vector3 facing = Vector3.forward;

    // Délai (s, temps réel) pendant lequel un appui sur esquive est gardé en attendant de pouvoir l'exécuter.
    const float DodgeBuffer = 0.25f;
    float dodgeBufferUntil;

    // Esquive en cours
    float dodgeTimer;
    float dodgeDuration;
    float dodgeSpeed;
    bool dodgeIsRoll;
    float dodgeShrink = 1f;
    Vector3 dodgeDir;
    Vector3 visualBaseScale = Vector3.one;
    float nextDodgeTime;

    public bool IsDodging => dodgeTimer > 0f;
    public Vector3 Facing => facing;
    // Direction voulue au joystick (monde), ou zéro.
    public Vector3 MoveDirection => moveDirection;

    // Tourne le lutin tout de suite (début d'un coup vers la cible).
    public void FaceNow(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        facing = dir.normalized;
        transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
    }

    // Pour l'animation : vitesse horizontale réelle (unités/s), durée et type de l'esquive en cours.
    public float CurrentSpeed { get; private set; }
    public float DodgeDuration => dodgeDuration;
    public bool DodgeIsRoll => dodgeIsRoll;
    // Taille visée au plus fort du rapetissement (sacoche de bombes, animation).
    public float DodgeShrink => dodgeShrink;

    // Visuels provisoires faits par le code (lutin couché à la mort ; le rapetissement de l'esquive reste toujours).
    // LutinAnimator les coupe quand de vraies animations sont branchées.
    public bool ProceduralVisuals { get; set; } = true;

    // Une esquive commence (son, animation, mesures d'équilibrage).
    public event System.Action<LutinController, WeightTier> Dodged;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        stats = GetComponent<PlayerStats>();
        input = GetComponent<LutinInput>();
        attack = GetComponent<LutinAttack>();
        if (visual != null) visualBaseScale = visual.localScale;
    }

    void OnEnable()
    {
        stats.Died += OnDied;
        stats.Revived += OnRevived;
        stats.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        stats.Died -= OnDied;
        stats.Revived -= OnRevived;
        stats.Damaged -= OnDamaged;
    }

    // Coup reçu (repris d'ExemplePF) : recul, coup interrompu, petit arrêt sur image, caméra qui tremble.
    void OnDamaged(PlayerStats s, float amount)
    {
        Vector3 away = transform.position - s.LastHitFrom;
        away.y = 0f;
        if (s.LastHitFrom == Vector3.zero || away.sqrMagnitude < 0.01f) away = -facing;
        knockback = away.normalized * s.Settings.hurtKnockback;
        if (attack != null) attack.Cancel();
        HitStop.Declencher(0.07f);
        LutinCamera.Shake(0.3f);
    }

    void Update()
    {
        if (stats.IsDead || Time.deltaTime <= 0f)
        {
            CurrentSpeed = 0f;
            return;
        }

        var tier = stats.Settings.Get(stats.Tier);
        Vector3 wish = ToWorld(input.Move);
        moveDirection = wish;

        // L'esquive peut annuler la fin d'un coup (récupération), pas sa préparation ni la frappe.
        // Un appui trop tôt (pendant la préparation ou le coup, l'arrêt sur image, le temps de recharge) est gardé
        // un instant et joué dès que l'esquive est possible : sinon il était perdu et le lutin ne bougeait pas.
        bool canDodge = attack == null || attack.CanDodge;
        if (input.DodgePressed) dodgeBufferUntil = Time.unscaledTime + DodgeBuffer;
        if (Time.unscaledTime <= dodgeBufferUntil && !IsDodging && Time.time >= nextDodgeTime && canDodge)
        {
            dodgeBufferUntil = 0f;
            if (attack != null) attack.Cancel();
            StartDodge(wish, tier);
        }

        Vector3 horizontal;
        if (IsDodging)
        {
            dodgeTimer -= Time.deltaTime;
            // Fin de l'esquive ralentie : le lutin reprend sa taille en freinant.
            float t = 1f - dodgeTimer / dodgeDuration;
            horizontal = dodgeDir * dodgeSpeed * (t > 0.75f ? 0.4f : 1f);
            if (!IsDodging) EndDodge();
        }
        else
        {
            // Malus du poids (palier + surcharge au-delà du maximum), annulé par le set d'armure complet.
            float weightFactor = stats.ArmorSetComplete ? 1f
                : tier.speedMultiplier * stats.Settings.OverloadSpeedFactor(stats.TotalWeight);
            // Bonus de vitesse des objets (chaussures, poudre blanche…), jamais sous 30 % de la vitesse.
            float bonus = Mathf.Max(0.3f, 1f + stats.GetEffectTotal(ItemEffect.MoveSpeed));
            // Ralentissement magique (gel, zone astrale des mages de l'étage 4).
            horizontal = wish * stats.Settings.baseSpeed * weightFactor * bonus * EtatsLutin.Vitesse(stats);

            if (attack != null && attack.IsAttacking)
            {
                // Pendant un coup : presque immobile, plus le petit élan de la frappe.
                horizontal = horizontal * 0.15f + attack.LungeVelocity;
            }
            else
            {
                // Avec une cible, le lutin la regarde toujours (pas chassés) ; sinon il regarde où il va.
                Vector3 toTarget = attack != null ? attack.DirectionToTarget() : Vector3.zero;
                if (toTarget != Vector3.zero) facing = toTarget;
                else if (wish != Vector3.zero) facing = wish;
            }
        }

        knockback = Vector3.MoveTowards(knockback, Vector3.zero, 25f * Time.deltaTime);
        horizontal += knockback;

        // Gravité : pas de saut, mais le lutin doit suivre les pentes et descendre des marches.
        if (body.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed += stats.Settings.gravity * Time.deltaTime;

        Vector3 step = horizontal * Time.deltaTime;
        if (LutinsManager.Instance != null)
            step = LutinsManager.Instance.LimitSeparation(this, step);
        step.y = verticalSpeed * Time.deltaTime;

        Vector3 before = transform.position;
        body.Move(step);
        Vector3 moved = transform.position - before;
        moved.y = 0f;
        CurrentSpeed = moved.magnitude / Time.deltaTime; // vitesse réelle, murs compris

        // Le lutin se tourne vers sa direction.
        if (facing != Vector3.zero)
        {
            var target = Quaternion.LookRotation(facing, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, stats.Settings.turnSpeed * Time.deltaTime);
        }

        UpdateDodgeVisual();
        UpdateBlink();
    }

    // Clignote pendant l'invincibilité qui suit un coup reçu.
    void UpdateBlink()
    {
        if (visual == null) return;
        bool hurt = stats.IsHurtInvulnerable && !stats.IsDead;
        if (!hurt && !blinking) return;
        bool show = !hurt || Mathf.Repeat(Time.time, 0.12f) < 0.07f;
        foreach (var r in visual.GetComponentsInChildren<Renderer>()) r.enabled = show;
        blinking = hurt;
    }

    // Déplace le lutin d'un coup (ex. le partenaire amené dans la salle suivante).
    public void Teleport(Vector3 position)
    {
        bool wasEnabled = body.enabled;
        body.enabled = false; // le CharacterController empêche sinon de changer la position
        transform.position = position;
        verticalSpeed = 0f;
        body.enabled = wasEnabled;
    }

    // Le « haut » du joystick va vers le haut de l'écran : on tourne l'entrée selon l'orientation de la caméra.
    Vector3 ToWorld(Vector2 move)
    {
        if (move == Vector2.zero) return Vector3.zero;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        float yaw = cam != null ? cam.eulerAngles.y : 0f;
        return Quaternion.Euler(0f, yaw, 0f) * new Vector3(move.x, 0f, move.y);
    }

    void StartDodge(Vector3 wish, LutinSettings.TierValues tier)
    {
        // Sans direction au joystick, on esquive vers l'avant du lutin.
        dodgeDir = wish != Vector3.zero ? wish : facing;
        facing = dodgeDir;
        transform.rotation = Quaternion.LookRotation(facing, Vector3.up);

        dodgeDuration = Mathf.Max(0.05f, tier.dodgeDuration);
        dodgeTimer = dodgeDuration;
        dodgeSpeed = tier.dodgeDistance / dodgeDuration;
        dodgeIsRoll = tier.roll;
        dodgeShrink = Mathf.Clamp(tier.shrinkScale, 0.1f, 1f);
        nextDodgeTime = Time.time + dodgeDuration + tier.dodgeCooldown;
        stats.SetInvincible(tier.invincibleDuration);
        Dodged?.Invoke(this, stats.Tier);
    }

    void EndDodge()
    {
        dodgeTimer = 0f;
        if (visual == null) return;
        visual.localScale = visualBaseScale;
        if (ProceduralVisuals) visual.localRotation = Quaternion.identity;
    }

    // Rapetissement : le lutin rétrécit très vite, puis reprend sa taille à la fin de l'esquive.
    // C'est l'esquive du jeu : gardé aussi avec le modèle animé (le visuel a son pivot aux pieds,
    // la lutine rapetisse donc en restant au sol, pendant que l'Animator joue le clip d'esquive).
    void UpdateDodgeVisual()
    {
        if (visual == null || !IsDodging) return;
        float t = 1f - dodgeTimer / dodgeDuration;
        float k = t < 0.25f ? t / 0.25f : t > 0.7f ? (1f - t) / 0.3f : 1f; // rétrécit, reste petit, regrandit
        visual.localScale = visualBaseScale * Mathf.Lerp(1f, dodgeShrink, Mathf.Clamp01(k));
    }

    void OnDied(PlayerStats _)
    {
        EndDodge();
        body.enabled = false; // le partenaire et les ennemis passent à travers
        if (visual != null && ProceduralVisuals) visual.localRotation = Quaternion.Euler(90f, 0f, 0f); // lutin couché (provisoire)
    }

    void OnRevived(PlayerStats _)
    {
        if (visual != null && ProceduralVisuals) visual.localRotation = Quaternion.identity;
        verticalSpeed = 0f;
        // Le lutin revient à côté de son partenaire.
        if (LutinsManager.Instance != null && LutinsManager.Instance.TryGetRevivePosition(this, out var pos))
            transform.position = pos;
        body.enabled = true;
    }
}
