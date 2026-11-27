using System.Collections.Generic;
using UnityEngine;

// Joyau orbital : tourne autour du lutin, détruit les projectiles et blesse les ennemis qu'il touche.
public class JoyauOrbital : MonoBehaviour
{
    PlayerStats porteur;
    int index, total = 1;
    float degats;
    ReglagesBonus R;
    readonly Dictionary<Ennemi, float> prochainCoup = new Dictionary<Ennemi, float>();
    static readonly Collider[] touches = new Collider[16];
    Renderer[] rendus;

    public void Initialiser(PlayerStats p, float degatsContact)
    {
        porteur = p;
        degats = degatsContact;
        R = ReglagesBonus.Charger();
        foreach (var c in GetComponentsInChildren<Collider>()) Destroy(c);
        rendus = GetComponentsInChildren<Renderer>();
    }

    public void Placer(int i, int n, float degatsContact)
    {
        index = i;
        total = Mathf.Max(1, n);
        degats = degatsContact;
    }

    void LateUpdate()
    {
        if (porteur == null) { Destroy(gameObject); return; }
        bool visible = !porteur.IsDead;
        foreach (var r in rendus) if (r != null) r.enabled = visible;
        if (!visible) return;

        float echelle = porteur.transform.lossyScale.x;
        float angle = Time.time * R.vitesseOrbite + 360f * index / total;
        Vector3 centre = porteur.transform.position + Vector3.up * (0.7f * echelle);
        transform.position = centre + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * (R.rayonOrbite * echelle);
        transform.Rotate(0f, 360f * Time.deltaTime, 0f, Space.Self);

        // Projectiles touchés : détruits.
        float r2 = (R.rayonJoyau + 0.25f) * (R.rayonJoyau + 0.25f);
        var projectiles = Projectile.Actifs;
        for (int i = projectiles.Count - 1; i >= 0; i--)
            if (projectiles[i] != null && (projectiles[i].transform.position - transform.position).sqrMagnitude < r2)
                projectiles[i].Neutraliser();

        // Ennemis touchés : blessés, au plus une fois toutes les « rechargeJoyau » secondes chacun.
        int n = Physics.OverlapSphereNonAlloc(transform.position, R.rayonJoyau, touches, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var e = touches[i].GetComponentInParent<Ennemi>();
            if (e == null || e.EstMort) continue;
            if (prochainCoup.TryGetValue(e, out float t) && Time.time < t) continue;
            prochainCoup[e] = Time.time + R.rechargeJoyau;
            e.TakeHit(degats, porteur, NombreDeDegats.CouleurBombe);
        }
    }
}
