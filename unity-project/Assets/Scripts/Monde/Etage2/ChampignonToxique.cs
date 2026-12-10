using UnityEngine;

// Champignonnière (étage 2) : une touffe de champignons frappée libère un nuage toxique. Les lutins qui sont
// DEDANS perdent des PV (toutes les 0,5 s, chiffres verts) ; dès qu'ils en sortent, plus rien : pas de poison
// qui dure. Les champignons ne cassent pas ; ils peuvent relâcher un nuage après un temps de recharge.
// On marche à travers les touffes : leurs collisions ne servent qu'à être frappées (déclencheurs).
public class ChampignonToxique : MonoBehaviour, IDamageable
{
    const float Intervalle = 0.5f;

    [SerializeField] float rayon = 2.2f;
    [SerializeField] float duree = 4f;
    [SerializeField] float degatsParSeconde = 3f;
    [SerializeField] float recharge = 6f;
    [SerializeField] Color couleur = new Color(0.45f, 0.85f, 0.55f, 0.55f);

    float pret;

    void Awake()
    {
        foreach (var c in GetComponentsInChildren<Collider>()) c.isTrigger = true;
    }

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (damage <= 0f || Time.time < pret) return;
        pret = Time.time + duree + recharge;
        var nuage = new GameObject("Nuage toxique").AddComponent<NuageToxique>();
        nuage.transform.position = transform.position + Vector3.up * 0.3f;
        nuage.Lancer(rayon, duree, degatsParSeconde, couleur);
    }

    class NuageToxique : MonoBehaviour
    {
        float rayon, fin, parSeconde, prochain;
        ParticleSystem ps;

        public void Lancer(float r, float d, float dps, Color c)
        {
            rayon = r;
            fin = Time.time + d;
            parSeconde = dps;
            prochain = Time.time + Intervalle;
            ps = Particules(r, d, c);
            Destroy(gameObject, d + 2f);
        }

        void Update()
        {
            if (Time.time >= fin)
            {
                if (ps != null && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }
            if (Time.time < prochain) return;
            prochain += Intervalle;
            var m = LutinsManager.Instance;
            if (m == null) return;
            foreach (var p in m.Players)
            {
                if (p == null || p.IsDead) continue;
                var d = p.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > rayon) continue;
                float avant = p.Health;
                p.LoseHealth(parSeconde * Intervalle, true);
                float perdu = avant - p.Health;
                if (perdu > 0f) NombreDeDegats.Afficher(p.transform.position + Vector3.up * 1.6f, perdu, NombreDeDegats.CouleurPoison);
            }
        }

        // Grosses volutes vertes qui tournent lentement au ras du sol, dans le rayon du nuage.
        ParticleSystem Particules(float r, float d, Color c)
        {
            var mat = Resources.Load<Material>("Effets/Volute");
            if (mat == null) return null;
            var go = new GameObject("Volutes");
            go.transform.SetParent(transform, false);
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(r * 0.6f, r * 1.0f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(c, new Color(c.r * 0.7f, c.g, c.b * 1.2f, c.a));
            main.gravityModifier = -0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var em = p.emission;
            em.rateOverTime = 14f;
            var forme = p.shape;
            forme.shapeType = ParticleSystemShapeType.Circle;
            forme.radius = r * 0.7f;
            forme.rotation = new Vector3(90f, 0f, 0f);
            var rot = p.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var col = p.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.Play();
            return p;
        }
    }
}
