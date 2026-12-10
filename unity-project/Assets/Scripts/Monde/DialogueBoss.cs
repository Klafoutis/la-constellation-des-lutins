using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Dialogue de boss (étage 1 : le magicien sort des débris du dragon). Met la partie en pause, affiche une
// réplique à la fois en bas de l'écran : portrait, nom, texte qui s'écrit lettre par lettre. Le bouton d'attaque
// de l'un ou l'autre joueur termine la ligne en cours, puis passe à la suivante. Interface construite par le code,
// dans le style de MenuChoix. Les répliques se règlent dans l'inspecteur du boss (textes provisoires).
public class DialogueBoss : MonoBehaviour
{
    [Serializable]
    public class Replique
    {
        public string nom = "";
        [Tooltip("Portrait (provisoire : rendu du modèle 3D, en attendant les splash arts)")]
        public Sprite portrait;
        [TextArea(2, 4)] public string texte = "";
    }

    static DialogueBoss instance;
    public static bool EstOuvert => instance != null && instance.ouvert;

    static readonly Color Fond = new Color(0.05f, 0.07f, 0.16f, 0.94f);
    static readonly Color Bord = new Color(0.45f, 0.6f, 1f, 0.9f);
    static readonly Color Nom = new Color(0.62f, 0.78f, 1f);
    static readonly Color TexteClair = new Color(0.94f, 0.94f, 0.98f);
    static readonly Color TexteDoux = new Color(0.6f, 0.64f, 0.8f);
    const float LettresParSeconde = 45f;

    GameObject panneau;
    Image portrait;
    TextMeshProUGUI nom, texte, aide;
    bool ouvert;
    Replique[] repliques;
    int index, frameAffichage;
    float lettres;
    float timeScaleAvant = 1f;
    Action fin;

    public static void Ouvrir(Replique[] lignes, Action quandFini)
    {
        if (lignes == null || lignes.Length == 0) { quandFini?.Invoke(); return; }
        if (instance == null)
        {
            instance = new GameObject("DialogueBoss").AddComponent<DialogueBoss>();
            instance.Construire();
        }
        instance.Afficher(lignes, quandFini);
    }

    void Afficher(Replique[] lignes, Action quandFini)
    {
        repliques = lignes;
        fin = quandFini;
        index = 0;
        ouvert = true;
        timeScaleAvant = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        panneau.SetActive(true);
        Montrer();
    }

    void Montrer()
    {
        var r = repliques[index];
        nom.text = r.nom;
        texte.text = r.texte;
        texte.maxVisibleCharacters = 0;
        lettres = 0f;
        portrait.sprite = r.portrait;
        portrait.enabled = r.portrait != null;
        frameAffichage = Time.frameCount;
    }

    void Update()
    {
        if (!ouvert) return;
        int total = texte.text.Length;
        if (lettres < total)
        {
            lettres += Time.unscaledDeltaTime * LettresParSeconde;
            texte.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(lettres));
        }
        if (Time.frameCount == frameAffichage) return;   // le bouton qui a ouvert la ligne ne la saute pas
        if (!Input.GetButtonDown("P1_B1") && !Input.GetButtonDown("P2_B1")) return;
        if (lettres < total) { lettres = total; texte.maxVisibleCharacters = total; return; }
        index++;
        if (index < repliques.Length) { Montrer(); return; }
        Fermer();
    }

    void Fermer()
    {
        ouvert = false;
        panneau.SetActive(false);
        Time.timeScale = timeScaleAvant;
        var f = fin;
        fin = null;
        f?.Invoke();
    }

    void Construire()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var bord = Bloc("Bord", transform, new Vector2(0f, 170f), new Vector2(1504f, 284f), Bord);
        var rb = (RectTransform)bord.transform;
        rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0f);
        panneau = bord;
        Bloc("Fond", bord.transform, Vector2.zero, new Vector2(1500f, 280f), Fond);
        var cadre = Bloc("Cadre portrait", bord.transform, new Vector2(-600f, 0f), new Vector2(240f, 240f), new Color(0.1f, 0.13f, 0.26f));
        portrait = Bloc("Portrait", cadre.transform, Vector2.zero, new Vector2(232f, 232f), Color.white).GetComponent<Image>();
        portrait.preserveAspect = true;
        nom = Texte("Nom", bord.transform, new Vector2(150f, 95f), new Vector2(1100f, 50f), 34, Nom, FontStyles.Bold);
        texte = Texte("Texte", bord.transform, new Vector2(150f, -10f), new Vector2(1100f, 150f), 30, TexteClair, FontStyles.Normal);
        texte.alignment = TextAlignmentOptions.TopLeft;
        aide = Texte("Aide", bord.transform, new Vector2(150f, -112f), new Vector2(1100f, 30f), 20, TexteDoux, FontStyles.Italic);
        aide.alignment = TextAlignmentOptions.Right;
        aide.text = "Attaque : continuer";
        panneau.SetActive(false);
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
        t.alignment = TextAlignmentOptions.Left;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    void OnDestroy()
    {
        if (instance != this) return;
        if (ouvert) Time.timeScale = timeScaleAvant;
        instance = null;
    }
}
