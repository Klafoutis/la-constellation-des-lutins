using UnityEngine;

// Étage 3 — lutin au fusil steampunk : il tire en cadence.
// Il garde ses distances (comme le tireur de l'étage 1), s'arrête, clignote (annonce), puis tire
// une rafale de balles à intervalle régulier. Pendant la rafale, il suit le lutin mais lentement :
// en se déplaçant sur le côté, on sort de sa ligne de tir. Les balles sont des projectiles normaux
// (l'esquive passe à travers, le joyau orbital et le hibou peuvent les détruire).
public class LutinFusil : Ennemi
{
    [Header("Rafale")]
    [SerializeField] Projectile balle;
    [Tooltip("Bout du canon (enfant) : départ des balles")]
    [SerializeField] Transform bouche;
    [SerializeField, Min(1)] int tirsParRafale = 5;
    [Tooltip("Temps entre deux balles (s)")]
    [SerializeField] float cadence = 0.22f;
    [SerializeField] float vitesseBalle = 10f;
    [Tooltip("Vitesse à laquelle il suit sa cible pendant la rafale (degrés/s)")]
    [SerializeField] float suiviPendantRafale = 70f;
    [Tooltip("Petit écart aléatoire de chaque balle (degrés)")]
    [SerializeField] float dispersion = 3f;
    [Tooltip("En dessous de cette distance, il recule au lieu de tirer")]
    [SerializeField] float distanceMin = 3.5f;

    bool enRafale;
    int restants;
    float prochainTir;

    void Reset()
    {
        vieMax = 35f;
        degats = 4f;       // par balle
        vitesse = 2.2f;
        portee = 7.5f;
        dureePreparation = 0.6f;
        dureeRecuperation = 1.6f;
    }

    protected override Vector3 Direction(Vector3 versCible)
    {
        float d = versCible.magnitude;
        if (d > portee) return versCible.normalized;
        if (d < distanceMin) return -versCible.normalized;
        return Vector3.zero;
    }

    protected override void Attaquer()
    {
        enRafale = true;
        restants = tirsParRafale;
        prochainTir = 0f;
    }

    protected override Vector3 Comportement()
    {
        if (!enRafale) return base.Comportement();

        if (cible != null)
        {
            Vector3 vers = Plat(cible.transform.position - transform.position);
            if (vers.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(vers),
                    suiviPendantRafale * MultiplicateurVitesse * Time.deltaTime);
        }

        prochainTir -= Time.deltaTime;
        if (prochainTir <= 0f)
        {
            Tirer();
            restants--;
            prochainTir = cadence * MultiplicateurDureeAttaque;
            if (restants <= 0)
            {
                enRafale = false;
                Changer(Phase.Recuperation, dureeRecuperation * MultiplicateurDureeAttaque);
            }
        }
        return Vector3.zero;
    }

    void Tirer()
    {
        if (balle == null) return;
        Vector3 depart = bouche != null ? bouche.position : transform.position + Vector3.up * 0.7f + transform.forward * 0.7f;
        Vector3 dir = Quaternion.Euler(0f, Random.Range(-dispersion, dispersion), 0f) * transform.forward;
        var p = Instantiate(balle, depart, Quaternion.LookRotation(dir));
        p.Lancer(Plat(dir).normalized * vitesseBalle, Degats);
    }

    protected override void OnMort()
    {
        enRafale = false;
    }
}
