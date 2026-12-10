using System;
using System.Collections.Generic;
using UnityEngine;

// État d'un lutin : vie, objets, poids, armure, mort. Contrat partagé avec Dev B et Dev C (section 4 du brief).
public class PlayerStats : MonoBehaviour
{
    [SerializeField, Range(1, 2)] int playerIndex = 1;
    [SerializeField] LutinSettings settings;

    // Nombre de pièces d'armure différentes pour le set complet (annule le malus de vitesse du poids).
    public const int PiecesArmurePourSet = 4;

    readonly List<ItemData> items = new List<ItemData>();
    readonly List<float> itemWeights = new List<float>(); // poids réel de chaque objet, fixé au ramassage
    float health;
    float totalWeight;
    float invincibleUntil;
    float armor;
    float hurtUntil;
    int lastFloor = -1;

    public int PlayerIndex => playerIndex;
    public float Health => health;
    public float MaxHealth => Mathf.Max(1f, Settings.maxHealth + GetEffectTotal(ItemEffect.MaxHealth));
    public float TotalWeight => totalWeight;
    public WeightTier Tier => Settings.TierFor(totalWeight);
    public IReadOnlyList<ItemData> Items => items;
    public bool IsDead { get; private set; }
    public bool IsInvincible => Time.time < invincibleUntil;
    // Vrai juste après un coup reçu : le lutin clignote.
    public bool IsHurtInvulnerable => Time.time < hurtUntil;
    // D'où venait le dernier coup reçu (recul du lutin).
    public Vector3 LastHitFrom { get; private set; }
    public LutinSettings Settings => settings != null ? settings : LutinSettings.Default;

    // Armure : chaque point se brise pour annuler les dégâts d'une attaque.
    public float Armor => armor;
    public float MaxArmor => GetEffectTotal(ItemEffect.Armor);
    // Les 4 pièces d'armure réunies : le poids ne ralentit plus le lutin.
    public bool ArmorSetComplete => ArmorPieces() >= PiecesArmurePourSet;

    // Multiplicateur appliqué au poids du prochain objet ramassé (jambonneau : un peu moins lourd).
    public float NextWeightMultiplier
    {
        get
        {
            float m = 1f;
            foreach (var item in items)
                if (item != null) m *= Mathf.Max(0.1f, 1f + item.Valeur(ItemEffect.WeightGain));
            return m;
        }
    }

    public event Action<PlayerStats> StatsChanged; // HUD, sac à dos
    public event Action<PlayerStats> Died;
    public event Action<PlayerStats> Revived;      // en plus du contrat : replacer le lutin
    public event Action<PlayerStats, float> Damaged;       // dégâts reçus (HUD, mesures d'équilibrage)
    public event Action<PlayerStats, float> DamageAvoided; // dégâts évités grâce à l'esquive ou l'armure
    public event Action<PlayerStats> ArmorBroken;          // un point d'armure vient de se briser
    public event Action<PlayerStats, ItemData> ItemUsed;   // objet consommable utilisé (potion)
    public event Action<PlayerStats, float> HealthLost;    // vie perdue sans coup (poison) : pas de recul ni d'animation

    // Appelé juste avant la mort : si un abonné renvoie vrai, le lutin est sauvé (cochon).
    public event Func<PlayerStats, bool> SaveFromDeath;

    // Appelé par LutinsManager juste après l'apparition du lutin.
    public void Setup(int index, LutinSettings lutinSettings)
    {
        playerIndex = index;
        if (lutinSettings != null) settings = lutinSettings;
        health = MaxHealth;
        StatsChanged?.Invoke(this);
    }

    void Awake()
    {
        health = MaxHealth;
    }

    void OnEnable()
    {
        GameEvents.RoomCleared += OnRoomCleared;
        GameEvents.RoomEntered += OnRoomEntered;
    }

    void OnDisable()
    {
        GameEvents.RoomCleared -= OnRoomCleared;
        GameEvents.RoomEntered -= OnRoomEntered;
    }

    // Duo : un lutin mort revient à la fin de la salle.
    // (En solo la partie est déjà terminée par Dev C, la salle ne sera donc jamais terminée.)
    void OnRoomCleared(int floor, int room)
    {
        if (IsDead && !LutinsManager.PartieFinie) Revive(); // partie perdue : le lutin reste à terre
    }

    // Nouvel étage : chaque pièce d'armure rend 1 point d'armure.
    void OnRoomEntered(int floor, int room)
    {
        if (lastFloor >= 0 && floor != lastFloor)
        {
            armor = Mathf.Min(MaxArmor, armor + ArmorPieces());
            StatsChanged?.Invoke(this);
        }
        lastFloor = floor;
    }

