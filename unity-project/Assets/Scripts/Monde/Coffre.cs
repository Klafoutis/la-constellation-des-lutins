using TMPro;
using UnityEngine;

// Coffre (repris d'ExemplePF) : apparaît à la fin d'une salle (Salle.coffreEnFin) avec un petit rebond.
// N'apparaît pas à chaque fois : Salle.chanceCoffre (50 % par défaut).
// À l'ouverture, il fait tomber par terre, devant lui, un objet tiré au sort dans la table de bonus
// (règles de TirageBonus), et le propose tout de suite au lutin qui l'a ouvert (ObjetAuSol :
// menu « Prendre / Laisser », potion bue directement). Laissé, l'objet reste au sol et se ramasse plus tard.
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
    Transform indication;
    TextMeshPro texteIndication;
    float hauteurIndication = 1.2f; // au-dessus du pivot, en mètres

    public TableDeBonus Table { get => table; set => table = value; }

    void Awake()
    {
        var c = GetComponent<SphereCollider>();
        c.isTrigger = true;
        c.radius = 1f;
        tailleBase = transform.localScale;
        AjouterCorpsSolide();
        CreerIndication();
    }

    // Bouton à presser, affiché au-dessus du coffre tant qu'il est fermé (le bouton 1 sert à interagir).
    void CreerIndication()
    {
        foreach (var r in GetComponentsInChildren<Renderer>())
            hauteurIndication = Mathf.Max(hauteurIndication, r.bounds.max.y - transform.position.y + 0.6f);
        var go = new GameObject("Indication bouton");
        go.transform.SetParent(transform, false);
        texteIndication = go.AddComponent<TextMeshPro>();
        // TextMeshPro remplace le Transform de l'objet par un RectTransform : on mémorise le transform APRÈS l'ajout
        // (avant, la référence visait l'ancien Transform détruit : MissingReferenceException dans LateUpdate).
        indication = texteIndication.transform;
        texteIndication.text = "Bouton 1";
        texteIndication.fontSize = 3f;
        texteIndication.color = new Color(1f, 0.85f, 0.3f);
        texteIndication.alignment = TextAlignmentOptions.Center;
        texteIndication.fontStyle = FontStyles.Bold;
        texteIndication.outlineWidth = 0.25f;
        texteIndication.outlineColor = Color.black;
        texteIndication.rectTransform.sizeDelta = new Vector2(8f, 1f);
    }

    // Garde l'indication de taille constante (le coffre grandit pendant son apparition), face à la caméra, et qui flotte.
    void LateUpdate()
    {
        if (indication == null || texteIndication == null) return;
        bool visible = !ouvert && apparition >= 1f;
        texteIndication.enabled = visible;
        if (!visible) return;
        indication.position = transform.position + Vector3.up * (hauteurIndication + 0.08f * Mathf.Sin(Time.unscaledTime * 3f));
        var cam = Camera.main;
        if (cam != null) indication.rotation = cam.transform.rotation;
        var p = transform.lossyScale;
        indication.localScale = new Vector3(1f / Mathf.Max(p.x, 0.0001f), 1f / Mathf.Max(p.y, 0.0001f), 1f / Mathf.Max(p.z, 0.0001f));
    }

    // La sphère ci-dessus ne sert qu'à l'interaction (trigger) : sans autre collider, les lutins
    // passaient à travers le coffre. On ajoute une boîte solide ajustée au modèle 3D (rendus enfants),
    // calculée ici avant le rebond d'apparition, qui la fait grandir avec le coffre.
    void AjouterCorpsSolide()
    {
        var rendus = GetComponentsInChildren<Renderer>();
        if (rendus.Length == 0) return;
        Bounds b = default;
        bool premier = true;
        foreach (var r in rendus)
        {
            var e = r.bounds.extents;
            for (int i = 0; i < 8; i++)
            {
                var coin = r.bounds.center + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var local = transform.InverseTransformPoint(coin);
                if (premier) { b = new Bounds(local, Vector3.zero); premier = false; }
                else b.Encapsulate(local);
            }
        }
        var boite = gameObject.AddComponent<BoxCollider>();
        boite.center = b.center;
        boite.size = b.size;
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
        // L'objet sort du coffre et tombe par terre devant lui (dans la salle, déjà terminée).
        if (objetAuSol == null) return;
        var o = Instantiate(objetAuSol, transform.position + transform.forward * 1.2f, Quaternion.identity, transform.parent);
        o.Definir(item);
        o.Interact(player); // proposition de l'objet dès l'ouverture, sans second appui
    }
}
