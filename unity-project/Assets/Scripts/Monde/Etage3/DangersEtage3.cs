using System.Collections.Generic;
using UnityEngine;

// Outils communs aux mécaniques de l'étage 3 (arcs des bobines, jets de vapeur, wagonnet) : ces dangers touchent
// TOUT LE MONDE, lutins comme ennemis (les lutins électriques ne craignent pas les arcs).
public static class DangersEtage3
{
    public static readonly Color CouleurArc = new Color(0.45f, 0.85f, 1f);
    public static readonly Color CouleurVapeur = new Color(0.9f, 0.95f, 1f);

    // Blesse une fois chaque lutin et chaque ennemi dont la position (au sol) vérifie « dedans ».
    // dejaTouches : ceux déjà blessés par ce même coup (un arc, un passage du wagonnet) ne le sont pas deux fois.
    public static void Blesser(System.Func<Vector3, bool> dedans, float degats, Vector3 origine, Color couleur,
                               HashSet<Object> dejaTouches = null, bool epargnerElectriques = false)
    {
        var m = LutinsManager.Instance;
        if (m != null)
            foreach (var p in m.Players)
            {
                if (p == null || p.IsDead || !dedans(p.transform.position)) continue;
                if (dejaTouches != null && !dejaTouches.Add(p)) continue;
                p.TakeDamage(degats, origine);
            }
        foreach (var e in new List<Ennemi>(Ennemi.Tous))
        {
            if (e == null || e.EstMort || !dedans(e.transform.position)) continue;
            if (epargnerElectriques && e is LutinElectrique) continue;
            if (dejaTouches != null && !dejaTouches.Add(e)) continue;
            e.TakeHit(degats, null, couleur);
        }
    }

    // Distance au sol d'un point au segment [a, b].
    public static float DistanceSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        p.y = a.y = b.y = 0f;
        var ab = b - a;
        float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector3.Distance(p, a + ab * t);
    }

    static Material materiauLigne;

    // Ligne lumineuse (arcs) : matériau additif simple, toujours présent dans le build.
    public static LineRenderer Ligne(Transform parent, string nom, Color couleur, float largeur)
    {
        if (materiauLigne == null) materiauLigne = new Material(Shader.Find("Sprites/Default")) { name = "Arc (ligne)" };
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        var l = go.AddComponent<LineRenderer>();
        l.sharedMaterial = materiauLigne;
        l.useWorldSpace = true;
        l.startColor = l.endColor = couleur;
        l.startWidth = l.endWidth = largeur;
        l.numCapVertices = 2;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        l.receiveShadows = false;
        l.enabled = false;
        return l;
    }

    // Zigzag d'un arc électrique de a à b (n points), qui change à chaque appel.
    public static void Zigzag(LineRenderer l, Vector3 a, Vector3 b, int n, float ecart)
    {
        l.positionCount = n;
        var perp = Vector3.Cross(b - a, Vector3.up).normalized;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            var p = Vector3.Lerp(a, b, t);
            if (i > 0 && i < n - 1) p += perp * Random.Range(-ecart, ecart) + Vector3.up * Random.Range(-ecart, ecart) * 0.6f;
            l.SetPosition(i, p);
        }
    }

    // Petit nuage de particules (vapeur, poussière) : matériau « Volute » des champignons de l'étage 2.
    public static ParticleSystem Vapeur(Transform parent, Vector3 positionLocale, Color couleur, float vitesse, float taille, float duree, float rayon)
    {
        var go = new GameObject("Vapeur");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = positionLocale;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(duree * 0.7f, duree);
        main.startSpeed = new ParticleSystem.MinMaxCurve(vitesse * 0.7f, vitesse);
        main.startSize = new ParticleSystem.MinMaxCurve(taille * 0.6f, taille);
        main.startColor = couleur;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 10f;
        sh.radius = rayon;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Resources.Load<Material>("Effets/Volute");
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }
}
