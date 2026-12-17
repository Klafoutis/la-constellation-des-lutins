using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Salle des bobines (étage 3), sur l'enfant « Mecanique » de la salle (pas sur sa racine : le décor resterait hors du
// regroupement statique). Pendant le combat, à intervalle régulier, des arcs jaillissent entre les bobines voisines :
// d'abord un grésillement fin (préavis), puis l'arc, qui blesse tout le monde sur son trajet, lutins comme ennemis
// (sauf les lutins électriques, qui s'y rechargent). Une bobine cassée (BobineGnome) ne fait plus d'arcs.
public class BobinesArcs : MonoBehaviour
{
    [SerializeField] float intervalle = 4.5f;
    [SerializeField] float preavis = 1.1f;
    [SerializeField] float dureeArc = 0.6f;
    [SerializeField] float degats = 14f;
    [SerializeField] float largeur = 0.7f;      // demi-largeur du trajet dangereux
    [SerializeField] float distanceMax = 9f;     // au-delà, deux bobines ne se relient pas
    [SerializeField] float hauteurArc = 1.4f;

    readonly List<BobineGnome> bobines = new List<BobineGnome>();
    readonly List<LineRenderer> lignes = new List<LineRenderer>();
    Salle salle;

    void Start()
    {
        var racine = transform.parent != null ? transform.parent : transform;
        racine.GetComponentsInChildren(bobines);
        salle = racine.GetComponent<Salle>();
        StartCoroutine(Boucle());
    }

    List<(BobineGnome, BobineGnome)> Paires()
    {
        var l = new List<(BobineGnome, BobineGnome)>();
        for (int i = 0; i < bobines.Count; i++)
            for (int k = i + 1; k < bobines.Count; k++)
            {
                var a = bobines[i]; var b = bobines[k];
                if (a == null || b == null || a.Cassee || b.Cassee) continue;
                if (Vector3.Distance(a.transform.position, b.transform.position) <= distanceMax) l.Add((a, b));
            }
        return l;
    }

    LineRenderer Ligne(int i)
    {
        while (lignes.Count <= i) lignes.Add(DangersEtage3.Ligne(transform, "Arc", DangersEtage3.CouleurArc, 0.1f));
        return lignes[i];
    }

    IEnumerator Boucle()
    {
        yield return new WaitForSeconds(Random.Range(0.5f, intervalle));
        while (true)
        {
            // Seulement pendant le combat (pas d'arcs dans une salle vide ou nettoyée).
            if (salle != null && !salle.CombatEnCours) { yield return new WaitForSeconds(0.5f); continue; }
            var paires = Paires();
            if (paires.Count == 0) yield break;
            // Préavis : fins filaments bleus qui grésillent.
            for (float t = 0f; t < preavis; t += Time.deltaTime)
            {
                for (int i = 0; i < paires.Count; i++)
                {
                    var l = Ligne(i);
                    l.enabled = Random.value < 0.6f;
                    l.startWidth = l.endWidth = 0.025f;
                    DangersEtage3.Zigzag(l, Haut(paires[i].Item1), Haut(paires[i].Item2), 9, 0.15f);
                }
                yield return null;
            }
            // L'arc : gros éclair qui blesse.
            var touches = new HashSet<Object>();
            for (float t = 0f; t < dureeArc; t += Time.deltaTime)
            {
                for (int i = 0; i < paires.Count; i++)
                {
                    var (a, b) = paires[i];
                    if (a == null || b == null) continue;
                    var l = Ligne(i);
                    l.enabled = true;
                    l.startWidth = l.endWidth = 0.14f;
                    var pa = Haut(a); var pb = Haut(b);
                    DangersEtage3.Zigzag(l, pa, pb, 12, 0.35f);
                    DangersEtage3.Blesser(p => DangersEtage3.DistanceSegment(p, pa, pb) < largeur, degats, (pa + pb) * 0.5f,
                        DangersEtage3.CouleurArc, touches, true);
                }
                yield return null;
            }
            foreach (var l in lignes) l.enabled = false;
            yield return new WaitForSeconds(Mathf.Max(0.5f, intervalle - preavis - dureeArc));
        }
    }

    Vector3 Haut(BobineGnome b) => b.transform.position + Vector3.up * hauteurArc;
}
