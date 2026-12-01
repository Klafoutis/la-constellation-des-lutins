using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// Étalage du marchand (T27) : les objets à échanger sont exposés sur la table, avec leur vrai modèle
// (ItemData.modeleAuSol) à la place des cubes provisoires. Ce qu'on voit est exactement ce qui est proposé.
// Les objets sont tirés au hasard dans le stock à l'arrivée et partagés entre les joueurs :
// un objet pris disparaît de la table pour tout le monde.
// Le joueur choisit un objet, puis l'objet qu'il donne en échange : il perd le poids et la capacité
// de l'objet donné et gagne ceux de l'objet pris (RemoveItem puis AddItem).
// Un joueur ne se voit pas proposer un objet qu'il porte déjà. Il peut aussi repartir sans rien prendre.
// Emplacements : les enfants « Objet expose » posés par le constructeur de salle (le cube reste
// affiché seulement si l'objet n'a pas de modèle).
[RequireComponent(typeof(BoxCollider))]
public class Etalage : MonoBehaviour, IInteractable
{
    [Tooltip("Objets que le marchand peut proposer (tirés au hasard)")]
    [SerializeField] ItemData[] stock = new ItemData[0];
    [Tooltip("Nombre d'objets exposés si la table n'a pas d'emplacements « Objet expose »")]
    [FormerlySerializedAs("objetsParJoueur")]
    [SerializeField, Min(1)] int objetsExposes = 3;
    [Tooltip("Taille des modèles sur la table (1 = taille au sol)")]
    [SerializeField] float tailleModele = 0.7f;
    [SerializeField] float vitesseRotation = 40f;

    const string NomEmplacement = "Objet expose";
    const float HauteurTable = 0.9f; // dessus de la table du constructeur de salle

    class Expose { public ItemData item; public Transform cube; public Transform modele; }
    readonly List<Expose> exposes = new List<Expose>();

    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    void Start()
    {
        var emplacements = new List<Transform>();
        foreach (Transform t in transform) if (t.name.StartsWith(NomEmplacement)) emplacements.Add(t);

        var tirage = Tirer(emplacements.Count > 0 ? emplacements.Count : objetsExposes);
        for (int i = 0; i < tirage.Count; i++)
        {
            var e = new Expose { item = tirage[i] };
            Vector3 pos = i < emplacements.Count ? emplacements[i].localPosition : new Vector3(-0.7f + 0.7f * i, 0f, 0f);
            if (i < emplacements.Count) e.cube = emplacements[i];
            if (e.item.modeleAuSol != null)
            {
                var m = Instantiate(e.item.modeleAuSol, transform);
                m.name = "Modele " + e.item.displayName;
                m.transform.localPosition = new Vector3(pos.x, HauteurTable, pos.z);
                m.transform.localRotation = Quaternion.identity;
                m.transform.localScale = Vector3.one * tailleModele;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                e.modele = m.transform;
                if (e.cube != null) e.cube.gameObject.SetActive(false);
            }
            exposes.Add(e);
        }
        // Emplacements en trop (stock trop petit) : on les cache.
        for (int i = tirage.Count; i < emplacements.Count; i++) emplacements[i].gameObject.SetActive(false);
    }

    void Update()
    {
        foreach (var e in exposes)
        {
            var t = e.modele != null ? e.modele : e.cube;
            if (t != null) t.Rotate(0f, vitesseRotation * Time.deltaTime, 0f, Space.World);
        }
    }

    public bool CanInteract(PlayerStats player) => !MenuMarchand.EstOuvert;

    public void Interact(PlayerStats player) => MenuMarchand.OuvrirEtalage(this, player);

    // Objets exposés que ce joueur peut prendre (sans ceux qu'il porte déjà).
    public List<ItemData> OffrePour(PlayerStats player)
    {
        var offre = new List<ItemData>();
        foreach (var e in exposes) if (!Porte(player, e.item)) offre.Add(e.item);
        return offre;
    }

    // Échange : le joueur donne « donne » et prend « prend » ; l'objet pris quitte la table.
    public void Echanger(PlayerStats player, ItemData prend, ItemData donne)
    {
        player.RemoveItem(donne);
        player.AddItem(prend);
        var e = exposes.Find(x => x.item == prend);
        if (e == null) return;
        if (e.modele != null) Destroy(e.modele.gameObject);
        if (e.cube != null) e.cube.gameObject.SetActive(false);
        exposes.Remove(e);
    }

    // Objets au hasard dans le stock, sans doublon. S'il n'y en a pas assez, la table est moins remplie.
    List<ItemData> Tirer(int nombre)
    {
        var candidats = new List<ItemData>();
        foreach (var it in stock) if (it != null && !candidats.Contains(it)) candidats.Add(it);

        var tirage = new List<ItemData>();
        while (tirage.Count < nombre && candidats.Count > 0)
        {
            int i = Random.Range(0, candidats.Count);
            tirage.Add(candidats[i]);
            candidats.RemoveAt(i);
        }
        return tirage;
    }

    static bool Porte(PlayerStats player, ItemData item)
    {
        foreach (var it in player.Items) if (it == item) return true;
        return false;
    }
}
