using UnityEngine;

// Compagnon qui suit le lutin (cochon, hibou), un peu en retrait.
public class CompagnonSuiveur : MonoBehaviour
{
    [Tooltip("Position voulue par rapport au lutin (x = côté, y = hauteur, z = derrière si négatif)")]
    [SerializeField] protected Vector3 decalage = new Vector3(-0.9f, 0f, -0.9f);
    [Tooltip("Vitesse à laquelle il rattrape le lutin")]
    [SerializeField] float rattrapage = 5f;

    protected PlayerStats maitre;
    protected ReglagesBonus R;

    public virtual void Suivre(PlayerStats p)
    {
        maitre = p;
        R = ReglagesBonus.Charger();
        foreach (var c in GetComponentsInChildren<Collider>()) Destroy(c); // ne bloque personne
        transform.position = Cible();
    }

    protected Vector3 Cible()
    {
        var t = maitre.transform;
        Vector3 d = t.right * decalage.x + t.forward * decalage.z;
        d.y = 0f;
        return t.position + d + Vector3.up * decalage.y;
    }

    protected virtual void Update()
    {
        if (maitre == null) { Destroy(gameObject); return; }
        Vector3 vers = Cible() - transform.position;
        transform.position += vers * Mathf.Clamp01(rattrapage * Time.deltaTime);
        Vector3 plat = new Vector3(vers.x, 0f, vers.z);
        if (plat.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(plat), 8f * Time.deltaTime);
    }
}
