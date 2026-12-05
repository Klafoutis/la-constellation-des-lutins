using UnityEngine;

// Fausse porte d'une salle générée (rare : environ une salle sur trois, une au plus).
// Elle ne s'ouvre jamais ; avec le bouton d'interaction : « La porte semble fermée. ».
// Pendant le combat de la salle, le bouton reste une attaque.
public class FaussePorte : MonoBehaviour, IInteractable
{
    [SerializeField] Salle salle;
    [SerializeField] string message = "La porte semble fermée.";

    float prochainMessage;

    public void Definir(Salle salle) => this.salle = salle;

    public bool CanInteract(PlayerStats player) =>
        Time.time >= prochainMessage && (salle == null || !salle.CombatEnCours);

    public void Interact(PlayerStats player)
    {
        prochainMessage = Time.time + 1.2f;
        Vector3 ici = player != null ? player.transform.position : transform.position;
        Annonce.Afficher(ici + Vector3.up * 2.2f, message, new Color(0.9f, 0.85f, 0.7f));
    }
}
