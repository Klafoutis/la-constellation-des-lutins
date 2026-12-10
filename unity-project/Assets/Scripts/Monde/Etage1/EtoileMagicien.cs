using UnityEngine;

// L'étoile volée du magicien : elle flotte au-dessus de sa main gauche comme un sort prêt à partir, tourne
// lentement, monte et descend, et palpite (il y puise son énergie pendant le combat).
public class EtoileMagicien : MonoBehaviour
{
    public Transform main;
    public float hauteur = 0.2f, taille = 1f;
    Light lueur;
    Vector3 echelle;

    void Awake()
    {
        echelle = transform.localScale;
        lueur = new GameObject("Lueur").AddComponent<Light>();
        lueur.transform.SetParent(transform, false);
        lueur.type = LightType.Point;
        lueur.color = new Color(1f, 0.85f, 0.5f);
        lueur.range = 4f;
        lueur.intensity = 1.6f;
        lueur.shadows = LightShadows.None;
    }

    void LateUpdate()
    {
        if (main == null) return;
        float t = Time.time;
        transform.position = main.position + Vector3.up * (hauteur + Mathf.Sin(t * 2.4f) * 0.025f);
        transform.rotation = Quaternion.Euler(0f, t * 70f, Mathf.Sin(t * 1.3f) * 12f);
        float p = 1f + Mathf.Sin(t * 5f) * 0.06f;
        transform.localScale = echelle * taille * p;
        if (lueur != null) lueur.intensity = 1.4f + Mathf.Sin(t * 5f) * 0.3f;
    }
}
