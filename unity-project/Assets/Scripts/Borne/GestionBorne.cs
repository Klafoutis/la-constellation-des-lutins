using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Règles de la borne Anatidae (points de contrôle 5, 6 et 8), d'après le GDD et le cahier des charges :
// - Bouton blanc (axe « Coin », Échap au clavier) maintenu 1 s : retour au menu de la borne
//   (le cahier des charges autorise un appui long de 1,5 s au maximum). Un appui court reste « retour » dans les menus.
//   Pendant l'appui, un message et une jauge montrent qu'il faut le maintenir ; après un appui trop court,
//   le message reste 1,5 s pour qu'on ait le temps de le lire.
// - Inactivité (T74) : après 40 s sans toucher la borne, un message et un compte à rebours de 20 s s'affichent ;
//   à 60 s, retour au menu de la borne : la progression est perdue et rien n'est envoyé au classement.
//   Toucher la borne efface le message.
// - Sur l'écran titre, l'attract mode démarre après 20 s sans action (AttractMode).
// Toute action déclenche GameEvents.AnyInput.
public class GestionBorne : MonoBehaviour
{
    public static GestionBorne Instance { get; private set; }

    [SerializeField] float delaiMessage = 40f;
    [SerializeField] float delaiRetour = 60f;
    [SerializeField] float delaiAttract = 20f;
    [Tooltip("Durée d'appui sur le bouton blanc pour revenir au menu (1,5 s au maximum)")]
    [SerializeField] float dureeBoutonBlanc = 1f;

    static readonly string[] Boutons =
    {
        "P1_B1", "P1_B2", "P1_B3", "P1_B4", "P1_B5", "P1_B6", "P1_Start",
        "P2_B1", "P2_B2", "P2_B3", "P2_B4", "P2_B5", "P2_B6", "P2_Start", "Coin",
    };
    static readonly string[] Axes = { "P1_Horizontal", "P1_Vertical", "P2_Horizontal", "P2_Vertical" };

    float derniereAction;
    float appuiBoutonBlanc;
    bool boutonBlancTenu;
    float debutAppuiBoutonBlanc;
    float rappelJusqua; // après un appui trop court, le message reste un moment pour qu'on ait le temps de le lire
    bool retourEnCours;

    const string MessageBoutonBlanc = "Maintiens le bouton blanc pour revenir au menu de la borne";
    [Tooltip("Durée d'affichage du message après un appui trop court sur le bouton blanc (s)")]
    [SerializeField] float dureeRappel = 1.5f;

    GameObject bandeau;
    TextMeshProUGUI texteBandeau;
    GameObject jauge;
    RectTransform remplissageJauge;

    // Temps écoulé depuis la dernière action, en secondes réelles.
    public float Inactivite => Time.unscaledTime - derniereAction;

    // L'écran titre est affiché (l'attract mode ne démarre que là). Renseigné par l'écran de la démo.
    public static bool EcranTitre { get; set; }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void BackToMenu();
#endif

    public static GestionBorne Assurer(GameObject hote)
    {
        if (Instance != null) return Instance;
        return hote.AddComponent<GestionBorne>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        derniereAction = Time.unscaledTime;
        Construire();
        if (GetComponent<AttractMode>() == null) gameObject.AddComponent<AttractMode>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (retourEnCours) return;

        if (QuelqueChoseTouche())
        {
            derniereAction = Time.unscaledTime;
            GameEvents.RaiseAnyInput();
        }

        // Bouton blanc maintenu : retour au menu de la borne.
        if (Input.GetButton("Coin"))
        {
            // Temps réel depuis la première image où le bouton est vu enfoncé : 1 s quelle que soit la fluidité,
            // et une image très longue juste avant l'appui (chargement) ne compte pas.
            if (!boutonBlancTenu) { boutonBlancTenu = true; debutAppuiBoutonBlanc = Time.unscaledTime; }
            appuiBoutonBlanc = Time.unscaledTime - debutAppuiBoutonBlanc;
            if (appuiBoutonBlanc >= dureeBoutonBlanc) { RetourAuMenu(); return; }
        }
        else
        {
            if (boutonBlancTenu) rappelJusqua = Time.unscaledTime + dureeRappel; // relâché trop tôt
            boutonBlancTenu = false;
            appuiBoutonBlanc = 0f;
        }

        // Attract mode sur l'écran titre.
        var attract = AttractMode.Instance;
        if (attract != null)
        {
            if (EcranTitre && Inactivite >= delaiAttract && !attract.Actif) attract.Demarrer();
            else if (attract.Actif && Inactivite < delaiAttract) attract.Arreter();
        }

        // Inactivité : message à 40 s, retour à 60 s.
        float t = Inactivite;
        if (t >= delaiRetour) { RetourAuMenu(); return; }

        bool attractActif = attract != null && attract.Actif;
        if (boutonBlancTenu)
            Afficher(MessageBoutonBlanc, appuiBoutonBlanc / dureeBoutonBlanc); // la jauge se remplit en 1 s
        else if (Time.unscaledTime < rappelJusqua)
            Afficher(MessageBoutonBlanc, 0f);
        else if (t >= delaiMessage && !attractActif)
            Afficher($"Il y a quelqu'un ? Retour à l'accueil dans {Mathf.CeilToInt(delaiRetour - t)} s\nTouche un bouton pour continuer");
        else
            bandeau.SetActive(false);
    }

