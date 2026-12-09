using UnityEngine;

// Étage 2 — impacts des attaques des gobelins (particules, à la place des sphères provisoires) :
//   Poison  : fiole qui éclate — éclaboussure verte, gouttes, éclats de verre, brume verte qui traîne au sol.
//   Pierre  : pavé qui s'écrase — anneau de poussière qui roule au sol et gravats qui rebondissent.
//   Balayage: les longs bras du gros gobelin raclent le sol — arc de poussière devant lui et cailloux.
//   CoupEpee: étincelles et éclair blanc là où l'épée touche un lutin.
// Volutes : matériau Resources/Effets/Volute (copie de la brume, Legacy Particles/Alpha Blended) ;
// gravats et étincelles : Sprites/Default (couleur des particules, sans texture).
public static class ImpactsGobelins
{
    static Material volute, plein;

    static Material Volute => volute != null ? volute : (volute = Resources.Load<Material>("Effets/Volute"));
    static Material Plein => plein != null ? plein : (plein = new Material(Shader.Find("Sprites/Default")));

    static readonly Color Poison = new Color(0.42f, 0.85f, 0.22f);
    static readonly Color PoisonSombre = new Color(0.2f, 0.5f, 0.12f);
    static readonly Color Poussiere = new Color(0.62f, 0.57f, 0.5f);
    static readonly Color PoussiereSombre = new Color(0.42f, 0.38f, 0.33f);
    static readonly Color Caillou = new Color(0.5f, 0.48f, 0.45f);

    // ---------- Fiole de poison ----------
    public static void Fiole(Vector3 sol, float rayon)
    {
        if (Volute == null) return;
        var racine = Racine("ImpactPoison", sol, 2.6f);
        var t = racine.transform;
        float k = Mathf.Max(0.6f, rayon);

        var e = FumeeMort.Systeme(t, Volute, "Eclaboussure", 16, k,
            vie: new ParticleSystem.MinMaxCurve(0.5f, 0.9f), vitesse: new ParticleSystem.MinMaxCurve(1.6f * k, 3.2f * k),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.3f * k, 0.6f * k), rayon: 0.15f,
            couleurs: (Poison, new Color(0.6f, 0.95f, 0.35f)), croissance: 1.8f, gravite: 0.7f, frein: 0.15f, finCouleur: PoisonSombre);
        Hemisphere(e, 0.1f);
        e.transform.localPosition = Vector3.up * 0.15f;

