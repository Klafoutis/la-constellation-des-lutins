using UnityEngine;

// Bobine de la salle des bobines (étage 3) : on la casse en quelques coups. Cassée, elle est remplacée par sa version
// brisée, sa lumière bleue s'éteint et elle ne fait plus d'arcs (BobinesArcs). Pas de chiffre de dégâts : c'est du
// décor, il ne compte pas dans le combat.
public class BobineGnome : MonoBehaviour, IDamageable
{
    [SerializeField] int coups = 3;
    [SerializeField] GameObject cassee;

    public bool Cassee { get; private set; }

    public void Definir(GameObject versionCassee, int nombreDeCoups)
    {
        cassee = versionCassee; coups = nombreDeCoups;
    }

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (Cassee || damage <= 0f) return;
        coups--;
        Annonce.Afficher(transform.position + Vector3.up * 2.2f, coups > 0 ? "bzzt" : "CRAC !", DangersEtage3.CouleurArc);
        if (coups > 0) return;
        Cassee = true;
        if (cassee != null)
        {
            var c = Instantiate(cassee, transform.parent);
            c.transform.localPosition = transform.localPosition;
            c.transform.localRotation = transform.localRotation;
            c.transform.localScale = transform.localScale;
        }
        // L'objet reste (BobinesArcs le voit cassé) mais n'est plus dessiné ni solide.
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
        foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
    }
}
