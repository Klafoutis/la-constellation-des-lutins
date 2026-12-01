using UnityEngine;

// Étage 4 — petit mage en robe avec une baguette magique.
// Il garde ses distances, s'arrête et lève sa baguette (annonce : le bout de la baguette s'allume et
// grossit), puis fait apparaître une zone astrale au sol sous le lutin (un peu devant lui s'il bouge).
// La zone montre d'abord toute sa surface et se remplit sans effet (le temps de s'écarter), puis ralentit et inflige des dégâts
// astraux réguliers (DoT) à tout lutin qui reste dedans (ZoneAstrale).
public class MageBaguette : Ennemi
{
    [Header("Baguette")]
    [Tooltip("Pivot de la baguette (enfant) : se lève pendant l'annonce")]
    [SerializeField] Transform baguette;
    [Tooltip("Bout lumineux de la baguette (enfant) : grossit pendant l'annonce")]
    [SerializeField] Transform bout;
    [Tooltip("En dessous de cette distance, il recule au lieu de lancer")]
    [SerializeField] float distanceMin = 3.5f;
    [Tooltip("Part du déplacement du lutin anticipée (0 = sous ses pieds, 1 = où il sera)")]
    [SerializeField, Range(0f, 1f)] float anticipation = 0.4f;

    [Header("Zone astrale")]
    [SerializeField] float rayonZone = 1.8f;
    [Tooltip("Temps pendant lequel la zone s'étend sans effet (s)")]
    [SerializeField] float apparitionZone = 1.2f;
    [Tooltip("Temps pendant lequel la zone est active (s)")]
    [SerializeField] float dureeZone = 4f;
    [Tooltip("Vitesse du lutin dans la zone (0,6 = 40 % moins vite)")]
    [SerializeField, Range(0.1f, 1f)] float ralentissement = 0.6f;
    [Tooltip("Dégâts astraux par seconde dans la zone")]
    [SerializeField] float degatsParSeconde = 4f;
    [SerializeField] Color couleurZone = new Color(0.6f, 0.35f, 0.95f);

    float tPreparation;
    Quaternion reposBaguette = Quaternion.identity;
    Vector3 tailleBout = Vector3.one;

    void Reset()
    {
        vieMax = 26f;
        degats = 0f;       // pas de coup direct : tout passe par la zone
        vitesse = 2.4f;
        portee = 7f;
        dureePreparation = 1f;
        dureeRecuperation = 2.4f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (baguette != null) reposBaguette = baguette.localRotation;
        if (bout != null) tailleBout = bout.localScale;
    }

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
        MettreAJourBaguette();
        return deplacement;
    }

    protected override void Attaquer()
    {
        if (cible == null) return;
        Vector3 vise = cible.transform.position;
        var cc = cible.GetComponent<CharacterController>();
        if (cc != null) vise += Plat(cc.velocity) * apparitionZone * anticipation;
        vise.y = cible.transform.position.y;
        ZoneAstrale.Creer(vise, rayonZone, dureeZone, ralentissement, degatsParSeconde * FacteurDifficulte, couleurZone, apparitionZone);
    }

    // Visuel provisoire : la baguette se lève et son bout grossit pendant l'annonce.
    void MettreAJourBaguette()
    {
        bool prepare = phase == Phase.Preparation;
        tPreparation = prepare ? tPreparation + Time.deltaTime : 0f;
        float k = prepare ? Mathf.Clamp01(tPreparation / Mathf.Max(0.01f, dureePreparation * MultiplicateurDureeAttaque)) : 0f;
        if (baguette != null)
        {
            Quaternion voulue = reposBaguette * Quaternion.Euler(-100f * k, 0f, 0f);
            baguette.localRotation = prepare ? voulue : Quaternion.Slerp(baguette.localRotation, reposBaguette, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
        if (bout != null) bout.localScale = tailleBout * (1f + k * 1.5f);
    }
}
