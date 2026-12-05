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

    // Provisoire : la statue s'écrase et s'enfonce, puis disparaît.
    IEnumerator Effondrer()
    {
        Vector3 depart = transform.position;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            float k = t / 0.5f;
            transform.localScale = new Vector3(tailleBase.x * (1f + 0.3f * k), tailleBase.y * (1f - 0.9f * k), tailleBase.z * (1f + 0.3f * k));
            transform.position = depart + Vector3.down * 0.2f * k;
            yield return null;
        }
        Destroy(gameObject);
    }
}
