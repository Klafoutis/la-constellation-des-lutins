using UnityEngine;

// OUTIL DE TEST de la scène Test_Lutin uniquement (pas pour le jeu final) :
// remplace les ennemis, objets et salles de Dev B en attendant.

// Mannequin qu'on peut frapper à l'épée.
public class MannequinTest : MonoBehaviour, IDamageable
{
    [SerializeField] float maxHealth = 60f;
    float health;
    Renderer rend;
    Color baseColor;
    float flash;

    void Awake()
    {
        health = maxHealth;
        rend = GetComponentInChildren<Renderer>();
        if (rend != null) baseColor = rend.material.color;
    }

    public void TakeHit(float damage, PlayerStats attacker)
    {
        health -= damage;
        flash = 0.12f;
        Debug.Log($"{name} touché par P{attacker.PlayerIndex} : -{damage} (reste {Mathf.Max(0f, health)})");
        if (health <= 0f) health = maxHealth; // il « revient » pour continuer les tests
    }

    void Update()
    {
        if (rend == null) return;
        flash -= Time.deltaTime;
        rend.material.color = flash > 0f ? Color.white : baseColor;
    }
}
