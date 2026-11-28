using TMPro;
using UnityEngine;

// Chiffre de dégâts qui monte au-dessus d'un ennemi puis disparaît (provisoire, en attendant la créa).
// Couleurs : blanc = coup d'épée, orange = brûlure, violet = astral, bleu = glace, jaune = bombe / joyau,
// vert = poison (sur un lutin, fioles de l'étage 2).
public class NombreDeDegats : MonoBehaviour
{
    public static readonly Color CouleurCoup = Color.white;
    public static readonly Color CouleurFeu = new Color(1f, 0.55f, 0.15f);
    public static readonly Color CouleurAstral = new Color(0.75f, 0.5f, 1f);
    public static readonly Color CouleurGlace = new Color(0.55f, 0.85f, 1f);
    public static readonly Color CouleurBombe = new Color(1f, 0.85f, 0.3f);
    public static readonly Color CouleurPoison = new Color(0.55f, 0.95f, 0.3f);

    // Mettre à faux pour couper tous les chiffres (ex. si la borne rame).
    public static bool Actif = true;

    const float Duree = 0.7f;
    TextMeshPro texte;
    float age;
    Camera cam;

    public static void Afficher(Vector3 position, float valeur, Color couleur)
    {
        if (!Actif || valeur <= 0f) return;
        var go = new GameObject("Degats");
        go.transform.position = position + new Vector3(Random.Range(-0.25f, 0.25f), 0f, Random.Range(-0.1f, 0.1f));
        var t = go.AddComponent<TextMeshPro>();
        t.text = valeur < 1f ? valeur.ToString("0.#") : Mathf.RoundToInt(valeur).ToString();
        t.fontSize = 4f;
        t.color = couleur;
        t.alignment = TextAlignmentOptions.Center;
        t.fontStyle = FontStyles.Bold;
        t.rectTransform.sizeDelta = new Vector2(3f, 1f);
        go.AddComponent<NombreDeDegats>().texte = t;
    }

    void LateUpdate()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * (1.5f * Time.deltaTime);
        if (cam == null) cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
        var c = texte.color;
        c.a = 1f - Mathf.Clamp01(age / Duree);
        texte.color = c;
        if (age >= Duree) Destroy(gameObject);
    }
}
