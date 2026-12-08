using System.Collections;
using UnityEngine;

// Statue dormante de l'étage 1 : simple décor couvert de mousse, qui ne bouge jamais et ne compte pas
// dans le combat de la salle. Elle n'a pas de points de vie : le premier coup la brise, sans chiffre de dégâts.
// (Les statues gardiennes, elles, sont les vrais ennemis : elles s'éveillent toutes à l'entrée.)
public class StatueDormante : MonoBehaviour, IDamageable
{
    bool detruite;

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (detruite || damage <= 0f) return;
        detruite = true;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        StartCoroutine(Effondrer());
    }

    // La statue éclate en morceaux de pierre et de mousse (BrisurePierre), puis l'objet disparaît.
    IEnumerator Effondrer()
    {
        BrisurePierre.Briser(gameObject, 0.3f, 0.8f);
        yield return null;
        Destroy(gameObject);
    }
}
