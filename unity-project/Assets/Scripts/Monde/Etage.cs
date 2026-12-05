using System.Collections.Generic;
using UnityEngine;

// Un étage de la tour (T36) : un plan de salles avec des embranchements et des culs-de-sac.
// Les salles sont simplement placées comme enfants de l'étage, dans l'ordre qu'on veut.
// Le nombre de salles n'est pas fixé (hypothèse du GDD : 5) : c'est le nombre de salles placées.
// L'étage compte les salles terminées : c'est le numéro de salle du score (« étage-salle »).
// On peut revenir en arrière dans l'étage, mais pas vers l'étage précédent (sortie d'étage à sens unique).
public class Etage : MonoBehaviour
{
    [SerializeField, Min(1)] int numero = 1;
    [Tooltip("Où arrivent les lutins quand ils montent à cet étage")]
    [SerializeField] Transform pointDeDepart;
    [Tooltip("Multiplie la vie et les dégâts des ennemis de l'étage (difficulté croissante : 1, 1,3, 1,6…)")]
    [SerializeField, Min(0.1f)] float difficulte = 1f;

    public float Difficulte => difficulte;

    readonly List<Salle> terminees = new List<Salle>();
    readonly List<Salle> salles = new List<Salle>();

    // Salles de l'étage dans l'ordre du parcours (étage généré : les salles de combat puis le boss ;
    // le marchand à part). Vide pour un étage construit à la main (Test_Salle).
    public IReadOnlyList<Salle> Salles => salles;
    public Salle SalleDuMarchand { get; private set; }

    public void DefinirSalles(IEnumerable<Salle> ordre, Salle marchand)
    {
        salles.Clear();
        salles.AddRange(ordre);
        SalleDuMarchand = marchand;
    }

    public void DefinirPointDeDepart(Transform point) => pointDeDepart = point;

    public int Numero => numero;
    public Vector3 PointDeDepart => pointDeDepart != null ? pointDeDepart.position : transform.position;
    public int SallesTerminees => terminees.Count;
    public IReadOnlyList<Salle> OrdreDesSallesTerminees => terminees;

    // Appelé par une salle quand son dernier ennemi meurt.
    public void SalleTerminee(Salle salle)
    {
        if (!terminees.Contains(salle)) terminees.Add(salle);
    }
}
