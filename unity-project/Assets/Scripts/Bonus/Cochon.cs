using UnityEngine;

// Cochon (carotte) : à la mort du lutin, celui-ci renaît de son corps avec toute sa vie, et le cochon disparaît.
// La renaissance est gérée par LutinBonus (PlayerStats.SaveFromDeath).
public class Cochon : CompagnonSuiveur
{
    public void Disparaitre()
    {
        Flash.Creer(transform.position + Vector3.up * 0.3f, 1.5f, new Color(1f, 0.75f, 0.8f, 0.7f));
        Destroy(gameObject);
    }
}
