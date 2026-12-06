using UnityEngine;

// Petite volute de fumée sombre (flamme éteinte) : monte, grossit et s'efface.
public class FumeeEteinte : MonoBehaviour
{
    static Material materiau;
    float age, duree;
    Vector3 vitesse;
    Material instance;

    public static void Creer(Vector3 position, float taille, float delai)
    {
        if (materiau == null) materiau = new Material(Shader.Find("Sprites/Default"));
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Fumee";
        Destroy(go.GetComponent<Collider>());
        var r = go.GetComponent<Renderer>();
        var f = go.AddComponent<FumeeEteinte>();
        f.instance = new Material(materiau) { color = new Color(0.16f, 0.15f, 0.15f, 0f) };
        r.sharedMaterial = f.instance;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.position = position;
        go.transform.localScale = Vector3.one * taille * 0.4f;
        f.age = -delai;
        f.duree = 0.9f;
        f.vitesse = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.6f, 1f), Random.Range(-0.15f, 0.15f));
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age < 0f) return;
        float k = Mathf.Clamp01(age / duree);
        transform.position += vitesse * Time.deltaTime;
        transform.localScale *= 1f + 1.2f * Time.deltaTime;
        var c = instance.color;
        c.a = 0.75f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f);
        instance.color = c;
        if (k >= 1f) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (instance != null) Destroy(instance);
    }
}