    // jaugeRemplie : null = pas de jauge ; sinon remplissage de 0 à 1 (bouton blanc maintenu).
    void Afficher(string texte, float? jaugeRemplie = null)
    {
        texteBandeau.text = texte;
        texteBandeau.color = remplissageJauge.GetComponent<Image>().color = GameSettings.CouleurInterface; // back-office
        jauge.SetActive(jaugeRemplie.HasValue);
        if (jaugeRemplie.HasValue)
            remplissageJauge.anchorMax = new Vector2(Mathf.Clamp01(jaugeRemplie.Value), 1f);
        bandeau.SetActive(true);
    }

    bool QuelqueChoseTouche()
    {
        if (Input.anyKeyDown) return true;
        foreach (var b in Boutons) if (Input.GetButton(b)) return true;
        foreach (var a in Axes) if (Mathf.Abs(Input.GetAxisRaw(a)) > 0.5f) return true;
        return false;
    }

    // Retour au menu de la borne : la partie en cours est perdue, rien n'est envoyé au classement.
    public void RetourAuMenu()
    {
        retourEnCours = true;
        Afficher("Retour au menu de la borne…");
#if UNITY_WEBGL && !UNITY_EDITOR
        BackToMenu();
#else
        Debug.Log("Retour au menu de la borne (actif seulement dans le build WebGL)");
        retourEnCours = false;
        derniereAction = Time.unscaledTime;
        appuiBoutonBlanc = 0f;
        debutAppuiBoutonBlanc = Time.unscaledTime; // bouton toujours tenu : on recompte 1 s
#endif
    }

    // ---------- Interface ----------

    void Construire()
    {
        var racine = new GameObject("GestionBorne (interface)");
        racine.transform.SetParent(transform, false);
        var canvas = racine.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300; // au-dessus de tout le reste
        var scaler = racine.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        bandeau = new GameObject("Bandeau", typeof(RectTransform), typeof(Image));
        bandeau.transform.SetParent(racine.transform, false);
        var rt = (RectTransform)bandeau.transform;
        // En bas de l'écran : les menus de la démo (IMGUI) sont dessinés par-dessus le canvas et masqueraient
        // un bandeau placé au centre.
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 180f);
        rt.anchoredPosition = Vector2.zero;
        bandeau.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.14f, 0.9f);

        var texte = new GameObject("Texte", typeof(RectTransform));
        texte.transform.SetParent(bandeau.transform, false);
        var trt = (RectTransform)texte.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;
        texteBandeau = texte.AddComponent<TextMeshProUGUI>();
        texteBandeau.fontSize = 40;
        texteBandeau.alignment = TextAlignmentOptions.Center;
        texteBandeau.color = new Color(0.95f, 0.75f, 0.25f);
        texteBandeau.raycastTarget = false;

        // Jauge du bouton blanc, en bas du bandeau : elle se remplit pendant qu'on le maintient.
        jauge = new GameObject("Jauge", typeof(RectTransform), typeof(Image));
        jauge.transform.SetParent(bandeau.transform, false);
        var jrt = (RectTransform)jauge.transform;
        jrt.anchorMin = jrt.anchorMax = new Vector2(0.5f, 0f);
        jrt.sizeDelta = new Vector2(600f, 14f);
        jrt.anchoredPosition = new Vector2(0f, 32f);
        jauge.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
        jauge.GetComponent<Image>().raycastTarget = false;

        var remplissage = new GameObject("Remplissage", typeof(RectTransform), typeof(Image));
        remplissage.transform.SetParent(jauge.transform, false);
        remplissageJauge = (RectTransform)remplissage.transform;
        remplissageJauge.anchorMin = Vector2.zero;
        remplissageJauge.anchorMax = new Vector2(0f, 1f);
        remplissageJauge.sizeDelta = Vector2.zero;
        remplissageJauge.anchoredPosition = Vector2.zero;
        remplissage.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.25f);
        remplissage.GetComponent<Image>().raycastTarget = false;
        jauge.SetActive(false);

        bandeau.SetActive(false);
    }
}
