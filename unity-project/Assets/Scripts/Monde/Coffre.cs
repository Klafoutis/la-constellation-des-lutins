using UnityEngine;

// Coffre (repris d'ExemplePF) : apparaît à la fin d'une salle (Salle.coffreEnFin) avec un petit rebond.
// À l'ouverture, il donne un objet tiré au sort dans la table de bonus (règles de TirageBonus) :
// une potion est bue tout de suite, les autres objets passent par le menu « Prendre / Laisser ».
[RequireComponent(typeof(SphereCollider))]
public class Coffre : MonoBehaviour, IInteractable
{
    [SerializeField] TableDeBonus table;
    [Tooltip("Couvercle (enfant) : pivote à l'ouverture")]
    [SerializeField] Transform couvercle;
    [Tooltip("Prefab d'objet au sol utilisé pour l'objet tiré")]
    [SerializeField] ObjetAuSol objetAuSol;

    bool ouvert;
    float apparition = 1f; // 0 → 1 pendant le rebond d'apparition
    Vector3 tailleBase;

    public TableDeBonus Table { get => table; set => table = value; }

    void Awake()
    {
        var c = GetComponent<SphereCollider>();
        c.isTrigger = true;
        c.radius = 1f;
        tailleBase = transform.localScale;
    }

    // Petite apparition quand il sort à la fin d'une salle.
    public void Apparaitre()
    {
        apparition = 0f;
        transform.localScale = tailleBase * 0.01f;
    }

    void Update()
    {
        if (apparition < 1f)
        {
            apparition = Mathf.Min(1f, apparition + Time.deltaTime * 3f);
            float k = 1f + Mathf.Sin(apparition * Mathf.PI) * 0.25f;
            transform.localScale = tailleBase * Mathf.Min(1f, apparition * 1.4f) * k;
            if (apparition >= 1f) transform.localScale = tailleBase;
        }
        if (ouvert && couvercle != null)
            couvercle.localRotation = Quaternion.Slerp(couvercle.localRotation, Quaternion.Euler(-110f, 0f, 0f), 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
    }

    public bool CanInteract(PlayerStats player) => !ouvert && apparition >= 1f && !MenuLoot.EstOuvert;

    public void Interact(PlayerStats player)
    {
        ouvert = true;
        LutinCamera.Shake(0.12f);
        var item = TirageBonus.Tirer(table);
        Vector3 haut = transform.position + Vector3.up * 1.6f;
        if (item == null)
        {
            Annonce.Afficher(haut, "Vide…", Color.gray);
            return;
        }
        if (item.consommable)
        {
            TirageBonus.NoterApparu(item);
            player.AddItem(item);
            TirageBonus.NoterPris(item);
            Annonce.Afficher(haut, $"{item.displayName} : +{item.Valeur(ItemEffect.Heal):0} PV", new Color(0.5f, 1f, 0.6f));
            return;
        }
        // L'objet sort du coffre, posé devant lui, et le menu s'ouvre tout de suite.
        if (objetAuSol == null) return;
        var o = Instantiate(objetAuSol, transform.position + transform.forward * 1.2f, Quaternion.identity);
        o.Definir(item);
        MenuLoot.Ouvrir(o, player);
    }
}
