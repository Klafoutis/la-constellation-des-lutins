using System.Collections;
using UnityEngine;

// Statue dormante de l'étage 1 : simple décor couvert de mousse, qui ne bouge jamais et ne compte pas
// dans le combat de la salle. Elle est destructible : les coups du lutin lui retirent des points de vie.
// (Les statues gardiennes, elles, sont les vrais ennemis : elles s'éveillent toutes à l'entrée.)
public class StatueDormante : MonoBehaviour, IDamageable
{
    [SerializeField] float vieMax = 30f;

    float vie;
    bool detruite;
    Vector3 tailleBase;

    void Awake()
    {
        vie = vieMax;
        tailleBase = transform.localScale;
    }

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (detruite || damage <= 0f) return;
        vie -= damage;
        NombreDeDegats.Afficher(transform.position + Vector3.up * 1.6f, damage, NombreDeDegats.CouleurCoup);
        if (vie <= 0f)
        {
            detruite = true;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            StartCoroutine(Effondrer());
        }
        else StartCoroutine(Secousse());
    }

    IEnumerator Secousse()
    {
        for (float t = 0f; t < 0.12f; t += Time.deltaTime)
        {
            transform.localScale = tailleBase * (1f + 0.06f * Mathf.Sin(t / 0.12f * Mathf.PI));
            yield return null;
        }
        if (!detruite) transform.localScale = tailleBase;
    }

    // La statue éclate en morceaux de pierre et de mousse (BrisurePierre), puis l'objet disparaît.
    IEnumerator Effondrer()
    {
        BrisurePierre.Briser(gameObject, 0.3f, 0.8f);
        yield return null;
        Destroy(gameObject);
    }
}
