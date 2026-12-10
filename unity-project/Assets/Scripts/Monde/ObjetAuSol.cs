using TMPro;
using UnityEngine;

// Objet posé au sol dans une salle (T24).
// - Bouton d'attaque à portée : ouvre le menu Prendre / Laisser (MenuLoot).
// - Impossible tant que tous les ennemis de la salle ne sont pas tués : le texte
//   « Terminer le combat en cours » s'affiche au-dessus de l'objet quand un lutin s'approche,
//   et le bouton d'attaque reste une attaque (on n'ouvre pas le menu par erreur en plein combat).
// - Objet unique : une fois pris, il disparaît. Laissé, il reste au sol pour tout le monde.
// - Objet bonus : si « objet » est vide et qu'une table de bonus est donnée, l'objet est tiré au sort
//   (en respectant les règles du Google Sheet, voir TirageBonus) quand la salle est terminée.
// - Si l'objet a un modèle (ItemData.modeleAuSol), il remplace la forme provisoire.
// - Un objet consommable (potion) est bu directement, sans menu.
[RequireComponent(typeof(SphereCollider))]
public class ObjetAuSol : MonoBehaviour, IInteractable
{
    [SerializeField] ItemData objet;
    [Tooltip("Modèle ou forme affichée (tourne sur elle-même)")]
    [SerializeField] Transform visuel;
    [Tooltip("Distance à laquelle le texte « Terminer le combat en cours » apparaît")]
    [SerializeField] float rayonTexte = 2.5f;
    [SerializeField] float vitesseRotation = 60f;
    [Tooltip("Objet vide : tiré au sort dans cette table quand la salle est terminée")]
    [SerializeField] TableDeBonus tirageAleatoire;

    Salle salle;
    TextMeshPro texte;
    Camera cam;

    public ItemData Objet => objet;

    // Pour poser un objet par le code (coffre, ennemi qui lâche un objet…).
    public void Definir(ItemData item)
    {
        objet = item;
        TirageBonus.NoterApparu(item);
        MontrerModele();
    }

    // Vrai tant que la salle de l'objet n'est pas terminée.
    bool CombatPasFini => salle != null && salle.EtatSalle != Salle.Etat.Terminee;

    void Awake()
    {
        salle = GetComponentInParent<Salle>();
        GetComponent<SphereCollider>().isTrigger = true; // détecté par le lutin, ne bloque rien
        texte = CreerTexte();
    }

    void Start()
    {
        if (objet != null) { TirageBonus.NoterApparu(objet); MontrerModele(); return; }
        if (tirageAleatoire == null) return;
        if (salle == null || salle.EtatSalle == Salle.Etat.Terminee) Tirer();
        else
        {
            SetVisible(false);
            salle.Terminee += OnSalleTerminee;
        }
    }

    void OnDestroy()
    {
        if (salle != null) salle.Terminee -= OnSalleTerminee;
    }

    void OnSalleTerminee(Salle s)
    {
        s.Terminee -= OnSalleTerminee;
        Tirer();
    }

    void Tirer()
    {
        var item = TirageBonus.Tirer(tirageAleatoire);
        if (item == null) { Destroy(gameObject); return; } // plus rien ne peut tomber
        Definir(item);
        SetVisible(true);
    }

    GameObject modeleInstance;

    void MontrerModele()
    {
        if (objet == null || objet.modeleAuSol == null || visuel == null) return;
        if (modeleInstance != null) Destroy(modeleInstance);
        // La forme provisoire est cachée, le modèle prend sa place (et tourne avec elle).
        foreach (var r in visuel.GetComponents<Renderer>()) r.enabled = false;
        modeleInstance = Instantiate(objet.modeleAuSol, visuel.position, Quaternion.identity, visuel);
        modeleInstance.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, visuel.lossyScale.x), 1f / Mathf.Max(0.01f, visuel.lossyScale.y), 1f / Mathf.Max(0.01f, visuel.lossyScale.z));
        modeleInstance.transform.rotation = Quaternion.identity;
        foreach (var c in modeleInstance.GetComponentsInChildren<Collider>()) Destroy(c);
    }

    void SetVisible(bool visible)
    {
        if (visuel != null) visuel.gameObject.SetActive(visible);
    }

    public bool CanInteract(PlayerStats player) => objet != null && !CombatPasFini && !MenuLoot.EstOuvert;

    public void Interact(PlayerStats player)
    {
        if (objet.consommable) Ramasser(player); // potion : bue au ramassage
        else MenuLoot.Ouvrir(this, player);
    }

    // Appelé par le menu quand le joueur choisit « Prendre ».
    public void Ramasser(PlayerStats player)
    {
        if (!objet.consommable) SonsDuJeu.JouerObjet(objet); // potion : son « Potion » joué par le lutin
        player.AddItem(objet);
        TirageBonus.NoterPris(objet);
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
