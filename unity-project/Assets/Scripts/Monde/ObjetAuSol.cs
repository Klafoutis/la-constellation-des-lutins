using TMPro;
using UnityEngine;

// Objet posé au sol dans une salle (T24).
// - Bouton d'attaque à portée : ouvre le menu Prendre / Laisser (MenuLoot).
// - Impossible tant que tous les ennemis de la salle ne sont pas tués : le texte
//   « Terminer le combat en cours » s'affiche au-dessus de l'objet quand un lutin s'approche,
//   et le bouton d'attaque reste une attaque (on n'ouvre pas le menu par erreur en plein combat).
// - Objet unique : une fois pris, il disparaît. Laissé, il reste au sol pour tout le monde.
[RequireComponent(typeof(SphereCollider))]
public class ObjetAuSol : MonoBehaviour, IInteractable
{
    [SerializeField] ItemData objet;
    [Tooltip("Modèle ou forme affichée (tourne sur elle-même)")]
    [SerializeField] Transform visuel;
    [Tooltip("Distance à laquelle le texte « Terminer le combat en cours » apparaît")]
    [SerializeField] float rayonTexte = 2.5f;
    [SerializeField] float vitesseRotation = 60f;

    Salle salle;
    TextMeshPro texte;
    Camera cam;

    public ItemData Objet => objet;

    // Vrai tant que la salle de l'objet n'est pas terminée.
    bool CombatPasFini => salle != null && salle.EtatSalle != Salle.Etat.Terminee;

    void Awake()
    {
        salle = GetComponentInParent<Salle>();
        GetComponent<SphereCollider>().isTrigger = true; // détecté par le lutin, ne bloque rien
        texte = CreerTexte();
    }

    public bool CanInteract(PlayerStats player) => objet != null && !CombatPasFini && !MenuLoot.EstOuvert;

    public void Interact(PlayerStats player) => MenuLoot.Ouvrir(this, player);

    // Appelé par le menu quand le joueur choisit « Prendre ».
    public void Ramasser(PlayerStats player)
    {
        player.AddItem(objet);
        Destroy(gameObject);
    }

    void Update()
    {
        if (visuel != null) visuel.Rotate(0f, vitesseRotation * Time.deltaTime, 0f, Space.World);
        texte.gameObject.SetActive(CombatPasFini && LutinProche());
    }

    void LateUpdate()
    {
        // Le texte fait toujours face à la caméra.
        if (cam == null) cam = Camera.main;
        if (cam != null && texte.gameObject.activeSelf) texte.transform.rotation = cam.transform.rotation;
    }

    bool LutinProche()
    {
        var m = LutinsManager.Instance;
        if (m == null) return false;
        float r2 = rayonTexte * rayonTexte;
        foreach (var p in m.Players)
            if (p != null && !p.IsDead && (p.transform.position - transform.position).sqrMagnitude < r2) return true;
        return false;
    }

    TextMeshPro CreerTexte()
    {
        var go = new GameObject("Texte combat");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.3f, 0f);
        var t = go.AddComponent<TextMeshPro>();
        t.text = "Terminer le combat en cours";
        t.fontSize = 3f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 0.92f, 0.7f);
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(30, 25, 40, 255);
        t.rectTransform.sizeDelta = new Vector2(8f, 1f);
        go.SetActive(false);
        return t;
    }
}
