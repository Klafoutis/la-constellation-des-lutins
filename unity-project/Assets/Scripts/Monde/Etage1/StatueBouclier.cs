using System.Collections.Generic;
using UnityEngine;

// Étage 1 — statue de pierre : un homme massif en armure, un grand bouclier tenu à deux mains.
// Tank : beaucoup de vie, lent, il ne recule presque pas sous les coups et n'est jamais sonné.
// Attaque : à portée, il lève lentement son bouclier au-dessus de sa tête (annonce), puis l'abat sur
// le sol devant lui : une onde de choc part du point d'impact et s'étend en un grand cercle,
// blessant tous les lutins qu'elle atteint (dégâts de zone). On l'évite en s'éloignant pendant
// qu'il lève le bouclier, ou en esquivant au moment de l'impact.
public class StatueBouclier : Ennemi
{
    [Header("Bouclier")]
    [Tooltip("Pivot du bouclier et des bras (enfant) : se lève pendant l'annonce, s'abat à l'impact")]
    [SerializeField] Transform bouclier;
    [Tooltip("Angle du bouclier levé au-dessus de la tête (degrés)")]
    [SerializeField] float angleLeve = 120f;
    [Tooltip("Angle du bouclier abattu contre le sol (degrés)")]
    [SerializeField] float angleAbattu = 35f;

    [Header("Onde de choc")]
    [Tooltip("Distance du point d'impact devant la statue")]
    [SerializeField] float distanceImpact = 1.1f;
    [SerializeField] float rayonOnde = 2.8f;
    [Tooltip("Temps que met l'onde pour atteindre son rayon (s)")]
    [SerializeField] float dureeOnde = 0.3f;
    [SerializeField] Color couleurOnde = new Color(0.6f, 0.55f, 0.5f);

    readonly HashSet<PlayerStats> touchesOnde = new HashSet<PlayerStats>();
    Vector3 centreOnde;
    float tOnde = -1f;     // < 0 : pas d'onde en cours
    float tPreparation;
    float anim;            // -1 = abattu, 0 = repos, 1 = levé
    Quaternion reposBouclier;

    void Reset()
    {
        vieMax = 90f;
        degats = 12f;      // dégâts de l'onde de choc
        vitesse = 1.3f;
        portee = 2.2f;
        dureePreparation = 1f;
        dureeRecuperation = 1.8f;
        forceRecul = 0.5f;
        dureeEtourdi = 0f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (bouclier != null) reposBouclier = bouclier.localRotation;
    }

    protected override void Attaquer()
    {
        centreOnde = transform.position + Plat(transform.forward) * distanceImpact;
        tOnde = 0f;
        touchesOnde.Clear();
        anim = -1f;
        LutinCamera.Shake(0.25f);
        EclatImpact.Creer(centreOnde, rayonOnde, couleurOnde);
        Fissure(centreOnde);
    }

    protected override Vector3 Comportement()
    {
        var deplacement = base.Comportement();

        // L'onde s'étend du point d'impact : chaque lutin n'est touché qu'une fois.
        if (tOnde >= 0f)
        {
            tOnde += Time.deltaTime;
            float k = Mathf.Clamp01(tOnde / Mathf.Max(0.01f, dureeOnde));
            BlesserLutinsAutour(centreOnde, rayonOnde * k, Degats, touchesOnde);
            if (k >= 1f) tOnde = -1f;
        }

        MettreAJourBouclier();
        return deplacement;
    }

    // Visuel provisoire : le bouclier monte pendant toute l'annonce, s'abat, puis revient lentement.
    void MettreAJourBouclier()
    {
        if (phase == Phase.Preparation)
        {
            tPreparation += Time.deltaTime;
            anim = Mathf.Clamp01(tPreparation / Mathf.Max(0.01f, dureePreparation * MultiplicateurDureeAttaque));
        }
        else
        {
            tPreparation = 0f;
            anim = Mathf.MoveTowards(anim, 0f, Time.deltaTime * 1.2f);
        }
        if (bouclier == null) return;
        float angle = anim >= 0f ? -anim * angleLeve : -anim * angleAbattu;
        bouclier.localRotation = reposBouclier * Quaternion.Euler(angle, 0f, 0f);
    }

    // Fissure provisoire au sol, là où le bouclier a frappé (disparaît après quelques secondes).
    void Fissure(Vector3 position)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Fissure";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position + Vector3.up * 0.02f;
        go.transform.localScale = new Vector3(1.2f, 0.005f, 1.2f);
        var r = go.GetComponent<Renderer>();
        r.material.color = new Color(0.2f, 0.18f, 0.16f);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go, 4f);
    }

    protected override void OnMort()
    {
        tOnde = -1f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Plat(transform.forward) * distanceImpact, rayonOnde);
    }
}
