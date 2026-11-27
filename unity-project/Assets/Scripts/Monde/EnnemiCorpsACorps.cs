using System.Collections.Generic;
using UnityEngine;

// Ennemi corps à corps de l'étage 1 (ex. petit ogre) : marche vers le lutin le plus proche,
// s'arrête et clignote (annonce), puis frappe devant lui. Esquiver pendant l'annonce évite le coup.
public class EnnemiCorpsACorps : Ennemi
{
    [Header("Coup")]
    [Tooltip("Rayon de la zone touchée devant l'ennemi")]
    [SerializeField] float rayonCoup = 0.9f;

    static readonly Collider[] touches = new Collider[16];
    readonly HashSet<PlayerStats> dejaTouches = new HashSet<PlayerStats>();

    protected override void Attaquer()
    {
        Vector3 centre = transform.position + Vector3.up * 0.6f + transform.forward * (portee * 0.6f);
        int n = Physics.OverlapSphereNonAlloc(centre, rayonCoup, touches, ~0, QueryTriggerInteraction.Ignore);
        dejaTouches.Clear();
        for (int i = 0; i < n; i++)
        {
            var lutin = touches[i].GetComponentInParent<PlayerStats>();
            if (lutin != null && dejaTouches.Add(lutin)) lutin.TakeDamage(Degats, transform.position); // ignoré pendant l'esquive
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.6f + transform.forward * (portee * 0.6f), rayonCoup);
    }
}
