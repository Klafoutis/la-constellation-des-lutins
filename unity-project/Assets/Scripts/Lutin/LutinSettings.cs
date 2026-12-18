using System;
using UnityEngine;

// Paliers de poids lisibles : le joueur comprend l'effet sans lire de chiffres.
public enum WeightTier { Leger, Normal, Lourd }

// Tous les réglages du lutin, au même endroit, modifiables dans l'inspecteur.
// VALEURS PROVISOIRES : à ajuster en testant (T22). Dev C pourra écraser certains champs
// au démarrage avec les valeurs du back-office.
[CreateAssetMenu(menuName = "Lutins/Réglages du lutin")]
public class LutinSettings : ScriptableObject
{
    [Serializable]
    public class TierValues
    {
        [Tooltip("Multiplie la vitesse de base")] public float speedMultiplier = 1f;
        [Tooltip("Distance parcourue pendant l'esquive (unités)")] public float dodgeDistance = 4f;
        [Tooltip("Durée de l'esquive (s) : plus long = plus laborieux")] public float dodgeDuration = 0.3f;
        [Tooltip("Frames d'invincibilité, en secondes, depuis le début de l'esquive")] public float invincibleDuration = 0.25f;
        [Tooltip("Temps d'attente après une esquive avant la suivante (s)")] public float dodgeCooldown = 0.3f;
        [Tooltip("Ancien réglage roulade / pas de côté : n'est plus qu'un paramètre de l'Animator (l'esquive est un rapetissement)")] public bool roll = true;
        [Tooltip("Taille du lutin au plus fort du rapetissement de l'esquive (0.4 = 40 %) : plus lourd = rapetisse moins")]
        [Range(0.1f, 1f)] public float shrinkScale = 0.4f;
    }

    [Header("Vie")]
    public float maxHealth = 100f;

    [Header("Joystick")]
    [Tooltip("En dessous de cette valeur, l'axe est considéré au repos")]
    [Range(0f, 0.9f)] public float deadZone = 0.3f;

    [Header("Déplacement")]
    public float baseSpeed = 5.5f;
    [Tooltip("Vitesse de rotation du lutin (degrés/s)")] public float turnSpeed = 1080f;
    public float gravity = -25f;

    [Header("Poids : seuils des paliers (poids total)")]
    [Tooltip("À partir de ce poids, le lutin est Normal")] public float normalFrom = 7f;
    [Tooltip("À partir de ce poids, le lutin est Lourd")] public float lourdFrom = 15f;

    [Header("Poids : effets par palier")]
    // Valeurs reprises du prototype ExemplePF (esquive courte et nerveuse, le lutin rapetisse).
    public TierValues leger = new TierValues { speedMultiplier = 1f, dodgeDistance = 4.1f, dodgeDuration = 0.30f, invincibleDuration = 0.26f, dodgeCooldown = 0.40f, roll = true, shrinkScale = 0.28f };
    public TierValues normal = new TierValues { speedMultiplier = 0.82f, dodgeDistance = 3.1f, dodgeDuration = 0.27f, invincibleDuration = 0.18f, dodgeCooldown = 0.55f, roll = true, shrinkScale = 0.38f };
    public TierValues lourd = new TierValues { speedMultiplier = 0.62f, dodgeDistance = 2f, dodgeDuration = 0.24f, invincibleDuration = 0.10f, dodgeCooldown = 0.85f, roll = false, shrinkScale = 0.55f };

    [Header("Sac à dos")]
    [Tooltip("Poids pour lequel le sac atteint sa taille maximale")] public float backpackFullWeight = 25f;
    [Tooltip("Taille du sac à vide")] public float backpackMinScale = 0.96f;
    [Tooltip("Taille du sac au poids maximum (énorme : plus gros que la lutine)")] public float backpackMaxScale = 3.6f;
    [Tooltip("Courbe de croissance : sous 1, le sac grossit dès les premiers kilos")] public float backpackExponent = 0.7f;
    [Tooltip("Gonflement du sac à chaque objet ramassé (0,25 = dépasse de 25 %)")] public float backpackPop = 0.25f;

    [Header("Attaque (épée)")]
    public float attackDamage = 20f;
    [Tooltip("Distance du centre du coup devant le lutin")] public float attackReach = 1f;
    [Tooltip("Rayon de la zone touchée")] public float attackRadius = 0.9f;
    [Tooltip("Ancien temps entre deux coups : remplacé par le combo ci-dessous (gardé pour compatibilité)")] public float attackCooldown = 0.4f;

    [Header("Combo (repris d'ExemplePF) : durées à vitesse d'attaque normale")]
    [Tooltip("Préparation du coup (s)")] public float attackWindup = 0.07f;
    [Tooltip("Coup actif : l'épée touche (s)")] public float attackActive = 0.11f;
    [Tooltip("Récupération après les coups 1 et 2 (s)")] public float attackRecovery = 0.20f;
    [Tooltip("Récupération après le 3e coup (s)")] public float attackRecoveryFinisher = 0.32f;
    [Tooltip("Temps laissé après un coup pour enchaîner le suivant (s)")] public float comboWindow = 0.3f;
    [Tooltip("Multiplicateur de dégâts du 3e coup")] public float finisherMultiplier = 1.5f;
    [Tooltip("Petit élan vers l'avant pendant le coup (unités/s)")] public float attackLunge = 4.5f;
    [Tooltip("Distance maximale du ciblage automatique")] public float autoTargetRange = 9f;

    [Header("Coup reçu")]
    [Tooltip("Invincibilité après un coup reçu (s) : le lutin clignote")] public float hurtInvulnTime = 0.8f;
    [Tooltip("Recul quand le lutin est touché (unités/s)")] public float hurtKnockback = 8f;
    [Tooltip("Rayon de détection des objets interactifs")] public float interactRadius = 1.3f;

    [Header("Duo")]
    [Tooltip("Écart maximum entre les deux lutins (unités) pour rester à l'écran")]
    public float maxSeparation = 10f;

    public TierValues Get(WeightTier tier)
    {
        switch (tier)
        {
            case WeightTier.Lourd: return lourd;
            case WeightTier.Normal: return normal;
            default: return leger;
        }
    }

    // Surcharge : au-delà du « poids maximum » de la jauge (GameSettings.MaxWeight), il n'y a pas de limite
    // mais le lutin continue de ralentir, sans jamais s'arrêter : à 2 fois le maximum il va 2 fois moins vite
    // que le palier lourd, à 4 fois, 4 fois moins vite, etc.
    public float OverloadSpeedFactor(float totalWeight)
    {
        float max = GameSettings.MaxWeight;
        if (max <= 0f || totalWeight <= max) return 1f;
        return max / totalWeight;
    }

    public WeightTier TierFor(float totalWeight)
    {
        if (totalWeight >= lourdFrom) return WeightTier.Lourd;
        if (totalWeight >= normalFrom) return WeightTier.Normal;
        return WeightTier.Leger;
    }

    static LutinSettings defaults;

    // Réglages par défaut si aucun asset n'est assigné.
    public static LutinSettings Default
    {
        get
        {
            if (defaults == null) defaults = CreateInstance<LutinSettings>();
            return defaults;
        }
    }
}
