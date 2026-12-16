using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Petit écran de victoire à la fin d'un boss (Roman, 14/12) : « Première étoile récupérée ! ». Met la partie en
// pause ; le bouton d'attaque de l'un ou l'autre joueur le ferme (pas avant 0,8 s, pour ne pas le sauter en
// frappant encore). Construit par le code, dans le style de DialogueBoss.
public class VictoireEtoile : MonoBehaviour
{
    static readonly string[] Rangs = { "Première", "Deuxième", "Troisième", "Quatrième", "Cinquième" };
    static readonly Color Fond = new Color(0.05f, 0.07f, 0.16f, 0.94f);
    static readonly Color Bord = new Color(1f, 0.8f, 0.35f, 0.95f);
    static readonly Color Or = new Color(1f, 0.84f, 0.4f);
    static readonly Color TexteClair = new Color(0.94f, 0.94f, 0.98f);
    static readonly Color TexteDoux = new Color(0.6f, 0.64f, 0.8f);

    public static bool EstOuvert { get; private set; }

    Action fin;
    float timeScaleAvant = 1f, ouvertDepuis;
    RectTransform panneau;
    TextMeshProUGUI aide;

    // Fin d'un combat de boss (Roman, 16/12) : les lutins retrouvent toute leur vie, ceux à terre se relèvent.
    public static void SoignerLutins()
    {
        var m = LutinsManager.Instance;
        if (m == null) return;
        foreach (var p in m.Players)
        {
            if (p == null) continue;
            if (p.IsDead) p.Revive(); else p.RestoreFullHealth();
        }
    }

    public static void Montrer(int etage, Action quandFini)
    {
        SoignerLutins();
        var v = new GameObject("VictoireEtoile").AddComponent<VictoireEtoile>();
        v.fin = quandFini;
        v.Construire(etage);
        v.timeScaleAvant = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        v.ouvertDepuis = Time.unscaledTime;
        EstOuvert = true;
    }

    void Update()
    {
        float t = Time.unscaledTime - ouvertDepuis;
        // apparition : le panneau grossit un peu puis se pose
        float k = Mathf.Clamp01(t / 0.35f);
        panneau.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, 1f - (1f - k) * (1f - k)) * (1f + 0.04f * Mathf.Sin(Mathf.Clamp01(t / 0.6f) * Mathf.PI));
        aide.alpha = t < 0.8f ? 0f : 0.6f + 0.4f * Mathf.Sin(t * 4f);
        if (t < 0.8f) return;
        if (!Input.GetButtonDown("P1_B1") && !Input.GetButtonDown("P2_B1")) return;
        Fermer();
    }

    void Fermer()
    {
        Time.timeScale = timeScaleAvant;
        EstOuvert = false;
        var f = fin;
        fin = null;
        Destroy(gameObject);
        f?.Invoke();
    }

    void OnDestroy()
    {
        if (!EstOuvert) return;
        EstOuvert = false;
        Time.timeScale = timeScaleAvant;
    }

    void Construire(int etage)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Bloc("Voile", transform, Vector2.zero, new Vector2(4000f, 3000f), new Color(0f, 0f, 0f, 0.45f));
        var bord = Bloc("Bord", transform, new Vector2(0f, 60f), new Vector2(904f, 284f), Bord);
        panneau = (RectTransform)bord.transform;
        Bloc("Fond", bord.transform, Vector2.zero, new Vector2(900f, 280f), Fond);
        string rang = etage >= 1 && etage <= Rangs.Length ? Rangs[etage - 1] : etage + "e";
        Texte("Titre", bord.transform, new Vector2(0f, 55f), new Vector2(860f, 70f), 54, Or, FontStyles.Bold).text = rang + " étoile récupérée !";
        Texte("Sous-titre", bord.transform, new Vector2(0f, -20f), new Vector2(860f, 50f), 30, TexteClair, FontStyles.Normal).text =
            "Étage " + etage + " terminé. L'escalier est ouvert.";
        aide = Texte("Aide", bord.transform, new Vector2(0f, -100f), new Vector2(860f, 36f), 22, TexteDoux, FontStyles.Italic);
        aide.text = "Attaque : continuer";
    }

    static GameObject Bloc(string nom, Transform parent, Vector2 position, Vector2 taille, Color couleur)
    {
        var go = new GameObject(nom, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = position;
        rt.sizeDelta = taille;
        var im = go.GetComponent<Image>();
        im.color = couleur;
        im.raycastTarget = false;
        return go;
    }

    static TextMeshProUGUI Texte(string nom, Transform parent, Vector2 position, Vector2 taille, float corps, Color couleur, FontStyles style)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = position;
        rt.sizeDelta = taille;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = corps;
        t.color = couleur;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}
