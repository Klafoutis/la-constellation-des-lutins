using UnityEngine;

// VERSION PROVISOIRE — appartient à Dev B (le monde).
// Créée par Dev A pour tester le poids : Dev B la remplace ou la complète.
[CreateAssetMenu(menuName = "Lutins/Item")]
public class ItemData : ScriptableObject
{
    public string id;            // unique, ex. "plume_de_feu"
    public string displayName;   // affiché dans les menus
    public Sprite icon;          // fourni par la créa
    public float weight;         // poids ajouté au lutin
    public ItemEffect effect;    // capacité donnée par l'objet
    public float effectValue;
}

// Liste provisoire, à définir avec Dev B.
public enum ItemEffect
{
    None,
    MaxHealth,     // + effectValue points de vie maximum
    AttackDamage,  // + effectValue dégâts par coup
    AttackSpeed,   // + effectValue (0.2 = 20 %) de vitesse d'attaque
    FireDamage     // à appliquer par les ennemis (brûlure) : non géré côté lutin pour l'instant
}
