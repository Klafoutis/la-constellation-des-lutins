using System;
using UnityEngine;

// Endroits du lutin où un objet porté peut se voir.
// (Ajouter les nouveaux emplacements à la fin : les assets stockent le numéro.)
public enum Emplacement { Dos, CeintureGauche, CeintureDroite, Tete, Epaule, Pieds, Cou, Poignet, Visage }

// Associe chaque objet (ItemData de Dev B) au petit modèle qui se voit sur le lutin.
// Rempli par la créa ou les devs, sans toucher au code ni à ItemData.
// Un objet absent du catalogue est quand même montré, par une forme provisoire.
[CreateAssetMenu(menuName = "Lutins/Catalogue des objets visibles")]
public class CatalogueObjetsVisibles : ScriptableObject
{
    [Serializable]
    public class Entree
    {
        public ItemData objet;
        [Tooltip("Petit modèle low poly affiché sur le lutin (sans collider)")]
        public GameObject modele;
        [Tooltip("Endroit préféré ; si déjà pris, l'objet va sur un autre emplacement libre")]
        public Emplacement emplacement = Emplacement.CeintureGauche;
    }

    public Entree[] entrees = new Entree[0];

    public Entree Trouver(ItemData item)
    {
        if (item == null) return null;
        foreach (var e in entrees)
        {
            if (e == null || e.objet == null) continue;
            // Même asset, ou même identifiant (utile si l'objet a été copié à l'exécution).
            if (e.objet == item || (!string.IsNullOrEmpty(item.id) && e.objet.id == item.id)) return e;
        }
        return null;
    }
}
