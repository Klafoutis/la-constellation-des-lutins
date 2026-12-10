using System.Collections.Generic;
using UnityEngine;

// Bombe de la sacoche : posée à l'endroit où le lutin rapetisse (esquive), explose après un court délai.
// Ne blesse que les ennemis (IDamageable) : jamais l'autre joueur.
public class Bombe : MonoBehaviour
{
    float degats, rayon, minuteur, delai;
    PlayerStats poseur;
    Vector3 tailleBase;
    static readonly Collider[] touches = new Collider[32];

    public static void Poser(GameObject prefab, Vector3 position, float degats, PlayerStats poseur)
    {
        var R = ReglagesBonus.Charger();
        var go = prefab != null ? Instantiate(prefab, position, Quaternion.identity) : FormeProvisoire(position);
        foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c); // ne bloque personne
        var b = go.GetComponent<Bombe>();
        if (b == null) b = go.AddComponent<Bombe>();
        b.degats = degats;
        b.rayon = R.rayonBombe;
        b.delai = b.minuteur = Mathf.Max(0.05f, R.delaiBombe);
        b.poseur = poseur;
        SonsDuJeu.Jouer(Son.BombePose);
    }

    static GameObject FormeProvisoire(Vector3 position)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Bombe";
        go.transform.position = position + Vector3.up * 0.15f;
        go.transform.localScale = Vector3.one * 0.3f;
        go.GetComponent<Renderer>().material.color = new Color(0.12f, 0.12f, 0.15f);
        return go;
    }

    void Start() => tailleBase = transform.localScale;

    void Update()
    {
        minuteur -= Time.deltaTime;
        // Clignote en grossissant de plus en plus vite avant d'exploser.
        float t = 1f - minuteur / delai;
        transform.localScale = tailleBase * (1f + 0.25f * Mathf.Abs(Mathf.Sin(t * t * 25f)));
        if (minuteur <= 0f) Exploser();
    }

    void Exploser()
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position, rayon, touches, ~0, QueryTriggerInteraction.Collide);
        var dejaTouches = new HashSet<IDamageable>();
        for (int i = 0; i < n; i++)
        {
            var cible = touches[i].GetComponentInParent<IDamageable>();
            if (cible == null || !dejaTouches.Add(cible)) continue;
            if (cible is Ennemi e) e.TakeHit(degats, poseur, NombreDeDegats.CouleurBombe);
            else cible.TakeHit(degats, poseur);
        }
        SonsDuJeu.Jouer(Son.Explosion);
        Flash.Creer(transform.position, rayon * 2f, new Color(1f, 0.6f, 0.2f, 0.6f));
        Destroy(gameObject);
    }
}
