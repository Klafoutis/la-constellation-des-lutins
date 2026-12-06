using System.Collections.Generic;
using UnityEngine;

// Brume d'une salle hostile pas encore découverte (étage habillé, BrouillardEtage) : de grandes volutes sombres
// qui dérivent lentement au-dessus du sol. Elle se dissipe quand un lutin entre dans la salle.
public class BrumeSalle : MonoBehaviour
{
    readonly List<ParticleSystem> systemes = new List<ParticleSystem>();
    bool dissipe;
    float duree = 0.2f; // dissipation quasi instantanée quand un lutin entre
    ParticleSystem.Particle[] tampon;

    // Une nappe par rectangle (repère de l'étage « repere »).
    public static BrumeSalle Creer(Transform zone, Transform repere, IEnumerable<RectInt> rects, Material materiau, Color couleur)
    {
        var b = new GameObject("Brume").AddComponent<BrumeSalle>();
        b.transform.SetParent(zone, false);
        foreach (var r in rects)
        {
            var go = new GameObject("Nappe");
            go.transform.SetParent(b.transform, false);
            go.transform.position = repere.TransformPoint(new Vector3(r.center.x, 1.1f, r.center.y));
            go.transform.rotation = repere.rotation;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float aire = r.width * r.height;
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = couleur;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = Mathf.Clamp(Mathf.RoundToInt(aire / 1.1f), 24, 420);
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission;
            em.rateOverTime = main.maxParticles / 10f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(Mathf.Max(1f, r.width - 1f), 2.2f, Mathf.Max(1f, r.height - 1f));
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var bruit = ps.noise;
            bruit.enabled = true;
            bruit.strength = 0.12f;
            bruit.frequency = 0.15f;
            bruit.scrollSpeed = 0.05f;
            var rd = go.GetComponent<ParticleSystemRenderer>();
            rd.sharedMaterial = materiau;
            rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rd.receiveShadows = false;
            rd.renderMode = ParticleSystemRenderMode.Billboard;
            rd.maxParticleSize = 2f;
            ps.Play(true);
            b.systemes.Add(ps);
        }
        return b;
    }

    public void Dissiper()
    {
        if (dissipe) return;
        dissipe = true;
        foreach (var ps in systemes) { var em = ps.emission; em.enabled = false; }
    }

    void Update()
    {
        if (!dissipe) return;
        float k = Time.deltaTime / duree;
        bool reste = false;
        foreach (var ps in systemes)
        {
            if (ps == null) continue;
            int n = ps.particleCount;
            if (tampon == null || tampon.Length < n) tampon = new ParticleSystem.Particle[Mathf.Max(n, 64)];
            n = ps.GetParticles(tampon);
            for (int i = 0; i < n; i++)
            {
                var c = tampon[i].startColor;
                c.a = (byte)Mathf.Max(0, c.a - Mathf.CeilToInt(255f * k));
                tampon[i].startColor = c;
                // La brume s'élève et s'étale en se dissipant.
                tampon[i].velocity += Vector3.up * (0.6f * Time.deltaTime);
                tampon[i].startSize *= 1f + 0.4f * Time.deltaTime;
                if (c.a == 0) tampon[i].remainingLifetime = 0f; else reste = true;
            }
            ps.SetParticles(tampon, n);
        }
        if (!reste) Destroy(gameObject);
    }
}
