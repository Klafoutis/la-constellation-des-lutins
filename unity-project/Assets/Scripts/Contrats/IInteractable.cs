// Contrat proposé par Dev A à Dev B : à relire ensemble.
//
// Le bouton d'attaque sert aussi à interagir. Règle validée :
// si un objet interactif est à portée ET que l'interaction est possible, on interagit ;
// sinon on attaque. Dev B implémente ces interfaces sur ses objets (loot, marchand, étoile, ennemis).

// Objet avec lequel le lutin peut interagir (objet au sol, marchand, étoile...).
public interface IInteractable
{
    // false si l'interaction est impossible pour l'instant (ex. combat en cours dans la salle) :
    // le lutin attaque alors à la place.
    bool CanInteract(PlayerStats player);

    // Appelé quand le joueur appuie sur attaque à portée. player.PlayerIndex = joueur qui interagit.
    void Interact(PlayerStats player);
}

// Tout ce que l'épée du lutin peut toucher (ennemis, boss...).
public interface IDamageable
{
    void TakeHit(float damage, PlayerStats attacker);
}
