using System;
using System.Globalization;
using UnityEngine;

// Réglages de performance pris dans l'adresse de la page (WebGL), pour alléger le jeu sur une borne qui rame :
//   …/index.html?portee=0.7
// (La résolution de rendu, ?res=0.6, est gérée par la page : TemplateData/resolution.js.)
// - portee : part de la portée des torches et des lumières de salle (0.7 → 70 %).
// Sans paramètre (ou hors navigateur) : rien ne change.
public static class ReglagesPerf
{
    public static float Portee { get; private set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Lire()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        string page = Application.absoluteURL;
        int debut = string.IsNullOrEmpty(page) ? -1 : page.IndexOf('?');
        if (debut < 0) return;
        string requete = page.Substring(debut + 1);
        int dieze = requete.IndexOf('#');
        if (dieze >= 0) requete = requete.Substring(0, dieze);

        Portee = Valeur(requete, "portee", 1f, 0.2f, 1f);
        Debug.Log($"Réglages de performance : portée des lumières {Portee:0.##}");
#endif
    }

    static float Valeur(string requete, string nom, float defaut, float min, float max)
    {
        foreach (string paire in requete.Split('&'))
        {
            int egal = paire.IndexOf('=');
            if (egal < 0 || !paire.Substring(0, egal).Equals(nom, StringComparison.OrdinalIgnoreCase)) continue;
            string texte = paire.Substring(egal + 1).Replace(',', '.');
            if (float.TryParse(texte, NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                return Mathf.Clamp(v, min, max);
        }
        return defaut;
    }
}
