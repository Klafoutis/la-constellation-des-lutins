using UnityEngine;

// Étage 4 — petit mage en robe avec un grand bâton.
// Il s'approche plus près que les autres mages, s'arrête, pointe son bâton vers le lutin (annonce :
// l'orbe au bout du bâton grossit), puis tire 5 projectiles d'un coup en éventail, comme un fusil à pompe.
// De près, presque tout touche ; de loin, on passe entre les projectiles. Ce sont des projectiles normaux.
public class MageBaton : Ennemi
{
    [Header("Bâton")]
    [SerializeField] Projectile projectile;
    [Tooltip("Pivot du bâton (enfant) : s'abaisse vers le lutin pendant l'annonce")]
    [SerializeField] Transform baton;
    [Tooltip("Orbe au bout du bâton (enfant) : départ des projectiles, grossit pendant l'annonce")]
    [SerializeField] Transform orbe;
    [SerializeField, Min(1)] int nombreProjectiles = 5;
    [Tooltip("Ouverture totale de l'éventail (degrés)")]
    [SerializeField] float ouverture = 40f;
    [SerializeField] float vitesseProjectile = 9f;
    [Tooltip("En dessous de cette distance, il recule au lieu de tirer")]
    [SerializeField] float distanceMin = 2.2f;

    float tPreparation;
    Quaternion reposBaton = Quaternion.identity;
    Vector3 tailleOrbe = Vector3.one;

    void Reset()
    {
        vieMax = 30f;
        degats = 5f;       // par projectile
        vitesse = 2.6f;
        portee = 5f;
        dureePreparation = 0.75f;
        dureeRecuperation = 1.8f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (baton != null) reposBaton = baton.localRotation;
        if (orbe != null) tailleOrbe = orbe.localScale;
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
        MettreAJourBaton();
        return deplacement;
    }

    protected override void Attaquer()
    {
        if (projectile == null) return;
        Vector3 depart = orbe != null ? orbe.position : transform.position + Vector3.up * 0.8f + transform.forward * 0.7f;
        Vector3 axe = Plat(transform.forward).normalized;
        int n = Mathf.Max(1, nombreProjectiles);
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0f : Mathf.Lerp(-ouverture * 0.5f, ouverture * 0.5f, i / (float)(n - 1));
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * axe;
            var p = Instantiate(projectile, depart, Quaternion.LookRotation(dir));
            p.Lancer(dir * vitesseProjectile, Degats);
        }
        LutinCamera.Shake(0.08f);
    }

    // Visuel provisoire : le bâton s'abaisse vers l'avant et l'orbe grossit pendant l'annonce.
    void MettreAJourBaton()
    {
        bool prepare = phase == Phase.Preparation;
        tPreparation = prepare ? tPreparation + Time.deltaTime : 0f;
        float k = prepare ? Mathf.Clamp01(tPreparation / Mathf.Max(0.01f, dureePreparation * MultiplicateurDureeAttaque)) : 0f;
        if (baton != null)
        {
            Quaternion voulue = reposBaton * Quaternion.Euler(70f * k, 0f, 0f);
            baton.localRotation = prepare ? voulue : Quaternion.Slerp(baton.localRotation, reposBaton, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
        if (orbe != null) orbe.localScale = tailleOrbe * (1f + k);
    }
}
