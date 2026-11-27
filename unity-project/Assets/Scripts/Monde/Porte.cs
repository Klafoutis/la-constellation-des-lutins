using UnityEngine;

// Porte entre deux salles : fermée pendant le combat, ouverte quand la salle est terminée.
// Le battant (visuel + collider) descend dans le sol pour s'ouvrir.
public class Porte : MonoBehaviour
{
    [Tooltip("Battant de la porte : bloque le passage quand il est en place")]
    [SerializeField] Transform battant;
    [SerializeField] bool ouverteAuDepart = true;
    [Tooltip("Distance dont le battant descend pour s'ouvrir")]
    [SerializeField] float descente = 2.4f;
    [SerializeField] float vitesse = 6f;

    Vector3 positionFermee;
    Collider bloqueur;
    float ouverture; // 0 = fermée, 1 = ouverte
    bool ouverte;

    public bool EstOuverte => ouverte;

    void Awake()
    {
        if (battant == null) battant = transform;
        positionFermee = battant.localPosition;
        bloqueur = battant.GetComponent<Collider>();
        ouverte = ouverteAuDepart;
        ouverture = ouverte ? 1f : 0f;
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
        // Le passage est bloqué dès que la porte commence à se fermer (pas de passage en force).
        if (bloqueur != null) bloqueur.enabled = !ouverte || ouverture < 0.95f;
    }
}
