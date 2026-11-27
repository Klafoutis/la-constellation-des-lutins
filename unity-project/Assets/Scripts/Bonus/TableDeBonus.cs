using UnityEngine;

// Liste des objets bonus qui peuvent tomber (coffres, objets au sol aléatoires).
[CreateAssetMenu(menuName = "Lutins/Table de bonus")]
public class TableDeBonus : ScriptableObject
{
    public ItemData[] objets = new ItemData[0];
}
