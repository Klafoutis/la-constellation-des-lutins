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

    // Porte construite par le code (GenerateurEtage) : à appeler avant l'activation de l'objet (Awake).
    public void Configurer(Transform battant, float descente)
    {
        this.battant = battant;
        this.descente = descente;
    }

    // Fermée tout de suite, sans animation (porte de sortie d'une salle pas encore faite).
    public void FermerImmediatement()
    {
        ouverte = false;
        ouverture = 0f;
        if (battant != null) Appliquer();
    }

    // Change la hauteur du battant (porte générée qui s'abaisse avec son pan de mur, BrouillardEtage).
    public void Redimensionner(float hauteur)
    {
        if (battant == null) return;
        var s = battant.localScale;
        s.y = hauteur;
        battant.localScale = s;
        positionFermee = new Vector3(positionFermee.x, hauteur * 0.5f, positionFermee.z);
        descente = hauteur + 0.1f;
        Appliquer();
    }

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
