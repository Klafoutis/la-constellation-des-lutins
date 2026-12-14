using System;
using UnityEngine;

// Flamme crachée vers le ciel par le dragon de pierre : elle monte, retombe en cloche sur un point du sol
// (marqué par un disque qui grandit pendant la chute), blesse les lutins autour du point d'impact, puis fait
// jaillir un élémentaire de feu (rappel du boss).
public class FlammeTombante : MonoBehaviour
{
    Vector3 depart, arrivee;
    float duree, t, degats, rayon;
    Action<Vector3> quandImpact;
    Transform disque;
    Renderer renduDisque;

    public static void Lancer(Vector3 depart, Vector3 arrivee, float duree, float degats, float rayon, Material feu, Action<Vector3> quandImpact)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Flamme tombante";
        Destroy(go.GetComponent<Collider>());
        var r = go.GetComponent<Renderer>();
        if (feu != null) r.sharedMaterial = feu;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.localScale = new Vector3(0.9f, 1.3f, 0.9f);
        var l = new GameObject("Lueur").AddComponent<Light>();
        l.transform.SetParent(go.transform, false);
        l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 6f; l.intensity = 2.5f;
        var f = go.AddComponent<FlammeTombante>();
        f.depart = depart; f.arrivee = arrivee; f.duree = Mathf.Max(0.3f, duree);
        f.degats = degats; f.rayon = rayon; f.quandImpact = quandImpact;
        go.transform.position = depart;

        var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        d.name = "Chute de flamme";
        Destroy(d.GetComponent<Collider>());
        d.transform.position = arrivee + Vector3.up * 0.04f;
        d.transform.localScale = Vector3.zero;
        f.renduDisque = d.GetComponent<Renderer>();
        f.renduDisque.material = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3001, color = new Color(0.9f, 0.3f, 0.08f, 0.3f) };
        f.renduDisque.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        f.disque = d.transform;
        d.AddComponent<AnnonceSurOr>();
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / duree);
        float haut = Mathf.Max(depart.y, arrivee.y) + 7f;
        // Montée raide puis chute : cloche de Bézier quadratique (sommet au-dessus du milieu).
        Vector3 c = new Vector3((depart.x + arrivee.x) * 0.5f, haut * 1.6f - (depart.y + arrivee.y) * 0.3f, (depart.z + arrivee.z) * 0.5f);
        transform.position = (1 - k) * (1 - k) * depart + 2f * (1 - k) * k * c + k * k * arrivee;
        float r = rayon * 2f * Mathf.Lerp(0.3f, 1f, k * k);
        disque.localScale = new Vector3(r, 0.01f, r);
        renduDisque.material.color = new Color(0.9f, 0.3f, 0.08f, Mathf.Lerp(0.2f, 0.6f, k));
        if (k < 1f) return;

        var m = LutinsManager.Instance;
        if (m != null)
            foreach (var p in m.Players)
            {
                if (p == null || p.IsDead || p.IsInvincible) continue;
                Vector3 d = p.transform.position - arrivee;
                if (Mathf.Abs(d.y) > 1.5f) continue;
                d.y = 0f;
                if (d.magnitude <= rayon + 0.35f) p.TakeDamage(degats, arrivee);
            }
        EclatImpact.Creer(arrivee, rayon, new Color(1f, 0.55f, 0.15f));
        FumeeEteinte.Creer(arrivee + Vector3.up * 0.4f, 1.2f, 0f);
        LutinCamera.Shake(0.2f);
        quandImpact?.Invoke(arrivee);
        Destroy(disque.gameObject);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (disque != null) Destroy(disque.gameObject);
    }
}
