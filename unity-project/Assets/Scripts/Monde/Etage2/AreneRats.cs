using System.Collections.Generic;
using UnityEngine;

// Arène de paris (étage 2), posé sur la racine de la salle. Avant l'arrivée des lutins, deux rats (RatArene)
// se battent au fond de la fosse (1 m sous le sol) sous les yeux des gobelins. Dès que le combat de la salle
// commence, ils prennent peur et filent dans le trou de souris creusé dans la paroi de la fosse.
// (Ancien comportement, gardé dans RatArene.Attaquer : les rats mordaient les gobelins.)
// Les rats ne comptent pas dans le combat ; les gobelins les ignorent.
public class AreneRats : MonoBehaviour
{
    [Tooltip("Trou de souris (les rats y disparaissent à la fin)")]
    [SerializeField] Transform trou;

    Salle salle;
    readonly List<RatArene> rats = new List<RatArene>();
    readonly List<Ennemi> gobelins = new List<Ennemi>();

    public void Definir(Transform trou) => this.trou = trou;

    void Start()
    {
        salle = GetComponent<Salle>();
        GetComponentsInChildren(true, rats);
        GetComponentsInChildren(true, gobelins);
        for (int i = 0; i < rats.Count; i++)
            rats[i].Combattre(rats[(i + 1) % rats.Count]);
        if (salle != null)
        {
            salle.Demarree += _ => Fuir();
        }
    }

    // Gobelin vivant le plus proche d'un point (null s'il n'y en a plus).
    public Ennemi GobelinProche(Vector3 depuis)
    {
        Ennemi meilleur = null;
        float d2Min = float.MaxValue;
        foreach (var g in gobelins)
        {
            if (g == null || g.EstMort) continue;
            float d2 = (g.transform.position - depuis).sqrMagnitude;
            if (d2 < d2Min) { d2Min = d2; meilleur = g; }
        }
        return meilleur;
    }

    void Fuir()
    {
        var sortie = trou != null ? trou.position : transform.position;
        foreach (var r in rats) if (r != null) r.Fuir(sortie);
    }
}
