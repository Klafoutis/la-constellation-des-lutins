using System;
using System.Collections.Generic;
using UnityEngine;

// VERSION PROVISOIRE — appartient à Dev B (le monde).
// Créée par Dev A pour tester le poids, complétée pour les objets bonus (liste du Google Sheet
// « Liste des bonus — La constellation des lutins »).
//
// Un objet a une capacité principale (effect / effectValue) et, si besoin, d'autres capacités
// (autresEffets) : ex. la poudre blanche enlève de la vie max mais donne de la vitesse.
// Les visuels sont des prefabs : remplacer modeleAuSol / prefabEffet par les vrais modèles
// suffit, sans toucher au code.
[CreateAssetMenu(menuName = "Lutins/Item")]
public class ItemData : ScriptableObject
{
    public string id;            // unique, ex. "plume_de_feu"
    public string displayName;   // affiché dans les menus
    public Sprite icon;          // fourni par la créa
    public float weight;         // poids ajouté au lutin
    public ItemEffect effect;    // capacité donnée par l'objet
    public float effectValue;

    [Header("Bonus")]
    public BonusCategorie categorie;
    [Tooltip("Texte court affiché dans le menu Prendre / Laisser. Vide = texte calculé à partir des capacités")]
    [TextArea(1, 3)] public string description;
    [Tooltip("Capacités en plus de la capacité principale")]
    public ItemModifier[] autresEffets = new ItemModifier[0];
    [Tooltip("Vrai = utilisé tout de suite au ramassage (potion) : pas gardé, pas de poids")]
    public bool consommable;

    [Header("Visuels (prefabs remplaçables)")]
    [Tooltip("Modèle affiché quand l'objet est au sol. Vide = forme provisoire du prefab ObjetAuSol")]
    public GameObject modeleAuSol;
    [Tooltip("Prefab utilisé par la capacité : compagnon (cochon, hibou), joyau orbital, bombe…")]
    public GameObject prefabEffet;

    [Header("Règles de tirage")]
    public RegleDeTirage regles = new RegleDeTirage();

    // Capacité principale + autres capacités.
    public IEnumerable<ItemModifier> TousLesEffets()
    {
        if (effect != ItemEffect.None) yield return new ItemModifier { effect = effect, value = effectValue };
        if (autresEffets == null) yield break;
        foreach (var m in autresEffets)
            if (m.effect != ItemEffect.None) yield return m;
    }

    public float Valeur(ItemEffect e)
    {
        float sum = 0f;
        foreach (var m in TousLesEffets()) if (m.effect == e) sum += m.value;
        return sum;
    }

    public bool A(ItemEffect e)
    {
        foreach (var m in TousLesEffets()) if (m.effect == e) return true;
        return false;
    }
}

[Serializable]
public struct ItemModifier
{
    public ItemEffect effect;
    public float value;
}

// Quand un objet peut apparaître (tirage aléatoire, voir TirageBonus).
[Serializable]
public class RegleDeTirage
{
    [Tooltip("Nombre maximum d'apparitions par partie (0 = illimité)")]
    public int maxParPartie = 1;
    [Tooltip("L'objet ne tombe qu'après que celui-ci a été pris (ex. marteau en acier après le marteau en fer)")]
    public ItemData requis;
    [Tooltip("Objets au même effet : dès que l'un est pris, les autres du groupe ne tombent plus")]
    public string groupeExclusif;
    [Tooltip("Ne tombe que si un lutin n'a pas toute sa vie (potions)")]
    public bool seulementSiBlesse;
    [Tooltip("Chance relative d'être tiré (1 = normal, 0.3 = rare)")]
    public float rarete = 1f;
}

// Catégories du Google Sheet (onglet « Dropdown options »).
public enum BonusCategorie { Arme, Attaque, Defense, Mobilite, Esquive, Elementaire, Soin, Compagnon, Special }

// Capacités. NE PAS changer l'ordre (les assets stockent le numéro) : ajouter à la fin.
public enum ItemEffect
{
    None,
    MaxHealth,       // + valeur points de vie maximum (négatif = en moins)
    AttackDamage,    // + valeur dégâts par coup
    AttackSpeed,     // + valeur (0.2 = 20 %) de vitesse d'attaque (négatif = plus lent)
    FireDamage,      // brûlure : valeur = dégâts par seconde (non cumulable)
    MoveSpeed,       // + valeur (0.15 = 15 %) de vitesse de déplacement
    AttackRange,     // + valeur unités de portée d'attaque
    WeaponTier,      // palier de l'arme : 1 fer, 2 acier, 3 astral (visuel ; les dégâts sont dans AttackDamage)
    AstralDot,       // dégâts astraux dans le temps : valeur = dégâts par seconde (cumulable avec la brûlure)
    Heal,            // soin immédiat (objet consommable)
    Growth,          // le lutin grandit de valeur (0.15 = 15 %), hitbox comprise
    WeightGain,      // multiplie le poids des objets suivants : -0.15 = 15 % plus léger
    EnemyAttackSlow, // ralentit les attaques de tous les ennemis : 0.15 = 15 % plus lentes
    Armor,           // points d'armure (1 par pièce)
    BombOnDodge,     // bombe lâchée à chaque esquive : valeur = dégâts
    Orbital,         // joyau qui tourne autour du lutin : valeur = dégâts au contact
    CompanionPig,    // cochon : fait renaître le lutin une fois
    CompanionOwl,    // hibou : neutralise les projectiles proches de temps en temps
    FrostSlow,       // ralentit les ennemis touchés : valeur = ralentissement (0.2 = 20 %), cumulable
    ArmGrowth        // le bras d'attaque grossit : valeur = facteur de taille en plus (0.8 = +80 %)
}