    // Ajoute le poids et la capacité de l'objet, quel que soit le poids de départ.
    // Il n'y a pas de limite : au-delà du poids maximum de la jauge, le lutin ralentit encore.
    // Un objet consommable (potion) est utilisé tout de suite : il n'est pas gardé et ne pèse rien.
    public void AddItem(ItemData item)
    {
        if (item == null) return;
        if (item.consommable)
        {
            Heal(item.Valeur(ItemEffect.Heal));
            ItemUsed?.Invoke(this, item);
            return;
        }

        float weight = item.weight * NextWeightMultiplier; // calculé avant d'ajouter l'objet
        items.Add(item);
        itemWeights.Add(weight);
        RecomputeWeight();

        float bonusHealth = item.Valeur(ItemEffect.MaxHealth);
        if (bonusHealth > 0f) health += bonusHealth; // on remplit la nouvelle portion de vie
        health = Mathf.Clamp(health, IsDead ? 0f : 1f, MaxHealth);

        armor = Mathf.Min(MaxArmor, armor + Mathf.Max(0f, item.Valeur(ItemEffect.Armor)));
        StatsChanged?.Invoke(this);
    }

    // Retire le poids et la capacité de l'objet.
    public void RemoveItem(ItemData item)
    {
        if (item == null) return;
        int i = items.LastIndexOf(item);
        if (i < 0) return;
        items.RemoveAt(i);
        itemWeights.RemoveAt(i);
        RecomputeWeight();
        health = Mathf.Min(health, MaxHealth);
        armor = Mathf.Min(armor, MaxArmor);
        StatsChanged?.Invoke(this);
    }

    public bool HasItem(ItemData item) => item != null && items.Contains(item);

    // Somme des valeurs d'une capacité sur tous les objets portés.
    public float GetEffectTotal(ItemEffect effect)
    {
        float sum = 0f;
        foreach (var item in items)
            if (item != null) sum += item.Valeur(effect);
        return sum;
    }

    // Plus grande valeur d'une capacité parmi les objets portés (capacités non cumulables).
    public float GetEffectMax(ItemEffect effect)
    {
        float max = 0f;
        foreach (var item in items)
            if (item != null) max = Mathf.Max(max, item.Valeur(effect));
        return max;
    }

    public int CountItemsWith(ItemEffect effect)
    {
        int n = 0;
        foreach (var item in items)
            if (item != null && item.A(effect)) n++;
        return n;
    }

    // Soin plafonné à MaxHealth (marchand, potions).
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        health = Mathf.Min(health + amount, MaxHealth);
        StatsChanged?.Invoke(this);
    }

    // Coup venant d'un point précis : le lutin est repoussé à l'opposé.
    public void TakeDamage(float amount, Vector3 from)
    {
        LastHitFrom = from;
        TakeDamage(amount);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return;
        if (IsInvincible)
        {
            DamageAvoided?.Invoke(this, amount);
            return;
        }
        if (armor >= 1f)
        {
            armor -= 1f;
            SetInvincible(0.2f); // un seul point brisé par coup, même si plusieurs zones touchent
            ArmorBroken?.Invoke(this);
            DamageAvoided?.Invoke(this, amount);
            StatsChanged?.Invoke(this);
            return;
        }
        health = Mathf.Max(0f, health - amount);
        hurtUntil = Time.time + Settings.hurtInvulnTime;
        SetInvincible(Settings.hurtInvulnTime);
        Damaged?.Invoke(this, amount);
        StatsChanged?.Invoke(this);
        if (health <= 0f) Die();
    }

    // Perte de vie directe, sans coup (poison des fioles de l'étage 2) : ni recul, ni clignotement,
    // ni invincibilité ; l'esquive et l'armure ne la bloquent pas. canKill = faux : s'arrête à 1 PV.
    public void LoseHealth(float amount, bool canKill)
    {
        if (IsDead || amount <= 0f) return;
        float floor = canKill ? 0f : Mathf.Min(1f, health);
        float lost = Mathf.Min(amount, health - floor);
        if (lost <= 0f) return;
        health -= lost;
        HealthLost?.Invoke(this, lost);
        StatsChanged?.Invoke(this);
        if (health <= 0f) Die();
    }

    // Duo : appelé à la fin de la salle. Le lutin revient avec toute sa vie et garde ses objets.
    public void Revive()
    {
        if (!IsDead) return;
        IsDead = false;
        health = MaxHealth;
        Revived?.Invoke(this);
        StatsChanged?.Invoke(this);
    }

    // Remet la vie au maximum sans passer par la mort (cochon).
    public void RestoreFullHealth()
    {
        if (IsDead) return;
        health = MaxHealth;
        StatsChanged?.Invoke(this);
    }

    // Frames d'invincibilité (esquive).
    public void SetInvincible(float duration)
    {
        invincibleUntil = Mathf.Max(invincibleUntil, Time.time + duration);
    }

    void Die()
    {
        if (SaveFromDeath != null)
            foreach (Func<PlayerStats, bool> save in SaveFromDeath.GetInvocationList())
                if (save(this)) return; // sauvé : pas de mort, pas de PlayerDied

        IsDead = true;
        Died?.Invoke(this);
        GameEvents.RaisePlayerDied(playerIndex);
    }

    int ArmorPieces()
    {
        // Pièces différentes (casque, plastron…) : deux fois la même pièce ne compte qu'une fois pour le set.
        var ids = new HashSet<string>();
        foreach (var item in items)
            if (item != null && item.A(ItemEffect.Armor)) ids.Add(string.IsNullOrEmpty(item.id) ? item.name : item.id);
        return ids.Count;
    }

    void RecomputeWeight()
    {
        totalWeight = 0f;
        foreach (var w in itemWeights) totalWeight += w;
    }
}
