using System.Collections.Generic;
using UnityEngine;

// Lumière de la tour réglée depuis le back-office (GameSettings.CouleurLumiere).
// Teinte les lumières directionnelles de la scène : leur couleur d'origine est multipliée par la couleur
// du back-office (blanc = éclairage d'origine). Les scènes ne sont pas modifiées : la teinte s'applique
// seulement pendant le jeu, au chargement de la scène et chaque fois que les réglages sont relus.
// Les couleurs des lutins et de l'interface sont appliquées par LutinsManager et par chaque écran.
public class CouleursDuJeu : MonoBehaviour
{
    readonly Dictionary<Light, Color> couleursOrigine = new Dictionary<Light, Color>();

    public static CouleursDuJeu Assurer(GameObject hote)
    {
        var c = FindAnyObjectByType<CouleursDuJeu>();
        return c != null ? c : hote.AddComponent<CouleursDuJeu>();
    }

    void OnEnable() => GameSettings.Changed += Appliquer;
    void OnDisable() => GameSettings.Changed -= Appliquer;
    void Start() => Appliquer();

    void Appliquer()
    {
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            if (!couleursOrigine.TryGetValue(l, out var origine))
            {
                origine = l.color;
                couleursOrigine[l] = origine;
            }
            l.color = origine * GameSettings.CouleurLumiere;
        }
    }
}
