using UnityEngine;

// Un étage de la tour : la liste ordonnée de ses salles (T36).
// Le nombre de salles n'est pas fixé par le GDD (hypothèse : 5) : c'est simplement
// le nombre de salles placées dans la liste. Les salles sont numérotées dans l'ordre (étage-salle, ex. 1-3).
public class Etage : MonoBehaviour
{
    [SerializeField, Min(1)] int numero = 1;
    [Tooltip("Salles de l'étage, dans l'ordre de passage (la salle du marchand et celle du boss en dernier)")]
    [SerializeField] Salle[] salles = new Salle[0];

    public int Numero => numero;
    public int NombreDeSalles => salles.Length;

    void Awake()
    {
        for (int i = 0; i < salles.Length; i++)
            if (salles[i] != null) salles[i].Configurer(numero, i + 1);
    }
}
