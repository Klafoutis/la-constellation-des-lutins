using UnityEngine;

// Porte entre deux salles : ouverte, sauf pendant le combat d'une des deux salles.
// On peut donc revenir en arrière dans l'étage. Le battant (visuel + collider) descend dans le sol.
public class Porte : MonoBehaviour
{
    [Tooltip("Battant de la porte : bloque le passage quand il est en place")]
    [SerializeField] Transform battant;
    [Tooltip("Distance dont le battant descend pour s'ouvrir")]
    [SerializeField] float descente = 1.1f;
    [SerializeField] float vitesse = 4f;

    Vector3 positionFermee;
    Collider bloqueur;
    float ouverture = 1f; // 0 = fermée, 1 = ouverte
    bool ouverte = true;

    public bool EstOuverte => ouverte;

    void Awake()
    {
        if (battant == null) battant = transform;
        positionFermee = battant.localPosition;
        bloqueur = battant.GetComponent<Collider>();
        Appliquer();
    }

    public void Ouvrir() => ouverte = true;
    public void Fermer() => ouverte = false;

    void Update()
    {
        float cible = ouverte ? 1f : 0f;
        if (Mathf.Approximately(ouverture, cible)) return;
        ouverture = Mathf.MoveTowards(ouverture, cible, vitesse / Mathf.Max(0.01f, descente) * Time.deltaTime);
        Appliquer();
    }

    void Appliquer()
    {
        battant.localPosition = positionFermee + Vector3.down * (descente * ouverture);
        // Le passage est bloqué dès que la porte commence à se fermer.
        if (bloqueur != null) bloqueur.enabled = !ouverte || ouverture < 0.95f;
    }
}
