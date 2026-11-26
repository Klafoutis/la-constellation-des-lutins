using UnityEngine;

// OUTIL DE TEST de la scène Test_Lutin uniquement (pas pour le jeu final) :
// remplace les ennemis, objets et salles de Dev B en attendant.

// Objet au sol : bouton d'attaque à portée = le lutin le prend directement (pas de menu de loot ici).
public class ObjetTest : MonoBehaviour, IInteractable
{
    [SerializeField] string displayName = "Pierre";
    [SerializeField] float weight = 3f;
    [SerializeField] ItemEffect effect = ItemEffect.None;
    [SerializeField] float effectValue;
    [Tooltip("Réapparaît après ce délai pour pouvoir refaire le test")]
    [SerializeField] float respawnDelay = 3f;

    float respawnAt = -1f;

    public bool CanInteract(PlayerStats player) => respawnAt < 0f;

    public void Interact(PlayerStats player)
    {
        // Chaque prise est un objet distinct (sinon RemoveItem retirerait toujours le même).
        var item = ScriptableObject.CreateInstance<ItemData>();
        item.id = "test_" + displayName.ToLowerInvariant();
        item.name = item.displayName = displayName;
        item.weight = weight;
        item.effect = effect;
        item.effectValue = effectValue;

        if (!player.CanCarry(item))
        {
            Debug.Log($"P{player.PlayerIndex} ne peut pas porter {displayName} : poids maximum atteint");
            return;
        }

        player.AddItem(item);
        Debug.Log($"P{player.PlayerIndex} prend {displayName} (+{weight}) : poids {player.TotalWeight}, palier {player.Tier}");
        SetVisible(false);
        respawnAt = Time.time + respawnDelay;
    }

    void Update()
    {
        if (respawnAt >= 0f && Time.time >= respawnAt)
        {
            respawnAt = -1f;
            SetVisible(true);
        }
    }

    void SetVisible(bool visible)
    {
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
    }
}
