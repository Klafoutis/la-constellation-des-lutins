using UnityEngine;

// Étage 2 — très gros gobelin en armure à épines de fer oxydé.
// Ses épines blessent au contact : tout lutin qui le touche prend des dégâts (et il est repoussé
// par le coup, comme d'habitude). Il marche lentement vers le lutin le plus proche ; une fois près,
// il s'arrête, clignote (annonce) puis fait une courte ruée : être touché pendant la ruée fait plus mal.
// Lourd : il ne recule presque pas sous les coups et n'est jamais sonné.
// L'invincibilité du lutin après un coup (0,8 s) évite qu'il perde de la vie à chaque image.
public class GobelinEpines : Ennemi
{
    [Header("Épines (dégâts au contact)")]
    [SerializeField] float degatsContact = 6f;
    [Tooltip("Distance de contact ajoutée au rayon du gobelin")]
    [SerializeField] float margeContact = 0.3f;

    [Header("Ruée")]
    [SerializeField] float vitesseRuee = 9f;
    [SerializeField] float dureeRuee = 0.45f;

    bool enRuee;
    float t;
    Vector3 dirRuee;

    void Reset()
    {
        vieMax = 110f;
        degats = 12f;      // dégâts pendant la ruée
        vitesse = 1.5f;
        portee = 3.2f;     // distance à laquelle il prépare sa ruée
        dureePreparation = 0.75f;
        dureeRecuperation = 1.4f;
        forceRecul = 1f;
        dureeEtourdi = 0f;
    }

    protected override void Attaquer()
    {
        enRuee = true;
        t = 0f;
        dirRuee = transform.forward;
        LutinCamera.Shake(0.12f);
    }

    protected override Vector3 Comportement()
    {
        Vector3 deplacement;
        if (enRuee)
        {
            t += Time.deltaTime;
            bool mur = (dernieresCollisions & CollisionFlags.Sides) != 0 && t > 0.1f;
            if (mur || t >= dureeRuee) enRuee = false;
            deplacement = enRuee ? dirRuee * vitesseRuee * MultiplicateurVitesse : Vector3.zero;
        }
        else deplacement = base.Comportement();

        Epines(enRuee ? Degats : degatsContact * FacteurDifficulte);
        return deplacement;
    }

    // Tout lutin collé au gobelin se pique.
    void Epines(float degatsPiqure)
    {
        var m = LutinsManager.Instance;
        if (m == null) return;
        float distanceContact = Rayon + margeContact + 0.35f; // 0,35 ≈ rayon d'un lutin
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead || p.IsInvincible) continue; // esquive ou invincibilité après un coup
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) > Hauteur) continue;
            if (Plat(d).magnitude > distanceContact) continue;
            p.TakeDamage(degatsPiqure, transform.position);
        }
    }

    protected override void OnMort()
    {
        enRuee = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, Rayon + margeContact);
    }
}
