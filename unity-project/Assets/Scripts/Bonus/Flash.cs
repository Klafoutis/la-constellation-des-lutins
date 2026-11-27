using UnityEngine;

// Petite sphère qui grossit et s'efface : explosion, battement d'ailes, disparition du cochon.
public class Flash : MonoBehaviour
{
    float age, duree = 0.2f, taille;
    Material mat;

    public static void Creer(Vector3 position, float taille, Color couleur)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Flash";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position;
        var f = go.AddComponent<Flash>();
        f.taille = taille;
        var rend = go.GetComponent<Renderer>();
        f.mat = rend.material;
        f.mat.color = couleur;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.localScale = Vector3.one * (taille * 0.3f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / duree);
        transform.localScale = Vector3.one * Mathf.Lerp(taille * 0.3f, taille, t);
        if (age >= duree) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (mat != null) Destroy(mat);
    }
}
