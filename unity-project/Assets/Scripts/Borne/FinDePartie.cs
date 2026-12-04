using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Écran de fin de partie (T43, T45, T75), après RunLost ou RunWon :
// - affiche la salle atteinte (étage-salle), le temps et les points de classement ;
// - saisie d'un nom de 3 lettres ou chiffres, puis envoi du score à la borne (HighscoreManager du toolkit) ;
// - si personne ne touche la borne pendant 60 s, rien n'est enregistré et l'écran se ferme.
// Commandes (joueur 1 ou 2) : haut / bas pour changer la lettre, Attaque pour valider la lettre
// (la 3e envoie le score), Esquive pour revenir à la lettre précédente.
// Interface provisoire, en attendant les maquettes de la créa (T47).
public class FinDePartie : MonoBehaviour
{
    public static bool EnCours { get; private set; }

    [Tooltip("Délai entre la fin de la partie et l'écran de score (s), pour voir la dernière action")]
    [SerializeField] float delaiAvantEcran = 1.5f;
    [Tooltip("Sans aucune action pendant ce temps, rien n'est enregistré (GDD : 60 s)")]
    [SerializeField] float delaiInactivite = 60f;

    const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    static readonly Color Fond = new Color(0.05f, 0.06f, 0.14f, 0.92f);
    static Color Or => GameSettings.CouleurInterface; // couleur d'accent réglable depuis le back-office
    static readonly Color TexteClair = new Color(0.94f, 0.94f, 0.98f);
    static readonly Color TexteDoux = new Color(0.68f, 0.7f, 0.82f);

    GameObject panneau;
    TextMeshProUGUI titre, resume, points, message, aide;
    readonly TextMeshProUGUI[] lettres = new TextMeshProUGUI[3];
    readonly Image[] cases = new Image[3];

    readonly int[] index = new int[3];
    int position;
    bool saisie;
    float derniereAction;
    int directionPrecedente;

    public static FinDePartie Assurer(GameObject hote)
    {
        var f = FindAnyObjectByType<FinDePartie>();
        return f != null ? f : hote.AddComponent<FinDePartie>();
    }

    void Awake() => Construire();

    void OnEnable()
    {
        GameEvents.RunLost += Fin;
        GameEvents.RunWon += Fin;
    }

    void OnDisable()
    {
        GameEvents.RunLost -= Fin;
        GameEvents.RunWon -= Fin;
    }

    void OnDestroy() => EnCours = false;

    void Fin()
    {
        if (EnCours) return;
        EnCours = true;
        StartCoroutine(Afficher());
    }

    IEnumerator Afficher()
    {
        yield return new WaitForSecondsRealtime(delaiAvantEcran);
        var score = ScoreDePartie.Instance;
        bool gagnee = score != null && score.Gagnee;
        titre.text = gagnee ? "L'étoile est sauvée !" : "Les lutins sont tombés…";
        resume.text = score != null
            ? $"Salle atteinte : {score.SalleAtteinte}     ·     Temps : {score.TempsTexte}"
            : "";
        points.text = score != null ? $"{score.Points} points" : "";
        message.text = "Entre ton nom pour le classement";
        aide.text = "Haut / bas : lettre   ·   Attaque : valider   ·   Esquive : lettre précédente";
        for (int i = 0; i < 3; i++) index[i] = 0;
        position = 0;
        saisie = true;
        derniereAction = Time.unscaledTime;
        MettreAJour();
        panneau.SetActive(true);
    }

    void Update()
    {
        if (!saisie) return;

        if (Time.unscaledTime - derniereAction > delaiInactivite)
        {
            // GDD : sans nom saisi au bout de 60 s, rien n'est sauvegardé.
            StartCoroutine(Fermer("Temps écoulé : score non enregistré"));
            return;
        }

        float v = Input.GetAxisRaw("P1_Vertical") + Input.GetAxisRaw("P2_Vertical");
        int dir = v > 0.5f ? 1 : v < -0.5f ? -1 : 0;
        if (dir != 0 && dir != directionPrecedente)
        {
            index[position] = (index[position] + dir + Alphabet.Length) % Alphabet.Length;
            Action();
        }
        directionPrecedente = dir;

        if (Input.GetButtonDown("P1_B1") || Input.GetButtonDown("P2_B1"))
        {
            Action();
            if (position < 2) position++;
            else StartCoroutine(Envoyer());
        }
        else if ((Input.GetButtonDown("P1_B2") || Input.GetButtonDown("P2_B2")) && position > 0)
        {
            Action();
            position--;
        }
        MettreAJour();
    }

    void Action() => derniereAction = Time.unscaledTime;

    string Nom()
    {
        var c = new char[3];
        for (int i = 0; i < 3; i++) c[i] = Alphabet[index[i]];
        return new string(c);
    }

    IEnumerator Envoyer()
    {
        saisie = false;
        string nom = Nom();
        int score = ScoreDePartie.Instance != null ? ScoreDePartie.Instance.Points : 0;
        message.text = $"Envoi du score de {nom}…";
        if (ServeurDuJeu.Instance != null) ServeurDuJeu.Instance.EnvoyerScore(nom, score); // site du VPS
        yield return Anatidae.HighscoreManager.SetHighscore(nom, score);
        yield return Fermer($"Score enregistré : {nom}, {score} points");
    }

    IEnumerator Fermer(string texte)
    {
        saisie = false;
        message.text = texte;
        aide.text = "";
        yield return new WaitForSecondsRealtime(2.5f);
        panneau.SetActive(false);
        EnCours = false; // l'écran de la démo reprend la main (Attaque pour rejouer)
    }

    void MettreAJour()
    {
        for (int i = 0; i < 3; i++)
        {
            lettres[i].text = Alphabet[index[i]].ToString();
            bool active = saisie && i == position;
            cases[i].color = active ? Or : new Color(1f, 1f, 1f, 0.12f);
            lettres[i].color = active ? new Color(0.12f, 0.1f, 0.18f) : TexteClair;
        }
    }

    // ---------- Construction de l'interface ----------

    void Construire()
    {
        var racine = new GameObject("FinDePartie (interface)");
        racine.transform.SetParent(transform, false);
        var canvas = racine.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = racine.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        panneau = Bloc("Panneau", racine.transform, Vector2.zero, new Vector2(1920f, 1080f), Fond);
        titre = Texte("Titre", panneau.transform, new Vector2(0f, 300f), 72, Or, FontStyles.Bold);
        resume = Texte("Resume", panneau.transform, new Vector2(0f, 200f), 36, TexteClair, FontStyles.Normal);
        points = Texte("Points", panneau.transform, new Vector2(0f, 120f), 56, TexteClair, FontStyles.Bold);
        message = Texte("Message", panneau.transform, new Vector2(0f, 20f), 32, TexteDoux, FontStyles.Normal);
        for (int i = 0; i < 3; i++)
        {
            var c = Bloc("Lettre " + i, panneau.transform, new Vector2((i - 1) * 150f, -120f), new Vector2(120f, 140f), Color.white);
            cases[i] = c.GetComponent<Image>();
            lettres[i] = Texte("Texte", c.transform, Vector2.zero, 96, TexteClair, FontStyles.Bold);
            lettres[i].rectTransform.sizeDelta = new Vector2(120f, 140f);
        }
        aide = Texte("Aide", panneau.transform, new Vector2(0f, -290f), 26, TexteDoux, FontStyles.Normal);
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

    static TextMeshProUGUI Texte(string nom, Transform parent, Vector2 position, float taille, Color couleur, FontStyles style)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(1600f, taille * 1.4f);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = taille;
        t.color = couleur;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}
