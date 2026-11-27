using System;
using System.Collections.Generic;
using UnityEngine;

// État d'un lutin : vie, objets, poids, mort. Contrat partagé avec Dev B et Dev C (section 4 du brief).
public class PlayerStats : MonoBehaviour
{
    [SerializeField, Range(1, 2)] int playerIndex = 1;
    [SerializeField] LutinSettings settings;

    readonly List<ItemData> items = new List<ItemData>();
    float health;
    float totalWeight;
    float invincibleUntil;

    public int PlayerIndex => playerIndex;
    public float Health => health;
    public float MaxHealth => Settings.maxHealth + GetEffectTotal(ItemEffect.MaxHealth);
    public float TotalWeight => totalWeight;
    public WeightTier Tier => Settings.TierFor(totalWeight);
    public IReadOnlyList<ItemData> Items => items;
    public bool IsDead { get; private set; }
    public bool IsInvincible => Time.time < invincibleUntil;
    public LutinSettings Settings => settings != null ? settings : LutinSettings.Default;

    public event Action<PlayerStats> StatsChanged; // HUD, sac à dos
    public event Action<PlayerStats> Died;
    public event Action<PlayerStats> Revived;      // en plus du contrat : replacer le lutin
    public event Action<PlayerStats, float> Damaged;       // dégâts reçus (HUD, mesures d'équilibrage)
    public event Action<PlayerStats, float> DamageAvoided; // dégâts évités grâce à l'esquive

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

    void OnEnable() => GameEvents.RoomCleared += OnRoomCleared;
    void OnDisable() => GameEvents.RoomCleared -= OnRoomCleared;

    // Duo : un lutin mort revient à la fin de la salle.
    // (En solo la partie est déjà terminée par Dev C, la salle ne sera donc jamais terminée.)
    void OnRoomCleared(int floor, int room)
    {
        if (IsDead) Revive();
    }

    // Ajoute le poids et la capacité de l'objet, quel que soit le poids de départ.
    // La limite de poids éventuelle se vérifie avant, avec CanCarry (menu de loot, marchand).
    public void AddItem(ItemData item)
    {
        if (item == null) return;
        items.Add(item);
        RecomputeWeight();
        if (item.effect == ItemEffect.MaxHealth && item.effectValue > 0f)
            health += item.effectValue; // on remplit la nouvelle portion de vie
        health = Mathf.Min(health, MaxHealth);
        StatsChanged?.Invoke(this);
    }

    // Retire le poids et la capacité de l'objet.
    public void RemoveItem(ItemData item)
    {
        if (item == null || !items.Remove(item)) return;
        RecomputeWeight();
        health = Mathf.Min(health, MaxHealth);
        StatsChanged?.Invoke(this);
    }

    // Vrai si le lutin peut prendre cet objet sans dépasser le poids maximum du back-office.
    public bool CanCarry(ItemData item)
    {
        if (item == null) return false;
        return GameSettings.MaxWeight <= 0f || totalWeight + item.weight <= GameSettings.MaxWeight;
    }

    // Somme des valeurs d'une capacité sur tous les objets portés.
    public float GetEffectTotal(ItemEffect effect)
    {
        float sum = 0f;
        foreach (var item in items)
            if (item != null && item.effect == effect) sum += item.effectValue;
        return sum;
    }

    // Soin plafonné à MaxHealth (utilisé par le marchand).
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        health = Mathf.Min(health + amount, MaxHealth);
        StatsChanged?.Invoke(this);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return;
        if (IsInvincible)
        {
            DamageAvoided?.Invoke(this, amount);
            return;
        }
        health = Mathf.Max(0f, health - amount);
        Damaged?.Invoke(this, amount);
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

    // Frames d'invincibilité (esquive).
    public void SetInvincible(float duration)
    {
        invincibleUntil = Mathf.Max(invincibleUntil, Time.time + duration);
    }

    void Die()
    {
        IsDead = true;
        Died?.Invoke(this);
        GameEvents.RaisePlayerDied(playerIndex);
    }

    void RecomputeWeight()
    {
        totalWeight = 0f;
        foreach (var item in items)
            if (item != null) totalWeight += item.weight;
    }
}
