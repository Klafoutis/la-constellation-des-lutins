using System.Collections.Generic;
using UnityEngine;

// Rats de l'étage 2 (RatArene, immortels), posé sur la racine de la salle.
// Arène de paris : avant l'arrivée des lutins, deux rats se battent au fond de la fosse (1 m sous le sol) sous les
// yeux des gobelins. Dès que le combat commence, ils filent dans le trou de souris de la paroi de la fosse et
// ressortent par le trou de souris du mur de la salle, puis mordent les gobelins (jamais les lutins). Quand il n'y a
// plus de gobelin, ils repartent par ce trou de la salle.
// Élevage de rats (avec un enclos) : les rats attendent dans l'enclos ; quand un lutin casse sa palissade (la porte),
// ils sont lâchés sur les gobelins, puis repartent par le trou de l'enclos.
// Les rats ne comptent pas dans le combat ; les gobelins les ignorent.
public class AreneRats : MonoBehaviour
{
    [Tooltip("Trou de souris d'où partent les rats (paroi de la fosse, ou fond de l'enclos)")]
    [SerializeField] Transform trou;
    [Tooltip("Arène : trou de souris du mur de la salle, par où les rats ressortent puis repartent (vide = aucun)")]
    [SerializeField] Transform trouSalle;
    [Tooltip("Élevage : palissade qui retient les rats (vide = arène, rats lâchés au début du combat)")]
    [SerializeField] DecorCassable enclos;

    Salle salle;
    readonly List<RatArene> rats = new List<RatArene>();
    readonly List<Ennemi> gobelins = new List<Ennemi>();
    Bounds fosse;
    bool aFosse;

    public void Definir(Transform trou, DecorCassable enclos = null, Transform trouSalle = null)
    {
        this.trou = trou;
        this.enclos = enclos;
        this.trouSalle = trouSalle;
    }

    // Le trou de souris est posé contre la paroi, face vers l'intérieur (+z local) : les rats entrent et sortent
    // juste devant lui.
    static Vector3 Devant(Transform t) => t.position + t.forward * 0.45f;
    public Vector3 EntreeSalle => trouSalle != null ? Devant(trouSalle) : transform.position;
    public Quaternion SortieTrouSalle => trouSalle != null ? trouSalle.rotation : Quaternion.identity;
    public Vector3 TrouDeDepart => trouSalle != null ? Devant(trouSalle) : trou != null ? Devant(trou) : transform.position;

    void Start()
    {
        salle = GetComponent<Salle>();
        GetComponentsInChildren(true, rats);
        GetComponentsInChildren(true, gobelins);
        // La fosse : le bord invisible posé au-dessus d'elle (BanqueSallesEtage2Builder.Sol).
        foreach (var c in GetComponentsInChildren<BoxCollider>(true))
            if (c.name.StartsWith("Bord de la fosse")) { fosse = c.bounds; aFosse = true; break; }
        if (enclos != null)
        {
            foreach (var r in rats) r.Attendre();
            enclos.Casse += _ => Lacher();
            return;
        }
        for (int i = 0; i < rats.Count; i++)
            rats[i].Combattre(rats[(i + 1) % rats.Count]);
        if (salle != null) salle.Demarree += _ => Lacher();
    }

    // Hauteur du sol sous un point : fond de la fosse (1 m plus bas) ou sol de la salle.
    public float SolSous(Vector3 p)
    {
        float sol = transform.position.y + 0.065f; // dessus des dalles
        if (aFosse && p.x > fosse.min.x && p.x < fosse.max.x && p.z > fosse.min.z && p.z < fosse.max.z) return sol - 1f;
        return sol;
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

    void Lacher()
    {
        Vector3? sortie = trouSalle != null && trou != null ? Devant(trou) : (Vector3?)null;
        foreach (var r in rats) if (r != null) r.Attaquer(this, sortie);
    }
}
