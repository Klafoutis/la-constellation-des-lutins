using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Attract mode (T50, point de contrôle 8) : démarre sur l'écran titre après 20 s sans action (GestionBorne).
// - Si la vidéo attractmode.mp4 est présente à côté du jeu (dossier du jeu sur la borne), elle tourne en boucle,
//   sans le son (les navigateurs bloquent le son sans action du joueur).
// - Sinon (vidéo pas encore livrée par la créa, T51), un écran de remplacement : le titre du jeu
//   et « Appuie sur Attaque pour jouer », par-dessus le décor assombri.
// Toucher la borne arrête l'attract mode et revient à l'écran titre (sans lancer la partie).
public class AttractMode : MonoBehaviour
{
    public static AttractMode Instance { get; private set; }

    [SerializeField] string fichierVideo = "attractmode.mp4";
    [SerializeField] string titre = "La Constellation des Lutins";

    GameObject racine, ecranTexte;
    RawImage image;
    TextMeshProUGUI invite;
    TextMeshProUGUI titreRemplacement;
    VideoPlayer lecteur;
    RenderTexture cible;
    bool videoPrete, videoEnErreur;
    int imageArret = -1;

    public bool Actif { get; private set; }

    // Vrai pendant l'image où l'attract mode s'arrête : l'appui qui l'a arrêté ne doit rien faire d'autre.
    public static bool VientDeSArreter => Instance != null && Time.frameCount == Instance.imageArret;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        Construire();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (cible != null) cible.Release();
    }

    public void Demarrer()
    {
        Actif = true;
        titreRemplacement.color = GameSettings.CouleurInterface; // couleur d'accent du back-office
        racine.SetActive(true);
        PreparerVideo();
        MontrerVideo(videoPrete && !videoEnErreur);
        if (videoPrete && !videoEnErreur) lecteur.Play();
    }

    public void Arreter()
    {
        Actif = false;
        imageArret = Time.frameCount;
        if (lecteur != null && lecteur.isPlaying) lecteur.Pause();
        racine.SetActive(false);
    }

    void Update()
    {
        if (!Actif) return;
        // Invite qui clignote doucement.
        float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f);
        invite.color = new Color(1f, 1f, 1f, a);
    }

    // La vidéo est cherchée à côté de index.html (dossier du jeu sur la borne).
    void PreparerVideo()
    {
        if (lecteur != null || videoEnErreur) return;
        string url = UrlVideo();
        if (string.IsNullOrEmpty(url)) { videoEnErreur = true; return; }

        cible = new RenderTexture(1920, 1080, 0);
        image.texture = cible;
        lecteur = racine.AddComponent<VideoPlayer>();
        lecteur.playOnAwake = false;
        lecteur.isLooping = true;
        lecteur.source = VideoSource.Url;
        lecteur.url = url;
        lecteur.renderMode = VideoRenderMode.RenderTexture;
        lecteur.targetTexture = cible;
        lecteur.audioOutputMode = VideoAudioOutputMode.None;
        lecteur.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; // l'écran titre met le jeu en pause
        lecteur.errorReceived += (vp, message) =>
        {
            videoEnErreur = true;
            Debug.Log("Attract mode : pas de vidéo (" + message + "), écran de remplacement");
            if (Actif) MontrerVideo(false);
        };
        lecteur.prepareCompleted += vp =>
        {
            videoPrete = true;
            if (Actif && !videoEnErreur) { MontrerVideo(true); vp.Play(); }
        };
        lecteur.Prepare();
    }

    string UrlVideo()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        string page = Application.absoluteURL;
        if (string.IsNullOrEmpty(page)) return null;
        int fin = page.IndexOfAny(new[] { '?', '#' });
        if (fin >= 0) page = page.Substring(0, fin);
        return page.Substring(0, page.LastIndexOf('/') + 1) + fichierVideo;
#else
        return null; // dans l'éditeur : écran de remplacement
#endif
    }

    void MontrerVideo(bool video)
    {
        image.gameObject.SetActive(video);
        ecranTexte.SetActive(!video);
    }

    // ---------- Interface ----------

    void Construire()
    {
        racine = new GameObject("AttractMode (interface)");
        racine.transform.SetParent(transform, false);
        var canvas = racine.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;
        var scaler = racine.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var fond = PleinEcran("Fond", racine.transform);
        fond.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.1f, 0.85f);

        var video = PleinEcran("Video", racine.transform);
        image = video.AddComponent<RawImage>();
        image.color = Color.white;

        ecranTexte = PleinEcran("Remplacement", racine.transform);
        var t = titreRemplacement = Texte("Titre", ecranTexte.transform, new Vector2(0f, 80f), 96, GameSettings.CouleurInterface);
        t.text = titre;
        invite = Texte("Invite", racine.transform, new Vector2(0f, -380f), 44, Color.white);
        invite.text = "Appuie sur Attaque pour jouer";

        racine.SetActive(false);
    }

    static GameObject PleinEcran(string nom, Transform parent)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        return go;
    }

    static TextMeshProUGUI Texte(string nom, Transform parent, Vector2 position, float taille, Color couleur)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(1800f, taille * 1.5f);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = taille;
        t.color = couleur;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}
