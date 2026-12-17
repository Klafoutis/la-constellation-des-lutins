using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chaufferie (étage 3), sur l'enfant « Mecanique » de la salle. Pendant le combat, par vagues, une partie des
// bouches de vapeur du sol (objets nommés « Bouche_Vapeur ») sifflent d'abord (petit filet de vapeur + « Pfffiii »),
// puis crachent un grand jet qui blesse tout le monde au-dessus, lutins comme ennemis.
public class JetsVapeur : MonoBehaviour
{
    [SerializeField] float intervalle = 4f;
    [SerializeField] float preavis = 1.2f;
    [SerializeField] float dureeJet = 1.1f;
    [SerializeField] float degats = 12f;
    [SerializeField] float rayon = 0.9f;
    [Range(0f, 1f)] [SerializeField] float proportion = 0.5f;

    class Bouche { public Transform t; public ParticleSystem filet, jet; }

    readonly List<Bouche> bouches = new List<Bouche>();
    Salle salle;

    void Start()
    {
        var racine = transform.parent != null ? transform.parent : transform;
        salle = racine.GetComponent<Salle>();
        foreach (var t in racine.GetComponentsInChildren<Transform>())
        {
            if (t.name != "Bouche_Vapeur") continue; // la racine du prefab, pas son modèle
            var b = new Bouche { t = t };
            b.filet = DangersEtage3.Vapeur(transform, transform.InverseTransformPoint(t.position + Vector3.up * 0.1f), new Color(1f, 1f, 1f, 0.5f), 1.2f, 0.35f, 0.6f, 0.15f);
            var e1 = b.filet.emission; e1.rateOverTime = 14f;
            b.jet = DangersEtage3.Vapeur(transform, transform.InverseTransformPoint(t.position + Vector3.up * 0.1f), new Color(1f, 1f, 1f, 0.85f), 6f, 1.1f, 0.6f, 0.35f);
            var e2 = b.jet.emission; e2.rateOverTime = 60f;
            bouches.Add(b);
        }
        if (bouches.Count > 0) StartCoroutine(Boucle());
    }

    IEnumerator Boucle()
    {
        yield return new WaitForSeconds(Random.Range(1f, intervalle));
        while (true)
        {
            if (salle != null && !salle.CombatEnCours) { yield return new WaitForSeconds(0.5f); continue; }
            var vague = new List<Bouche>();
            foreach (var b in bouches) if (Random.value < proportion) vague.Add(b);
            if (vague.Count == 0) vague.Add(bouches[Random.Range(0, bouches.Count)]);
            foreach (var b in vague)
            {
                b.filet.Play();
                Annonce.Afficher(b.t.position + Vector3.up * 1.2f, "pfffiii", new Color(0.9f, 0.95f, 1f));
            }
            yield return new WaitForSeconds(preavis);
            var touches = new HashSet<Object>();
            foreach (var b in vague) { b.filet.Stop(); b.jet.Play(); }
            for (float t = 0f; t < dureeJet; t += Time.deltaTime)
            {
                foreach (var b in vague)
                {
                    var c = b.t.position;
                    DangersEtage3.Blesser(p => { var d = p - c; d.y = 0f; return d.magnitude < rayon; }, degats, c,
                        DangersEtage3.CouleurVapeur, touches);
                }
                yield return null;
            }
            foreach (var b in vague) b.jet.Stop();
            yield return new WaitForSeconds(Mathf.Max(0.5f, intervalle - preavis - dureeJet));
        }
    }
}
