using System.Collections;
using UnityEngine;

// Décor de l'étage 2 cassé d'un seul coup (pas de chiffre de dégâts, ne compte pas dans le combat) :
// - avec un remplacement : le modèle est échangé (linge -> linge déchiré, chaudron -> chaudron renversé),
//   plus un objet posé à côté (flaque de bouillon devant le chaudron) ;
// - sinon : il éclate en morceaux comme les statues de l'étage 1 (BrisurePierre, cases de la palette choisies ;
//   les modèles KayKit, qui n'ont pas la palette, prennent « paletteMorceaux ») puis disparaît.
// Les lumières du décor s'éteignent (braises du chaudron renversé).
public class DecorCassable : MonoBehaviour, IDamageable
{
    [Tooltip("Prefab mis à la place (même position) ; vide = le décor éclate et disparaît")]
    [SerializeField] GameObject remplacement;
    [Tooltip("Prefab posé en plus (ex. flaque de bouillon)")]
    [SerializeField] GameObject enPlus;
    [Tooltip("Position de « en plus », dans le repère du décor")]
    [SerializeField] Vector3 decalageEnPlus;
    [Tooltip("Cases de la palette des morceaux (vide = pierre)")]
    [SerializeField] Vector2Int[] casesMorceaux = { new Vector2Int(7, 3) };
    [SerializeField] float forceMorceaux = 0.7f;
    [Tooltip("Palette des morceaux pour un décor qui n'est pas peint avec la palette (packs KayKit)")]
    [SerializeField] Material paletteMorceaux;

    [Tooltip("Petit obstacle : un lutin qui marche dessus le casse (rayon autour du centre, 0 = seulement aux coups)")]
    [SerializeField] float rayonPassage;

    bool casse;
    float prochainTest;

    // Petit obstacle (tonneau, tabouret…) : il casse quand un lutin passe dessus, pour ne pas gêner le jeu.
    public void CasserAuPassage(float rayon) => rayonPassage = rayon;

    void Update()
    {
        if (casse || rayonPassage <= 0f || Time.time < prochainTest) return;
        prochainTest = Time.time + 0.1f;
        var m = LutinsManager.Instance;
        if (m == null) return;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            var d = p.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < rayonPassage * rayonPassage) { TakeHit(1f, p); return; }
        }
    }

    public void Definir(GameObject remplacement, GameObject enPlus, Vector3 decalage, Vector2Int[] cases, Material palette = null)
    {
        this.remplacement = remplacement;
        this.enPlus = enPlus;
        decalageEnPlus = decalage;
        if (cases != null) casesMorceaux = cases;
        paletteMorceaux = palette;
    }

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (casse || damage <= 0f) return;
        casse = true;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;

        if (remplacement != null)
        {
            Instantiate(remplacement, transform.position, transform.rotation, transform.parent);
            if (enPlus != null)
                Instantiate(enPlus, transform.TransformPoint(decalageEnPlus), transform.rotation, transform.parent);
            BrisurePierre.Briser(gameObject, casesMorceaux, forceMorceaux * 0.5f, paletteMorceaux);
            Destroy(gameObject);
            return;
        }
        StartCoroutine(Eclater());
    }

    IEnumerator Eclater()
    {
        BrisurePierre.Briser(gameObject, casesMorceaux, forceMorceaux, paletteMorceaux);
        yield return null;
        Destroy(gameObject);
    }
}
