using UnityEngine;

// Petite flamme de la traînée de l'élémentaire de feu : elle monte un peu, rapetisse puis disparaît.
// Visuel seulement (pas de collider, ne blesse pas).
public class FlammeAuSol : MonoBehaviour
{
    float age, duree, taille;
    bool modele; // petite copie de la flamme de l'élémentaire (et non une sphère)

    // maillage : la flamme de l'élémentaire (même matériau de feu) ; sinon une sphère.
    public static void Creer(Vector3 position, float taille, Material materiau, float duree, Mesh maillage = null)
    {
        GameObject go;
        if (maillage != null)
        {
            go = new GameObject("Flamme au sol");
            go.AddComponent<MeshFilter>().sharedMesh = maillage;
            go.AddComponent<MeshRenderer>();
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
        }
        go.name = "Flamme au sol";
        go.transform.position = position + new Vector3(Random.Range(-0.08f, 0.08f), 0.05f, Random.Range(-0.08f, 0.08f));
        var r = go.GetComponent<Renderer>();
        if (materiau != null) r.sharedMaterial = materiau;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        var f = go.AddComponent<FlammeAuSol>();
        f.modele = maillage != null;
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
        // Flamme : elle s'affaisse (la hauteur fond plus vite que la largeur) et ne monte presque pas.
        transform.localScale = modele ? new Vector3(s, s * (1f - k * 0.5f), s) : new Vector3(s, s * 1.6f, s);
        transform.position += Vector3.up * (modele ? 0.05f : 0.3f) * Time.deltaTime;
    }
}
