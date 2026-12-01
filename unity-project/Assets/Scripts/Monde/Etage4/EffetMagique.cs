using UnityEngine;

// Effet d'un sort (étage 4), à mettre à côté d'un Projectile : appliqué au lutin touché, en plus des dégâts.
// Rien ne se passe si le coup a été esquivé, ou bloqué par un point d'armure.
//   - Feu    : brûlure (dégâts réguliers, orange) ;
//   - Glace  : ralentissement ;
//   - Astral : rien de plus au contact, mais le mage multiplie les dégâts du sort (multiplicateurDegats).
public class EffetMagique : MonoBehaviour, IEffetLutin
{
    public enum Element { Aucun, Feu, Glace, Astral }

    [SerializeField] Element element = Element.Aucun;
    [Tooltip("Dégâts du sort multipliés par cette valeur (sort astral plus fort)")]
    [SerializeField] float multiplicateurDegats = 1f;

    [Header("Feu")]
    [SerializeField] float brulureParSeconde = 3f;
    [SerializeField] float dureeBrulure = 3f;

    [Header("Glace")]
    [Tooltip("Vitesse du lutin gelé (0,5 = moitié moins vite)")]
    [SerializeField, Range(0.1f, 1f)] float ralentissement = 0.5f;
    [SerializeField] float dureeRalenti = 2f;

    float facteur = 1f;

    public Element Type => element;
    public float MultiplicateurDegats => multiplicateurDegats;

    // Appelé par le mage juste après le tir : la brûlure suit la difficulté de l'étage.
    public void Regler(float facteurDifficulte) => facteur = facteurDifficulte;

    public void Appliquer(PlayerStats lutin)
    {
        switch (element)
        {
            case Element.Feu: EtatsLutin.Bruler(lutin, brulureParSeconde * facteur, dureeBrulure); break;
            case Element.Glace: EtatsLutin.Ralentir(lutin, ralentissement, dureeRalenti); break;
        }
    }
}

// Effet en plus des dégâts quand un Projectile touche un lutin (voir Projectile).
public interface IEffetLutin
{
    void Appliquer(PlayerStats lutin);
}
