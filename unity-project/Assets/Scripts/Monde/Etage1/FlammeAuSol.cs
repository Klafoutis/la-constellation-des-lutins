using UnityEngine;

// Petite flamme de la traînée de l'élémentaire de feu : elle monte un peu, rapetisse puis disparaît.
// Visuel seulement (pas de collider, ne blesse pas).
public class FlammeAuSol : MonoBehaviour
{
    float age, duree, taille;

    public static void Creer(Vector3 position, float taille, Material materiau, float duree)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Flamme au sol";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position + new Vector3(Random.Range(-0.08f, 0.08f), 0.05f, Random.Range(-0.08f, 0.08f));
        var r = go.GetComponent<Renderer>();
        if (materiau != null) r.sharedMaterial = materiau;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var f = go.AddComponent<FlammeAuSol>();
        f.taille = taille * Random.Range(0.8f, 1.2f);
        f.duree = Mathf.Max(0.05f, duree);
        f.Mettre(0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        Mettre(Mathf.Clamp01(age / duree));
        if (age >= duree) Destroy(gameObject);
    }

    void Mettre(float k)
    {
        float s = taille * (1f - k);
        transform.localScale = new Vector3(s, s * 1.6f, s);
        transform.position += Vector3.up * 0.3f * Time.deltaTime;
    }
}
