using System.Collections.Generic;
using UnityEngine;

// Marchand (repris d'ExemplePF), avant le boss : on lui laisse un objet pour s'alléger, contre un peu de soin.
[RequireComponent(typeof(SphereCollider))]
public class Marchand : MonoBehaviour, IInteractable
{
    [Tooltip("Vie rendue pour chaque objet laissé")]
    [SerializeField] float soinParObjet = 20f;

    void Awake()
    {
        var c = GetComponent<SphereCollider>();
        c.isTrigger = true;
        c.radius = 1.2f;
    }

    public bool CanInteract(PlayerStats player) => !MenuChoix.EstOuvert && !MenuLoot.EstOuvert;

    public void Interact(PlayerStats p)
    {
        var options = new List<string>();
        var lignes = new List<string>();
        var objets = new List<ItemData>();
        if (p.Items.Count == 0)
        {
            lignes.Add("« Tu voyages léger, toi. Reviens quand ton sac sera plein. »");
        }
        else
        {
            lignes.Add("« Trop chargé ? Je te reprends un objet contre un peu de soin. »");
            lignes.Add($"Ton poids : {p.TotalWeight:0.#} ({Palier(p.Tier)})");
            // Un objet par nom (pas de doublons dans la liste), 7 au plus.
            foreach (var it in p.Items)
            {
                if (it == null || objets.Contains(it) || objets.Count >= 7) continue;
                objets.Add(it);
                options.Add($"Laisser {it.displayName} (−{it.weight:0.#} poids, +{soinParObjet:0} vie)");
            }
        }
        options.Add("Partir");
        int partir = options.Count - 1;

        MenuChoix.Ouvrir(p, "Le marchand", lignes.ToArray(), options.ToArray(), partir, choix =>
        {
            if (choix < 0 || choix >= objets.Count) return;
            p.RemoveItem(objets[choix]);
            p.Heal(soinParObjet);
            Annonce.Afficher(p.transform.position + Vector3.up * 2f, $"−{objets[choix].displayName}  +{soinParObjet:0} PV", new Color(0.5f, 1f, 0.6f));
        });
    }

    static string Palier(WeightTier t) => t == WeightTier.Lourd ? "lourd" : t == WeightTier.Normal ? "normal" : "léger";
}
