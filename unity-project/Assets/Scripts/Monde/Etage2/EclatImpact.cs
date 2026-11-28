using UnityEngine;

// Visuel provisoire d'un impact : une sphère qui grossit et s'aplatit, puis disparaît.
public class EclatImpact : MonoBehaviour
{
    const float Duree = 0.35f;
    float age, rayon;

    public static void Creer(Vector3 position, float rayon, Color couleur)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Eclat";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position + Vector3.up * 0.2f;
        var r = go.GetComponent<Renderer>();
        r.material.color = couleur;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var e = go.AddComponent<EclatImpact>();
        e.rayon = rayon;
        e.Mettre(0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        Mettre(Mathf.Clamp01(age / Duree));
        if (age >= Duree) Destroy(gameObject);
    }

    void Mettre(float k)
    {
        float d = rayon * 2f * Mathf.Lerp(0.3f, 1.1f, k);
        transform.localScale = new Vector3(d, d * Mathf.Lerp(0.6f, 0.05f, k), d);
    }
}
