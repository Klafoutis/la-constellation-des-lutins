using UnityEngine;
using UnityEngine.SceneManagement;

// Écrans provisoires de la démo (repris du GameManager d'ExemplePF, en IMGUI) :
// écran titre, HUD (vie / armure / poids des lutins, chrono, barre du boss), défaite, victoire.
// Dev C pourra le remplacer par le vrai HUD : il n'utilise que les contrats (PlayerStats,
// LutinsManager, GameEvents, Boss.Actuel).
public class EcranDemo : MonoBehaviour
{
    enum Ecran { Titre, Jeu, Defaite, Victoire }

    [SerializeField] string titreJeu = "La Constellation des Lutins";
    [SerializeField] bool afficherTitre = true;

    Ecran ecran;
    float chrono, delaiFin;
    GUIStyle grand, moyen, petit;

    void Awake()
    {
        ecran = afficherTitre ? Ecran.Titre : Ecran.Jeu;
        if (ecran == Ecran.Titre) Time.timeScale = 0f;
    }

    void OnEnable() { GameEvents.RunWon += Gagne; }
    void OnDisable() { GameEvents.RunWon -= Gagne; }
    void OnDestroy() { if (Time.timeScale == 0f) Time.timeScale = 1f; }

    void Gagne()
    {
        if (ecran != Ecran.Jeu) return;
        ecran = Ecran.Victoire;
        delaiFin = Time.unscaledTime + 1f;
    }

    void Update()
    {
        switch (ecran)
        {
            case Ecran.Titre:
                if (Input.GetButtonDown("P1_B1") || Input.GetButtonDown("P2_B1"))
                {
                    ecran = Ecran.Jeu;
                    Time.timeScale = 1f;
                }
                break;
            case Ecran.Jeu:
                chrono += Time.deltaTime;
                var m = LutinsManager.Instance;
                if (m != null && m.Players.Count > 0 && m.AllDead())
                {
                    ecran = Ecran.Defaite;
                    delaiFin = Time.unscaledTime + 1f;
                    GameEvents.RaiseRunLost();
                }
                break;
            default:
                if (Time.unscaledTime > delaiFin && (Input.GetButtonDown("P1_B1") || Input.GetButtonDown("P2_B1")))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name); // la scène doit être dans les Build Settings
                }
                break;
        }
    }

    void Styles()
    {
        if (grand != null) return;
        grand = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        moyen = new GUIStyle(grand) { fontStyle = FontStyle.Normal };
        petit = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
    }

    void OnGUI()
    {
        Styles();
        float k = Screen.height / 1080f;
        grand.fontSize = Mathf.RoundToInt(72 * k);
        moyen.fontSize = Mathf.RoundToInt(32 * k);
        petit.fontSize = Mathf.RoundToInt(24 * k);
        grand.normal.textColor = new Color(0.95f, 0.75f, 0.25f);
        moyen.normal.textColor = petit.normal.textColor = Color.white;

        switch (ecran)
        {
            case Ecran.Titre:
                Voile(0.75f);
                Centre(titreJeu, grand, -80f * k);
                Centre("Appuie sur Attaque pour commencer", moyen, 40f * k);
                Centre("Joueur 2 : Attaque à tout moment pour rejoindre", moyen, 90f * k);
                break;
            case Ecran.Jeu:
                Hud(k);
                break;
            case Ecran.Defaite:
                Hud(k);
                Voile(0.6f);
                Centre("Les lutins sont tombés…", grand, -60f * k);
                Centre($"Temps : {Chrono()}   ·   Attaque pour recommencer", moyen, 40f * k);
                break;
            case Ecran.Victoire:
                Hud(k);
                Voile(0.6f);
                Centre("L'étoile est sauvée !", grand, -60f * k);
                Centre($"Temps : {Chrono()}   ·   Attaque pour rejouer", moyen, 40f * k);
                break;
        }
    }

    void Hud(float k)
    {
        var m = LutinsManager.Instance;
        if (m != null)
            for (int i = 0; i < m.Players.Count; i++)
                PanneauJoueur(m.Players[i], new Rect(20f * k + i * 380f * k, 20f * k, 360f * k, 120f * k), k);
        if (m == null || m.Players.Count < 2)
            GUI.Label(new Rect(400f * k, 30f * k, 600f * k, 40f * k), "J2 : Attaque pour rejoindre", petit);

        GUI.Label(new Rect(Screen.width - 220f * k, 20f * k, 200f * k, 40f * k), Chrono(), petit);

        var boss = Boss.Actuel;
        if (boss != null && !boss.EstMort)
        {
            float w = 800f * k, x = (Screen.width - w) * 0.5f, y = Screen.height - 80f * k;
            GUI.Label(new Rect(x, y - 36f * k, w, 34f * k), "Gardien de l'étoile", petit);
            Barre(new Rect(x, y, w, 24f * k), boss.Vie01, new Color(0.85f, 0.2f, 0.2f));
        }
    }

    void PanneauJoueur(PlayerStats p, Rect r, float k)
    {
        if (p == null) return;
        Rempli(r, new Color(0f, 0f, 0f, 0.45f));
        float x = r.x + 12f * k, w = r.width - 24f * k;
        GUI.Label(new Rect(x, r.y + 6f * k, w, 30f * k), $"Lutin {p.PlayerIndex}" + (p.IsDead ? "  (à terre)" : ""), petit);
        Barre(new Rect(x, r.y + 40f * k, w, 20f * k), p.Health / p.MaxHealth, new Color(0.3f, 0.85f, 0.4f));
        if (p.MaxArmor > 0f) Barre(new Rect(x, r.y + 64f * k, w, 10f * k), p.Armor / p.MaxArmor, new Color(0.6f, 0.75f, 0.95f));
        string palier = p.Tier == WeightTier.Lourd ? "lourd" : p.Tier == WeightTier.Normal ? "normal" : "léger";
        GUI.Label(new Rect(x, r.y + 80f * k, w, 30f * k), $"Poids {p.TotalWeight:0.#} ({palier})  ·  {p.Items.Count} objets", petit);
    }

    string Chrono() => $"{(int)(chrono / 60f):00}:{(int)(chrono % 60f):00}";

    static void Centre(string texte, GUIStyle style, float dy) =>
        GUI.Label(new Rect(0f, Screen.height * 0.5f + dy - 60f, Screen.width, 120f), texte, style);

    static void Voile(float a) => Rempli(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.04f, 0.05f, 0.12f, a));

    static void Barre(Rect r, float v, Color c)
    {
        Rempli(r, new Color(0f, 0f, 0f, 0.6f));
        Rempli(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), c);
    }

    static void Rempli(Rect r, Color c)
    {
        var avant = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = avant;
    }
}
