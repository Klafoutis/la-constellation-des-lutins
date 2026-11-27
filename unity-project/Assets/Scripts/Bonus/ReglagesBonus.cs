using UnityEngine;

// Réglages des effets bonus qui ne sont pas portés par un objet (durées, rayons, couleurs…).
// VALEURS PROVISOIRES à équilibrer en testant. L'asset est dans Assets/Resources/ReglagesBonus.asset
// (chargé automatiquement) : s'il manque, les valeurs par défaut ci-dessous sont utilisées.
// Les valeurs propres à chaque objet (dégâts, vitesse…) sont dans ses ItemData (Assets/Data/Bonus).
[CreateAssetMenu(menuName = "Lutins/Réglages des bonus")]
public class ReglagesBonus : ScriptableObject
{
    [Header("Dégâts dans le temps (brûlure, magie astrale)")]
    [Tooltip("Temps entre deux dégâts (s)")] public float intervalleDot = 0.5f;
    public float dureeBrulure = 3f;
    public float dureeAstral = 2.5f;
    [Tooltip("Décalage des dégâts astraux par rapport à la brûlure : les chiffres s'affichent l'un après l'autre")]
    public float decalageAstral = 0.25f;

    [Header("Gel (couronne de pierre de lune)")]
    public float dureeGel = 2f;
    [Tooltip("Dégâts de glace par coup, par couronne")] public float degatsGel = 3f;
    [Tooltip("Ralentissement maximum (0.85 = 85 % plus lent) même en cumulant les couronnes")]
    [Range(0f, 0.95f)] public float gelMax = 0.85f;

    [Header("Pendentif à l'œil")]
    [Tooltip("Ralentissement maximum des attaques ennemies, tous pendentifs cumulés")]
    public float ralentissementAttaquesMax = 0.6f;

    [Header("Arme (marteaux) : 0 bois, 1 fer, 2 acier, 3 astral")]
    public Color[] couleursArme =
    {
        new Color(0.55f, 0.36f, 0.2f),
        new Color(0.55f, 0.57f, 0.6f),
        new Color(0.85f, 0.88f, 0.95f),
        new Color(0.35f, 0.3f, 0.95f),
    };
    [Tooltip("Modèle de l'arme par palier (facultatif). Vide = l'épée provisoire change de couleur")]
    public GameObject[] modelesArme = new GameObject[4];

    [Header("Sacoche de bombes")]
    [Tooltip("Temps avant l'explosion (s)")] public float delaiBombe = 0.6f;
    public float rayonBombe = 1.8f;

    [Header("Joyau orbital")]
    public float rayonOrbite = 1.2f;
    [Tooltip("Degrés par seconde")] public float vitesseOrbite = 200f;
    [Tooltip("Rayon de contact du joyau (projectiles, ennemis)")] public float rayonJoyau = 0.4f;
    [Tooltip("Temps minimum entre deux coups du joyau sur le même ennemi (s)")] public float rechargeJoyau = 0.5f;

    [Header("Cochon (carotte)")]
    [Tooltip("Invincibilité après la renaissance (s)")] public float invincibiliteRenaissance = 2f;

    [Header("Hibou (cage)")]
    [Tooltip("Temps minimum entre deux battements d'ailes (s)")] public float rechargeHibou = 4f;
    [Tooltip("Rayon autour du hibou dans lequel les projectiles sont neutralisés")] public float rayonHibou = 2.5f;

    static ReglagesBonus charges;

    public static ReglagesBonus Charger()
    {
        if (charges == null) charges = Resources.Load<ReglagesBonus>("ReglagesBonus");
        if (charges == null) charges = CreateInstance<ReglagesBonus>();
        return charges;
    }

    public Color CouleurArme(int palier) =>
        couleursArme != null && couleursArme.Length > 0 ? couleursArme[Mathf.Clamp(palier, 0, couleursArme.Length - 1)] : Color.grey;

    public GameObject ModeleArme(int palier) =>
        modelesArme != null && palier >= 0 && palier < modelesArme.Length ? modelesArme[palier] : null;
}
