using UnityEngine;

// Porte entre deux salles : ouverte, sauf pendant le combat d'une des deux salles.
// On peut donc revenir en arrière dans l'étage. Le battant (visuel + collider) descend dans le sol.
// Porte double (étage habillé, ConfigurerDouble) : deux battants s'ouvrent au milieu en pivotant vers +z local
// et se rabattent contre les murs du couloir ; un battant rabattu contre un mur bas est coupé à sa hauteur
// une fois la porte ouverte, et reprend toute sa hauteur dès qu'elle se referme.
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

    // Porte double
    Transform battantG, battantD;
    Collider[] bloqueursDoubles;
    System.Func<bool> murBasG, murBasD;
    System.Action<GameObject, bool> couper; // (battant, coupé ?)
    bool coupeG, coupeD;
    float prochainControle;
    bool Double => battantG != null && battantD != null;

    void Awake()
    {
        if (Double) { Appliquer(); return; }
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

    // Porte double construite par le code : à appeler avant l'activation de l'objet (Awake).
    // murBasG/D : vrai si le mur contre lequel ce battant se rabat est bas (à l'instant présent).
    public void ConfigurerDouble(Transform gauche, Transform droite, System.Func<bool> murBasG, System.Func<bool> murBasD,
                                 System.Action<GameObject, bool> couper, float vitesseOuverture = 1.6f)
    {
        battantG = gauche;
        battantD = droite;
        this.murBasG = murBasG;
        this.murBasD = murBasD;
        this.couper = couper;
        vitesse = vitesseOuverture; // tours de 0 à 1 par seconde
        descente = 1f;
        var l = new System.Collections.Generic.List<Collider>();
        l.AddRange(gauche.GetComponentsInChildren<Collider>(true));
        l.AddRange(droite.GetComponentsInChildren<Collider>(true));
        bloqueursDoubles = l.ToArray();
    }

    // Fermée tout de suite, sans animation (porte de sortie d'une salle pas encore faite).
    public void FermerImmediatement()
    {
        ouverte = false;
        ouverture = 0f;
        if (battant != null || Double) Appliquer();
    }

    // Change la hauteur du battant (porte générée qui s'abaisse avec son pan de mur, BrouillardEtage).
    public void Redimensionner(float hauteur)
    {
        if (Double || battant == null) return; // la porte double garde toute sa hauteur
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
        if (Mathf.Approximately(ouverture, cible))
        {
            // Porte double ouverte : le mur d'à côté peut s'abaisser ou remonter (brouillard).
            if (Double && ouverte && Time.time >= prochainControle) { prochainControle = Time.time + 0.4f; Couper(); }
            return;
        }
        ouverture = Mathf.MoveTowards(ouverture, cible, vitesse / Mathf.Max(0.01f, descente) * Time.deltaTime);
        Appliquer();
    }

    void Appliquer()
    {
        if (Double)
        {
            // Courbe douce, un peu plus vite au début (les battants sont poussés).
            float o = 1f - (1f - ouverture) * (1f - ouverture);
            battantG.localRotation = Quaternion.Euler(0f, -90f * o, 0f);
            battantD.localRotation = Quaternion.Euler(0f, 90f * o, 0f);
            bool bloque = !ouverte || ouverture < 0.95f;
            foreach (var c in bloqueursDoubles) if (c != null) c.enabled = bloque;
            Couper();
            return;
        }
        battant.localPosition = positionFermee + Vector3.down * (descente * ouverture);
        // Le passage est bloqué dès que la porte commence à se fermer.
        if (bloqueur != null) bloqueur.enabled = !ouverte || ouverture < 0.95f;
    }

    // Coupe (ou rend entier) chaque battant selon l'état de la porte et du mur contre lequel il se rabat.
    void Couper()
    {
        if (couper == null) return;
        bool finie = ouverte && ouverture >= 0.999f;
        bool g = finie && murBasG != null && murBasG();
        bool d = finie && murBasD != null && murBasD();
        if (g != coupeG) { coupeG = g; couper(battantG.gameObject, g); }
        if (d != coupeD) { coupeD = d; couper(battantD.gameObject, d); }
    }
}
