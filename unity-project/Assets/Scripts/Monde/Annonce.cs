using TMPro;
using UnityEngine;

// Texte qui monte au-dessus d'un point du monde puis s'efface (repris des « popups » d'ExemplePF) :
// objet ramassé, soin, coffre vide… Les chiffres de dégâts utilisent NombreDeDegats.
public class Annonce : MonoBehaviour
{
    const float Duree = 1.1f;
    TextMeshPro texte;
    float age;
    Camera cam;

    public static void Afficher(Vector3 position, string message, Color couleur)
    {
        var go = new GameObject("Annonce");
        go.transform.position = position;
        var t = go.AddComponent<TextMeshPro>();
        t.text = message;
        t.fontSize = 3.5f;
        t.color = couleur;
        t.alignment = TextAlignmentOptions.Center;
        t.fontStyle = FontStyles.Bold;
        t.rectTransform.sizeDelta = new Vector2(8f, 1f);
        go.AddComponent<Annonce>().texte = t;
    }

    void LateUpdate()
    {
        // Temps non mis à l'échelle : l'annonce reste lisible pendant une pause.
        age += Time.unscaledDeltaTime;
        transform.position += Vector3.up * (0.8f * Time.unscaledDeltaTime);
        if (cam == null) cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
        var c = texte.color;
        float k = age / Duree;
        c.a = 1f - k * k;
        texte.color = c;
        if (age >= Duree) Destroy(gameObject);
    }
}
