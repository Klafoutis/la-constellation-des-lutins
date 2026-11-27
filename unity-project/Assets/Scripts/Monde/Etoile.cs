using UnityEngine;

// Étoile de l'étage (reprise d'ExemplePF) : accrochée au mur de la salle du boss, elle tourne doucement.
// À la mort du boss, elle descend ; un lutin la prend avec le bouton d'attaque :
// StarCollected(étage) puis RunWon (fin du dernier étage jouable).
[RequireComponent(typeof(SphereCollider))]
public class Etoile : MonoBehaviour, IInteractable
{
    [Tooltip("Visuel qui tourne sur lui-même")]
    [SerializeField] Transform pivot;
    [SerializeField, Min(1)] int etage = 1;
    [Tooltip("Vrai = prendre l'étoile termine la partie (dernier étage jouable)")]
    [SerializeField] bool derniereEtoile = true;

    bool liberee, prise;
    Vector3 pointArrivee;

    void Awake()
    {
        var c = GetComponent<SphereCollider>();
        c.isTrigger = true;
        c.radius = 1.2f;
    }

    public void Liberer(Vector3 point)
    {
        liberee = true;
        pointArrivee = point;
    }

    bool Arrivee => liberee && Vector3.Distance(transform.position, pointArrivee) < 0.05f;

    void Update()
    {
        if (pivot != null) pivot.Rotate(0f, (liberee ? 220f : 40f) * Time.deltaTime, 0f, Space.Self);
        if (liberee) transform.position = Vector3.MoveTowards(transform.position, pointArrivee, 5f * Time.deltaTime);
    }

    public bool CanInteract(PlayerStats player) => Arrivee && !prise;

    public void Interact(PlayerStats player)
    {
        prise = true;
        Flash.Creer(transform.position, 3f, new Color(1f, 0.95f, 0.5f, 0.6f));
        GameEvents.RaiseStarCollected(etage);
        if (derniereEtoile) GameEvents.RaiseRunWon();
        gameObject.SetActive(false);
    }
}
