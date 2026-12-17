using System.Collections.Generic;
using UnityEngine;

// Dortoir de fortune (étage 3), sur l'enfant « Mecanique » de la salle. Les lutins ennemis dorment couchés sur leurs
// lits de camp (Ennemi.Dort : l'entrée des héros ne les réveille pas), des « z » montent. Quand le combat commence,
// le réveil gnome (ReveilGnome) se met en route : au bout de quelques secondes il sonne et tout le monde se lève.
// Un coup porté à un dormeur les réveille tous tout de suite.
public class DortoirLutins : MonoBehaviour
{
    [Tooltip("Secondes entre l'entrée des héros et la sonnerie")]
    [SerializeField] float delai = 6f;
    [SerializeField] float hauteurCouche = 0.5f;
    [SerializeField] float intervalleZ = 1.4f;

    class Dormeur { public Ennemi e; public Transform visuel; public Vector3 pos; public Quaternion rot; public float prochainZ; }

    readonly List<Dormeur> dormeurs = new List<Dormeur>();
    ReveilGnome reveil;
    Salle salle;
    bool reveilles, enRoute;
    float sonnerie;

    void Start()
    {
        var racine = transform.parent != null ? transform.parent : transform;
        salle = racine.GetComponent<Salle>();
        reveil = racine.GetComponentInChildren<ReveilGnome>();
        foreach (var e in racine.GetComponentsInChildren<Ennemi>(true))
        {
            var d = new Dormeur { e = e, prochainZ = Time.time + Random.Range(0f, intervalleZ) };
            d.visuel = Visuel(e);
            if (d.visuel != null)
            {
                d.pos = d.visuel.localPosition; d.rot = d.visuel.localRotation;
                d.visuel.localRotation = Quaternion.Euler(-90f, 0f, 0f) * d.rot;      // couché sur le dos
                d.visuel.localPosition = d.pos + Vector3.up * hauteurCouche;
            }
            e.Dort = true;
            e.Touche += _ => Reveil();
            e.Mort += _ => Reveil();
            dormeurs.Add(d);
        }
        if (salle != null) salle.Demarree += _ => { enRoute = true; sonnerie = Time.time + delai; if (reveil != null) reveil.Lancer(delai); };
    }

    // Le modèle de l'ennemi : l'enfant « Modele », sinon le premier enfant qui porte des rendus.
    static Transform Visuel(Ennemi e)
    {
        var m = e.transform.Find("Modele");
        if (m != null) return m;
        foreach (Transform c in e.transform) if (c.GetComponentInChildren<Renderer>() != null) return c;
        return null;
    }

    void Update()
    {
        if (reveilles) return;
        if (enRoute && Time.time >= sonnerie) { Annonce.Afficher(transform.position + Vector3.up * 2.5f, "DRIIING !", new Color(1f, 0.85f, 0.35f)); Reveil(); return; }
        foreach (var d in dormeurs)
        {
            if (d.e == null || d.e.EstMort || Time.time < d.prochainZ) continue;
            d.prochainZ = Time.time + intervalleZ;
            Annonce.Afficher(d.e.transform.position + Vector3.up * 1.2f, "z", new Color(0.8f, 0.85f, 1f, 0.8f));
        }
    }

    void Reveil()
    {
        if (reveilles) return;
        reveilles = true;
        if (reveil != null) reveil.Arreter();
        foreach (var d in dormeurs)
        {
            if (d.e == null) continue;
            d.e.Dort = false;
            if (d.visuel != null && !d.e.EstMort) { d.visuel.localRotation = d.rot; d.visuel.localPosition = d.pos; }
            if (!d.e.EstMort) d.e.Reveiller();
        }
    }
}
