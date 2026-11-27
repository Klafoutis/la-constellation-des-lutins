using System.Collections.Generic;
using UnityEngine;

// Étalage du marchand (T27) : 3 objets tirés au hasard dans le stock, différents pour chaque joueur.
// Le joueur choisit un objet, puis l'objet qu'il donne en échange : il perd le poids et la capacité
// de l'objet donné et gagne ceux de l'objet pris (RemoveItem puis AddItem).
// Un joueur sans objet ne peut rien échanger. Il peut aussi repartir sans rien prendre.
[RequireComponent(typeof(BoxCollider))]
public class Etalage : MonoBehaviour, IInteractable
{
    [Tooltip("Objets que le marchand peut proposer (tirés au hasard)")]
    [SerializeField] ItemData[] stock = new ItemData[0];
    [SerializeField, Min(1)] int objetsParJoueur = 3;

    // Offre de chaque joueur, tirée la première fois qu'il regarde l'étalage, puis gardée pour la visite.
    readonly Dictionary<int, List<ItemData>> offres = new Dictionary<int, List<ItemData>>();

    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    public bool CanInteract(PlayerStats player) => !MenuMarchand.EstOuvert;

    public void Interact(PlayerStats player) => MenuMarchand.OuvrirEtalage(this, player);

    public List<ItemData> OffrePour(PlayerStats player)
    {
        if (!offres.TryGetValue(player.PlayerIndex, out var offre))
        {
            offre = Tirer(player);
            offres[player.PlayerIndex] = offre;
        }
        return offre;
    }

    // Échange : le joueur donne « donne » et prend « prend » ; l'objet pris quitte l'étalage.
    public void Echanger(PlayerStats player, ItemData prend, ItemData donne)
    {
        player.RemoveItem(donne);
        player.AddItem(prend);
        OffrePour(player).Remove(prend);
    }

    // 3 objets au hasard, sans ceux que le joueur porte déjà ni ceux proposés à l'autre joueur
    // (en duo, l'offre est différente pour chacun). S'il n'y a pas assez d'objets, l'offre est plus courte.
    List<ItemData> Tirer(PlayerStats player)
    {
        var dejaProposes = new HashSet<ItemData>();
        foreach (var o in offres.Values) foreach (var it in o) dejaProposes.Add(it);

        var candidats = new List<ItemData>();
        foreach (var it in stock)
            if (it != null && !dejaProposes.Contains(it) && !Porte(player, it)) candidats.Add(it);

        var offre = new List<ItemData>();
        while (offre.Count < objetsParJoueur && candidats.Count > 0)
        {
            int i = Random.Range(0, candidats.Count);
            offre.Add(candidats[i]);
            candidats.RemoveAt(i);
        }
        return offre;
    }

    static bool Porte(PlayerStats player, ItemData item)
    {
        foreach (var it in player.Items) if (it == item) return true;
        return false;
    }
}
