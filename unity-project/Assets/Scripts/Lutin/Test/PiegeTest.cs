using UnityEngine;

// OUTIL DE TEST de la scène Test_Lutin uniquement (pas pour le jeu final) :
// remplace les ennemis, objets et salles de Dev B en attendant.

// Zone qui blesse les lutins à intervalle régulier : sert à tester la vie, la mort
// et les frames d'invincibilité de l'esquive (traverser en esquivant = pas de dégâts).
public class PiegeTest : MonoBehaviour
{
    [SerializeField] float damage = 15f;
    [SerializeField] float interval = 0.4f;
    float nextTick;

    void OnTriggerStay(Collider other)
    {
        if (Time.time < nextTick) return;
        var stats = other.GetComponentInParent<PlayerStats>();
        if (stats == null || stats.IsDead) return;
        stats.TakeDamage(damage);
        nextTick = Time.time + interval;
    }
}