        var g = FumeeMort.Systeme(t, Plein, "Gouttes", 22, k,
            vie: new ParticleSystem.MinMaxCurve(0.45f, 0.8f), vitesse: new ParticleSystem.MinMaxCurve(3f * k, 5f * k),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.05f * k, 0.1f * k), rayon: 0.1f,
            couleurs: (Poison, new Color(0.7f, 1f, 0.4f)), croissance: 0.5f, gravite: 1.6f, frein: 0f, finCouleur: PoisonSombre);
        Hemisphere(g, 0.1f);
        Etirer(g, 0.06f);

        var v = FumeeMort.Systeme(t, Plein, "Verre", 10, k,
            vie: new ParticleSystem.MinMaxCurve(0.4f, 0.7f), vitesse: new ParticleSystem.MinMaxCurve(2.5f * k, 4f * k),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.04f * k, 0.08f * k), rayon: 0.1f,
            couleurs: (new Color(0.85f, 0.97f, 0.95f), Color.white), croissance: 1f, gravite: 1.4f, frein: 0f, finCouleur: new Color(0.7f, 0.85f, 0.85f));
        Hemisphere(v, 0.1f);

        // Brume qui reste un moment au sol sur toute la zone touchée.
        var b = FumeeMort.Systeme(t, Volute, "Brume", 12, k,
            vie: new ParticleSystem.MinMaxCurve(1.4f, 2.2f), vitesse: new ParticleSystem.MinMaxCurve(0.1f, 0.4f),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.7f * k, 1.2f * k), rayon: rayon * 0.8f,
            couleurs: (new Color(0.45f, 0.8f, 0.3f, 0.55f), new Color(0.35f, 0.65f, 0.22f, 0.55f)), croissance: 1.5f, gravite: -0.04f, frein: 0f,
            finCouleur: PoisonSombre);
        AuSol(b, rayon * 0.8f);
        b.transform.localPosition = Vector3.up * 0.25f;
    }

    // ---------- Pavé ----------
    public static void Pave(Vector3 sol, float rayon)
    {
        if (Volute == null) return;
        var racine = Racine("ImpactPave", sol, 2f);
        var t = racine.transform;
        float k = Mathf.Max(0.7f, rayon);

        var p = FumeeMort.Systeme(t, Volute, "Poussiere", 18, k,
            vie: new ParticleSystem.MinMaxCurve(0.7f, 1.2f), vitesse: new ParticleSystem.MinMaxCurve(2.2f * k, 3.6f * k),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.4f * k, 0.75f * k), rayon: 0.2f,
            couleurs: (Poussiere, new Color(0.7f, 0.65f, 0.58f)), croissance: 2f, gravite: -0.05f, frein: 0.25f, finCouleur: PoussiereSombre);
        AnneauAuSol(p, 0.3f);
        p.transform.localPosition = Vector3.up * 0.2f;

        var n = FumeeMort.Systeme(t, Volute, "Nuage", 6, k,
            vie: new ParticleSystem.MinMaxCurve(0.6f, 0.9f), vitesse: new ParticleSystem.MinMaxCurve(0.6f, 1.2f),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.7f * k, 1f * k), rayon: 0.2f,
            couleurs: (Poussiere, Poussiere), croissance: 1.6f, gravite: -0.1f, frein: 0f, finCouleur: PoussiereSombre);
        Hemisphere(n, 0.2f);

        Gravats(t, 12, k, 3f, 5.5f);
    }

    // ---------- Balayage des longs bras ----------
    public static void Balayage(Vector3 sol, Vector3 avant, float portee, float demiAngle)
    {
        if (Volute == null) return;
        var racine = Racine("ImpactBalayage", sol, 2f);
        racine.transform.rotation = Quaternion.LookRotation(new Vector3(avant.x, 0f, avant.z).normalized, Vector3.up);
        var t = racine.transform;

        var p = FumeeMort.Systeme(t, Volute, "Poussiere", 28, 1f,
            vie: new ParticleSystem.MinMaxCurve(0.6f, 1f), vitesse: new ParticleSystem.MinMaxCurve(1.2f, 2.4f),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.45f, 0.85f), rayon: portee * 0.75f,
            couleurs: (Poussiere, new Color(0.7f, 0.65f, 0.58f)), croissance: 1.8f, gravite: -0.05f, frein: 0.2f, finCouleur: PoussiereSombre);
        var sh = p.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = portee * 0.75f;
        sh.radiusThickness = 0.35f;
        sh.arc = demiAngle * 2f;
        // Le cercle est dans le plan XY de la forme : on le couche au sol, l'arc centré sur l'avant.
        sh.rotation = new Vector3(90f, 0f, 90f - demiAngle);
        p.transform.localPosition = Vector3.up * 0.2f;

        Gravats(t, 10, 1f, 2f, 3.5f, new Vector3(0f, 0f, portee * 0.6f));
    }

    // ---------- Coup d'épée qui touche ----------
    public static void CoupEpee(Vector3 point)
    {
        var racine = Racine("ImpactEpee", point, 0.8f);
        var t = racine.transform;
        FumeeMort.Systeme(t, Plein, "Eclair", 1, 1f,
            vie: new ParticleSystem.MinMaxCurve(0.08f, 0.1f), vitesse: new ParticleSystem.MinMaxCurve(0f),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.55f), rayon: 0.01f,
            couleurs: (new Color(1f, 1f, 0.95f, 0.9f), new Color(1f, 1f, 0.95f, 0.9f)), croissance: 1.5f, gravite: 0f, frein: 0f, finCouleur: Color.white);
        var s = FumeeMort.Systeme(t, Plein, "Etincelles", 12, 1f,
            vie: new ParticleSystem.MinMaxCurve(0.15f, 0.3f), vitesse: new ParticleSystem.MinMaxCurve(4f, 7f),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.04f, 0.07f), rayon: 0.05f,
            couleurs: (new Color(1f, 0.85f, 0.45f), Color.white), croissance: 0.4f, gravite: 0.8f, frein: 0f, finCouleur: new Color(1f, 0.5f, 0.15f));
        Etirer(s, 0.05f);
    }

    // ---------- Outils ----------
    static GameObject Racine(string nom, Vector3 position, float duree)
    {
        var go = new GameObject(nom);
        go.transform.position = position;
        Object.Destroy(go, duree);
        return go;
    }

    // Projection vers le haut (demi-sphère).
    static void Hemisphere(ParticleSystem ps, float rayon)
    {
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Hemisphere;
        sh.radius = rayon;
        sh.rotation = new Vector3(-90f, 0f, 0f);
    }

    // Particules réparties à plat sur un disque au sol, qui s'en écartent.
    static void AuSol(ParticleSystem ps, float rayon)
    {
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = Mathf.Max(0.05f, rayon);
        sh.rotation = new Vector3(90f, 0f, 0f);
    }

    // Anneau qui part du centre et roule au sol vers l'extérieur.
    static void AnneauAuSol(ParticleSystem ps, float rayon)
    {
        AuSol(ps, rayon);
        var sh = ps.shape;
        sh.radiusThickness = 0f;
    }

    // Billboards étirés dans le sens du mouvement (gouttes, étincelles).
    static void Etirer(ParticleSystem ps, float longueur)
    {
        var rd = ps.GetComponent<ParticleSystemRenderer>();
        rd.renderMode = ParticleSystemRenderMode.Stretch;
        rd.velocityScale = longueur;
        rd.lengthScale = 1.5f;
    }

    // Petits cubes de pierre qui sautent, tournent et rebondissent sur le sol.
    static void Gravats(Transform parent, int nombre, float k, float vMin, float vMax, Vector3 decalage = default)
    {
        var g = FumeeMort.Systeme(parent, Plein, "Gravats", nombre, k,
            vie: new ParticleSystem.MinMaxCurve(0.8f, 1.2f), vitesse: new ParticleSystem.MinMaxCurve(vMin, vMax),
            tailleDepart: new ParticleSystem.MinMaxCurve(0.07f * k, 0.16f * k), rayon: 0.15f,
            couleurs: (Caillou, new Color(0.38f, 0.36f, 0.33f)), croissance: 1f, gravite: 2f, frein: 0f, finCouleur: Caillou);
        g.transform.localPosition = decalage + Vector3.up * 0.1f;
        Hemisphere(g, 0.15f);
        var main = g.main;
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var rot = g.rotationOverLifetime;
        rot.separateAxes = true;
        rot.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
        rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
        rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        var bruit = g.noise; bruit.enabled = false;
        var col = g.colorOverLifetime;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var sz = g.sizeOverLifetime; sz.enabled = false;

        // Rebond sur un plan au niveau du sol.
        var plan = new GameObject("Sol").transform;
        plan.SetParent(parent, false);
        var coll = g.collision;
        coll.enabled = true;
        coll.type = ParticleSystemCollisionType.Planes;
        coll.SetPlane(0, plan);
        coll.bounce = 0.35f;
        coll.dampen = 0.4f;
        coll.radiusScale = 0.5f;

        var rd = g.GetComponent<ParticleSystemRenderer>();
        rd.renderMode = ParticleSystemRenderMode.Mesh;
        rd.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        rd.alignment = ParticleSystemRenderSpace.Local;
    }
}
