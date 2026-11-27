using UnityEngine;

// Ennemi à distance de l'étage 1 : garde ses distances, s'arrête et clignote (annonce),
// puis lance un projectile vers le lutin le plus proche. Le projectile s'esquive.
public class EnnemiDistance : Ennemi
{
    [Header("Tir")]
    [SerializeField] Projectile projectile;
    [Tooltip("En dessous de cette distance, il recule au lieu de tirer")]
    [SerializeField] float distanceMin = 3.5f;
    [SerializeField] float vitesseProjectile = 7f;

    // Valeurs par défaut quand on ajoute le composant dans l'inspecteur.
    void Reset()
    {
        portee = 7f;
        vitesse = 2f;
        dureePreparation = 0.7f;
        dureeRecuperation = 1.4f;
    }

    // Trop loin : avance. Trop près : recule. Entre les deux : reste et tire.
    protected override Vector3 Direction(Vector3 versCible)
    {
        float d = versCible.magnitude;
        if (d > portee) return versCible.normalized;
        if (d < distanceMin) return -versCible.normalized;
        return Vector3.zero;
    }

    protected override void Attaquer()
    {
        if (projectile == null || cible == null) return;
        Vector3 depart = transform.position + Vector3.up * 0.7f + transform.forward * 0.6f;
        Vector3 vise = cible.transform.position + Vector3.up * 0.6f;
        var p = Instantiate(projectile, depart, Quaternion.identity);
        p.Lancer(Plat(vise - depart).normalized * vitesseProjectile, Degats);
    }
}
