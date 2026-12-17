using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Voie des wagonnets (étage 3), sur l'enfant « Mecanique » de la salle. De temps en temps, une cloche sonne
// (« DING DING » au-dessus de l'entrée de la voie) puis un wagonnet chargé de charbon traverse la salle à toute
// vitesse sur ses rails : il blesse et bouscule tout le monde sur son passage, lutins comme ennemis.
public class VoieWagonnet : MonoBehaviour
{
    [Tooltip("Début et fin de la voie, dans le repère de la salle (parent) ; le wagonnet apparaît et disparaît aux bouts")]
    [SerializeField] Vector3 debut, fin;
    [SerializeField] GameObject wagonnet;
    [SerializeField] float intervalle = 7f;
    [SerializeField] float preavis = 1.5f;
    [SerializeField] float vitesse = 11f;
    [SerializeField] float degats = 16f;
    [SerializeField] float demiLargeur = 0.9f;

    Salle salle;
    Transform racine;

    public void Definir(Vector3 a, Vector3 b, GameObject prefabWagonnet)
    {
        debut = a; fin = b; wagonnet = prefabWagonnet;
    }

    void Start()
    {
        racine = transform.parent != null ? transform.parent : transform;
        salle = racine.GetComponent<Salle>();
        if (wagonnet != null) StartCoroutine(Boucle());
    }

    IEnumerator Boucle()
    {
        yield return new WaitForSeconds(Random.Range(2f, intervalle));
        bool sens = false;
        while (true)
        {
            if (salle != null && !salle.CombatEnCours) { yield return new WaitForSeconds(0.5f); continue; }
            sens = !sens;
            var a = racine.TransformPoint(sens ? debut : fin);
            var b = racine.TransformPoint(sens ? fin : debut);
            Annonce.Afficher(a + Vector3.up * 2.2f, "DING DING !", new Color(1f, 0.85f, 0.35f));
            yield return new WaitForSeconds(preavis * 0.5f);
            Annonce.Afficher(Vector3.Lerp(a, b, 0.15f) + Vector3.up * 2.2f, "DING !", new Color(1f, 0.85f, 0.35f));
            yield return new WaitForSeconds(preavis * 0.5f);

            var w = Instantiate(wagonnet, a, Quaternion.LookRotation(b - a) * Quaternion.Euler(0f, 90f, 0f), transform);
            foreach (var col in w.GetComponentsInChildren<Collider>()) Destroy(col);
            var touches = new HashSet<Object>();
            float longueur = Vector3.Distance(a, b);
            for (float d = 0f; d < longueur; d += vitesse * Time.deltaTime)
            {
                var p = Vector3.Lerp(a, b, d / longueur);
                w.transform.position = p;
                var dir = (b - a).normalized;
                DangersEtage3.Blesser(q =>
                {
                    var v = q - p; v.y = 0f;
                    return Mathf.Abs(Vector3.Dot(v, dir)) < 0.9f && Vector3.Cross(dir, v).magnitude < demiLargeur;
                }, degats, p - dir, new Color(1f, 0.6f, 0.3f), touches);
                yield return null;
            }
            Destroy(w);
            yield return new WaitForSeconds(intervalle);
        }
    }
}
