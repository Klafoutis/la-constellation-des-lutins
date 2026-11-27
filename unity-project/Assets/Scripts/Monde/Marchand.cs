using UnityEngine;

// Le marchand (T76) : on lui parle avec le bouton d'attaque pour lui donner des objets contre de la vie.
// Le joueur perd le poids et la capacité de l'objet donné : c'est le moyen de retrouver de la vitesse.
// Plus l'objet est lourd, plus il rend de vie (vieParPoids PV par point de poids), plafonnée par Heal.
// On peut donner autant d'objets qu'on veut avant de quitter le dialogue.
[RequireComponent(typeof(CapsuleCollider))]
public class Marchand : MonoBehaviour, IInteractable
{
    [Tooltip("Vie rendue par point de poids de l'objet donné (barème de départ : 10)")]
    [SerializeField] float vieParPoids = 10f;

    public float VieRendue(ItemData item) => item != null ? Mathf.Max(0f, item.weight) * vieParPoids : 0f;

    public bool CanInteract(PlayerStats player) => !MenuMarchand.EstOuvert;

    public void Interact(PlayerStats player) => MenuMarchand.OuvrirDialogue(this, player);

    // Le joueur donne un objet au marchand et récupère de la vie.
    public void Donner(PlayerStats player, ItemData item)
    {
        float vie = VieRendue(item);
        player.RemoveItem(item);
        player.Heal(vie);
    }
}
