using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Menu à choix multiples (repris d'ExemplePF, utilisé par le marchand) :
// met la partie en pause pour les deux joueurs ; seul le joueur qui l'a ouvert choisit
// (joystick haut / bas, attaque pour valider, esquive pour annuler).
// Interface provisoire construite par le code, dans le même style que MenuLoot.
public class MenuChoix : MonoBehaviour
{
    static MenuChoix instance;
    public static bool EstOuvert => instance != null && instance.ouvert;

    static readonly Color Fond = new Color(0.09f, 0.1f, 0.2f, 0.94f);
    static readonly Color Or = new Color(0.95f, 0.75f, 0.25f);
    static readonly Color OptionNormale = new Color(1f, 1f, 1f, 0.08f);
    static readonly Color TexteClair = new Color(0.94f, 0.94f, 0.98f);
    static readonly Color TexteDoux = new Color(0.68f, 0.7f, 0.82f);
    static readonly Color TexteSombre = new Color(0.12f, 0.1f, 0.18f);
    const int MaxOptions = 8;

    GameObject panneau;
    RectTransform panneauRect;
    TextMeshProUGUI titre, lignes, aide;
    readonly Image[] fonds = new Image[MaxOptions];
    readonly TextMeshProUGUI[] libelles = new TextMeshProUGUI[MaxOptions];

    bool ouvert;
    PlayerStats joueur;
    string[] options;
    int choix, annulation, frameOuverture;
    bool axeRelache;
    float timeScaleAvant = 1f;
    Action<int> quandChoisi;

    // annulation = option choisie quand on appuie sur esquive.
    public static void Ouvrir(PlayerStats joueur, string titre, string[] lignes, string[] options, int annulation, Action<int> quandChoisi)
    {
        if (joueur == null || options == null || options.Length == 0 || EstOuvert || MenuLoot.EstOuvert) return;
        if (instance == null)
        {
            instance = new GameObject("MenuChoix").AddComponent<MenuChoix>();
            instance.Construire();
        }
        instance.Afficher(joueur, titre, lignes, options, annulation, quandChoisi);
    }

    void Afficher(PlayerStats j, string t, string[] l, string[] o, int annuler, Action<int> cb)
    {
        joueur = j;
        if (o.Length > MaxOptions) { options = new string[MaxOptions]; Array.Copy(o, options, MaxOptions); } else options = o;
        annulation = Mathf.Clamp(annuler, 0, options.Length - 1);
        quandChoisi = cb;
        choix = 0;
        frameOuverture = Time.frameCount;
        axeRelache = false;
        ouvert = true;

        titre.text = t;
        lignes.text = l != null ? string.Join("\n", l) : "";
        float hauteurLignes = (l != null ? l.Length : 0) * 34f;
        float h = 170f + hauteurLignes + options.Length * 58f;
        panneauRect.sizeDelta = new Vector2(860f, h);
        float y = h * 0.5f - 50f;
        ((RectTransform)titre.transform).anchoredPosition = new Vector2(0f, y);
        y -= 50f + hauteurLignes * 0.5f;
        ((RectTransform)lignes.transform).anchoredPosition = new Vector2(0f, y);
        ((RectTransform)lignes.transform).sizeDelta = new Vector2(800f, Mathf.Max(1f, hauteurLignes));
        y -= hauteurLignes * 0.5f + 40f;
        for (int i = 0; i < MaxOptions; i++)
        {
            bool visible = i < options.Length;
            fonds[i].gameObject.SetActive(visible);
            if (!visible) continue;
            ((RectTransform)fonds[i].transform).anchoredPosition = new Vector2(0f, y - i * 58f);
            libelles[i].text = options[i];
        }
        ((RectTransform)aide.transform).anchoredPosition = new Vector2(0f, -h * 0.5f + 26f);
        MettreAJourChoix();

        HitStop.Annuler();
        timeScaleAvant = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        panneau.SetActive(true);
    }

    void Fermer(int choisi)
    {
        ouvert = false;
        panneau.SetActive(false);
        Time.timeScale = timeScaleAvant;
        var cb = quandChoisi;
        quandChoisi = null;
        joueur = null;
        cb?.Invoke(choisi);
    }

    void Update()
    {
        if (!ouvert) return;
        if (joueur == null) { Fermer(annulation); return; }
        if (Time.frameCount == frameOuverture) return; // l'appui qui a ouvert le menu ne valide pas

        string p = "P" + joueur.PlayerIndex;
        float y = Input.GetAxisRaw(p + "_Vertical");
        if (Mathf.Abs(y) < 0.5f) axeRelache = true;
        else if (axeRelache)
        {
            int n = options.Length;
            choix = ((choix + (y > 0f ? -1 : 1)) % n + n) % n; // haut = précédent
            axeRelache = false;
            MettreAJourChoix();
            SonsDuJeu.Jouer(Son.MenuDeplacer);
        }

        if (Input.GetButtonDown(p + "_B1")) { SonsDuJeu.Jouer(Son.MenuValider); Fermer(choix); }
        else if (Input.GetButtonDown(p + "_B2")) { SonsDuJeu.Jouer(Son.MenuAnnuler); Fermer(annulation); }
    }

    void MettreAJourChoix()
    {
        for (int i = 0; i < options.Length; i++)
        {
            bool actif = i == choix;
            fonds[i].color = actif ? Or : OptionNormale;
            libelles[i].color = actif ? TexteSombre : TexteClair;
        }
    }

    void Construire()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        panneau = Bloc("Panneau", transform, Vector2.zero, new Vector2(860f, 400f), Fond);
        panneauRect = (RectTransform)panneau.transform;
        titre = Texte("Titre", panneau.transform, 40, Or, FontStyles.Bold);
        lignes = Texte("Lignes", panneau.transform, 26, TexteClair, FontStyles.Normal);
        for (int i = 0; i < MaxOptions; i++)
        {
            var option = Bloc("Option " + i, panneau.transform, Vector2.zero, new Vector2(780f, 50f), OptionNormale);
            fonds[i] = option.GetComponent<Image>();
            libelles[i] = Texte("Libelle", option.transform, 26, TexteClair, FontStyles.Bold);
        }
        aide = Texte("Aide", panneau.transform, 20, TexteDoux, FontStyles.Normal);
        aide.text = "Joystick : choisir   ·   Attaque : valider   ·   Esquive : annuler";
        panneau.SetActive(false);
    }

    static GameObject Bloc(string nom, Transform parent, Vector2 position, Vector2 taille, Color couleur)
    {
        var go = new GameObject(nom, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = position;
        rt.sizeDelta = taille;
        go.GetComponent<Image>().color = couleur;
        return go;
    }

    static TextMeshProUGUI Texte(string nom, Transform parent, float taille, Color couleur, FontStyles style)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        ((RectTransform)go.transform).sizeDelta = new Vector2(800f, taille * 1.4f);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = taille;
        t.color = couleur;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            if (ouvert) Time.timeScale = timeScaleAvant;
            instance = null;
        }
    }
}
