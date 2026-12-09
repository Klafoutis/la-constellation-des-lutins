using UnityEngine;

// Nuage de disparition d'un ennemi vivant (à la Zelda BotW) : un éclair blanc, de grosses bouffées claires
// gris-mauve qui gonflent, tournent et montent en s'effaçant, et des étincelles violettes projetées autour.
// Particules billboard avec le matériau de volute de fumée (Legacy Particles/Alpha Blended, inclus dans le build).
public static class FumeeMort
{
    public static void Creer(Vector3 centre, Material materiau, float taille = 1f)
    {
        if (materiau == null) return;
        var racine = new GameObject("FumeeMort");
        racine.transform.position = centre;

        // Éclair : une grosse bouffée blanche très brève au centre.
        Systeme(racine.transform, materiau, "Eclair", 1, taille,
            vie: new ParticleSystem.MinMaxCurve(0.18f, 0.22f), vitesse: new ParticleSystem.MinMaxCurve(0f),
            tailleDepart: new ParticleSystem.MinMaxCurve(1.6f * taille), rayon: 0.01f,
            couleurs: (new Color(1f, 1f, 1f, 0.9f), new Color(0.95f, 0.9f, 1f, 0.9f)),
            croissance: 1.4f, gravite: 0f, frein: 0f, finCouleur: new Color(0.9f, 0.85f, 1f));

        // Bouffées : claires au départ, plus mauves en fin de vie.
        Systeme(racine.transform, materiau, "Bouffees", 20, taille,
            vie: new ParticleSystem.MinMaxCurve(0.9f, 1.5f), vitesse: new ParticleSystem.MinMaxCurve(0.8f * taille, 2f * taille),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.45f * taille, 0.95f * taille), rayon: 0.3f * taille,
            couleurs: (new Color(0.96f, 0.94f, 1f, 0.95f), new Color(0.8f, 0.76f, 0.88f, 0.95f)),
            croissance: 2.2f, gravite: -0.25f, frein: 0.18f, finCouleur: new Color(0.55f, 0.48f, 0.66f));

        // Étincelles violettes.
        var e = Systeme(racine.transform, materiau, "Etincelles", 16, taille,
            vie: new ParticleSystem.MinMaxCurve(0.4f, 0.75f), vitesse: new ParticleSystem.MinMaxCurve(2.2f * taille, 3.8f * taille),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.07f * taille, 0.14f * taille), rayon: 0.15f * taille,
            couleurs: (new Color(0.9f, 0.6f, 1f, 1f), new Color(1f, 1f, 1f, 1f)),
            croissance: 0.2f, gravite: 0.5f, frein: 0.08f, finCouleur: new Color(0.6f, 0.3f, 0.9f));
        e.GetComponent<ParticleSystemRenderer>().sortingFudge = -10f;   // devant la fumée

        Object.Destroy(racine, 2.2f);
    }

    // Une bouffée de particules (aussi utilisée par ImpactsGobelins).
    public static ParticleSystem Systeme(Transform parent, Material mat, string nom, int nombre, float taille,
        ParticleSystem.MinMaxCurve vie, ParticleSystem.MinMaxCurve vitesse, ParticleSystem.MinMaxCurve tailleDepart, float rayon,
        (Color, Color) couleurs, float croissance, float gravite, float frein, Color finCouleur)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = vie;
        main.startSpeed = vitesse;
        main.startSize = tailleDepart;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(couleurs.Item1, couleurs.Item2);
        main.gravityModifier = gravite;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = nombre;
        main.playOnAwake = false;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)nombre) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = rayon;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);

        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, croissance));

        if (frein > 0f)
        {
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = 0.3f * taille;
            lim.dampen = frein;
        }

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 0.35f), new GradientColorKey(finCouleur, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var bruit = ps.noise;
        bruit.enabled = true;
        bruit.strength = 0.4f * taille;
        bruit.frequency = 0.8f;

        var rd = go.GetComponent<ParticleSystemRenderer>();
        rd.sharedMaterial = mat;
        rd.renderMode = ParticleSystemRenderMode.Billboard;
        rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rd.receiveShadows = false;
        rd.maxParticleSize = 3f;
        ps.Play(true);
        return ps;
    }
}
