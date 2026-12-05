using System.Collections.Generic;
using UnityEngine;

// Ennemis d'une salle qui arrivent par vagues (étage 1 : la salle des feux, les flammes sortent des grilles).
// Chaque vague est un enfant ; seule la première est active au départ. Quand tous les ennemis d'une vague
// sont morts, la suivante apparaît. La salle les compte tous (Salle prend aussi les ennemis inactifs)
// et les réveille tous au début du combat : une vague qui apparaît attaque tout de suite.
public class VaguesEnnemis : MonoBehaviour
{
    [SerializeField] Transform[] vagues = new Transform[0];

    int courante;
    int vivants;

    public void Definir(Transform[] vagues) => this.vagues = vagues;

    void Awake()
    {
        for (int i = 0; i < vagues.Length; i++)
        {
            if (vagues[i] == null) continue;
            vagues[i].gameObject.SetActive(i == 0);
            foreach (var e in vagues[i].GetComponentsInChildren<Ennemi>(true))
            {
                int vague = i;
                e.Mort += _ => Mort(vague);
            }
        }
        courante = 0;
        vivants = Compter(0);
    }

    int Compter(int i) => i < vagues.Length && vagues[i] != null ? vagues[i].GetComponentsInChildren<Ennemi>(true).Length : 0;

    void Mort(int vague)
    {
        if (vague != courante) return;
        vivants--;
        while (vivants <= 0 && courante + 1 < vagues.Length)
        {
            courante++;
            if (vagues[courante] == null) continue;
            vagues[courante].gameObject.SetActive(true);
            vivants = Compter(courante);
            var pos = vagues[courante].position;
            Annonce.Afficher(pos + Vector3.up * 2f, "Les flammes ressurgissent !", new Color(1f, 0.6f, 0.2f));
        }
    }
}
