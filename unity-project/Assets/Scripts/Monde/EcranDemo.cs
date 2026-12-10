using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Écrans provisoires de la démo (repris du GameManager d'ExemplePF, en IMGUI) :
// écran titre, HUD (vie / armure / poids des lutins, chrono, barre du boss), défaite, victoire.
// Dev C pourra le remplacer par le vrai HUD : il n'utilise que les contrats (PlayerStats,
// LutinsManager, GameEvents, Boss.Actuel).
//
// Menu de l'écran titre :
//   - « Démo complète » : la partie normale, depuis le début de l'étage 1 ;
//   - « Tester une salle » : on choisit un étage, puis une salle (ou le début de l'étage) ;
//     les lutins y sont amenés directement et le combat de la salle démarre.
// Commandes : haut / bas (stick ou flèches) pour choisir, Attaque pour valider, Esquive (ou Échap) pour revenir.
// La souris marche aussi (clic sur une ligne).
public class EcranDemo : MonoBehaviour
{
    enum Ecran { Titre, ChoixEtage, ChoixSalle, Jeu, Defaite, Victoire }

    [SerializeField] string titreJeu = "La Constellation des Lutins";
    [SerializeField] bool afficherTitre = true;

    Ecran ecran;
    float delaiFin;
    GUIStyle grand, moyen, petit, option;

    // Menus
    int choix;
    int directionPrecedente;
    Etage[] etages = new Etage[0];
    Etage etageChoisi;
    readonly List<Salle> sallesEtage = new List<Salle>();
    string modeTest; // texte affiché pendant un test de salle (null = démo complète)

    void Awake()
    {
        // Chrono et score (temps réel), écran de fin avec saisie du nom et envoi à la borne.
        ScoreDePartie.Assurer(gameObject);
        FinDePartie.Assurer(gameObject);
        // Bouton blanc, inactivité (message à 40 s, retour à la borne à 60 s) et attract mode.
        GestionBorne.Assurer(gameObject);
        ServeurDuJeu.Assurer(gameObject);
        ecran = afficherTitre ? Ecran.Titre : Ecran.Jeu;
        if (ecran == Ecran.Jeu) GameEvents.RaiseRunStarted();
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
        MesurerFps();
        GestionBorne.EcranTitre = ecran == Ecran.Titre; // l'attract mode ne démarre que sur l'écran titre
        HudJeu.MenuAffiche = ecran == Ecran.Titre || ecran == Ecran.ChoixEtage || ecran == Ecran.ChoixSalle; // HUD caché dans les menus
        switch (ecran)
        {
            case Ecran.Titre:
            case Ecran.ChoixEtage:
            case Ecran.ChoixSalle:
                // Attract mode affiché, ou arrêté par cet appui : on ne valide rien.
                if ((AttractMode.Instance != null && AttractMode.Instance.Actif) || AttractMode.VientDeSArreter) break;
                int n = Options().Count;
                Deplacer(n);
                if (Valider()) Activer(choix);
                else if (Retour()) Revenir();
                break;
            case Ecran.Jeu:
                var m = LutinsManager.Instance;
                if (m != null && m.Players.Count > 0 && m.AllDead())
                {
                    ecran = Ecran.Defaite;
                    delaiFin = Time.unscaledTime + 1f;
                    GameEvents.RaiseRunLost();
                }
                break;
            default:
                if (FinDePartie.EnCours) break; // saisie du nom en cours : pas de redémarrage
                if (Time.unscaledTime > delaiFin && Valider())
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name); // la scène doit être dans les Build Settings
                }
                break;
        }
    }

    // ---------- Menus ----------

    // Lignes du menu affiché.
    List<string> Options()
    {
        var l = new List<string>();
        switch (ecran)
        {
            case Ecran.Titre:
                l.Add("Démo complète");
                l.Add("Tester une salle");
                if (GenerationPartie.Precedente != 0 && GenerationPartie.Precedente != GenerationPartie.Seed && GenerateurEtage.Tous.Count > 0)
                    l.Add($"Rejouer la seed précédente ({GenerationPartie.Precedente})");
                break;
            case Ecran.ChoixEtage:
                foreach (var e in etages) l.Add($"Étage {e.Numero}" + (e.GetComponent<GenerateurEtage>() != null ? " (généré)" : ""));
                break;
            case Ecran.ChoixSalle:
                l.Add("Début de l'étage");
                if (generateurChoisi != null)
                {
                    foreach (var m in generateurChoisi.Banque.salles) l.Add(m != null ? m.NomSalle : "?");
                    if (generateurChoisi.Banque.salleBoss != null) l.Add("Salle du boss");
                }
                else
                    foreach (var s in sallesEtage) l.Add(s.name);
                break;
        }
        return l;
    }

    // Étage généré : « Tester une salle » propose toute la banque de l'étage (pas seulement les salles tirées).
    GenerateurEtage generateurChoisi;

    void Activer(int i)
    {
        switch (ecran)
        {
            case Ecran.Titre:
                if (i == 0) Commencer(null);
                else if (i == 2)
                {
                    // Même étage que la partie d'avant (même seed).
                    int s = GenerationPartie.Precedente;
                    GenerationPartie.Imposer(s);
                    foreach (var g in GenerateurEtage.Tous.ToArray()) g.Generer(s);
                    Commencer(null);
                }
                else
                {
                    etages = FindObjectsByType<Etage>(FindObjectsSortMode.None);
                    System.Array.Sort(etages, (a, b) => a.Numero.CompareTo(b.Numero));
                    if (etages.Length == 0) { Commencer(null); return; }
                    Aller(Ecran.ChoixEtage);
                }
                break;
            case Ecran.ChoixEtage:
                if (i < 0 || i >= etages.Length) return;
                etageChoisi = etages[i];
                generateurChoisi = etageChoisi.GetComponent<GenerateurEtage>();
                if (generateurChoisi != null && generateurChoisi.Banque == null) generateurChoisi = null;
                sallesEtage.Clear();
                etageChoisi.GetComponentsInChildren(true, sallesEtage);
                Aller(Ecran.ChoixSalle);
                break;
            case Ecran.ChoixSalle:
                if (etageChoisi == null) return;
                if (i == 0)
                {
                    AmenerLesLutins(etageChoisi.PointDeDepart);
                    Commencer($"Test : étage {etageChoisi.Numero}, début");
                }
                else if (generateurChoisi != null)
                {
                    var banque = generateurChoisi.Banque;
                    if (i - 1 > banque.salles.Count || (i - 1 == banque.salles.Count && banque.salleBoss == null)) return;
                    // La salle de la banque (ou celle du boss, en dernier) est posée seule, loin de l'étage ; les lutins arrivent juste derrière sa porte.
                    var modele = i - 1 < banque.salles.Count ? banque.salles[i - 1] : banque.salleBoss;
                    AmenerLesLutins(generateurChoisi.TesterSalle(modele));
                    Commencer($"Test : étage {etageChoisi.Numero}, {modele.NomSalle}");
                }
                else if (i - 1 < sallesEtage.Count)
                {
                    var salle = sallesEtage[i - 1];
                    // Entrée côté bas de la salle, déjà dans sa zone : le combat démarre tout de suite.
                    AmenerLesLutins(salle.transform.position + new Vector3(0f, 0.1f, -4f));
                    Commencer($"Test : étage {etageChoisi.Numero}, {salle.name}");
                }
                break;
        }
    }

    void Revenir()
    {
        if (ecran == Ecran.ChoixSalle) Aller(Ecran.ChoixEtage);
        else if (ecran == Ecran.ChoixEtage) Aller(Ecran.Titre);
    }

    void Aller(Ecran nouvel)
    {
        ecran = nouvel;
        choix = 0;
    }

    void Commencer(string test)
    {
        modeTest = test;
        ecran = Ecran.Jeu;
        Time.timeScale = 1f;
        GameEvents.RaiseRunStarted(); // le chrono de la partie démarre
    }

    // Les lutins déjà là (le joueur 1, et le 2 s'il a rejoint) sont posés côte à côte.
    static void AmenerLesLutins(Vector3 position)
    {
        var m = LutinsManager.Instance;
        if (m == null) return;
        int i = 0;
        foreach (var p in m.Players)
        {
            if (p == null) continue;
            var controller = p.GetComponent<LutinController>();
            if (controller != null) controller.Teleport(position + Vector3.right * 1.5f * i);
            i++;
        }
        var cam = Camera.main != null ? Camera.main.GetComponent<LutinCamera>() : null;
        if (cam != null) cam.Recentrer();
    }

    // Haut / bas : une ligne à la fois (il faut relâcher le stick entre deux lignes).
    void Deplacer(int n)
    {
        if (n <= 0) return;
        float v = Input.GetAxisRaw("P1_Vertical") + Input.GetAxisRaw("P2_Vertical");
        int dir = v > 0.5f ? -1 : v < -0.5f ? 1 : 0;
        if (Input.GetKeyDown(KeyCode.UpArrow)) dir = -1;
        else if (Input.GetKeyDown(KeyCode.DownArrow)) dir = 1;
        else if (dir == directionPrecedente) dir = 0;
        directionPrecedente = v > 0.5f ? -1 : v < -0.5f ? 1 : 0;
        if (dir != 0) choix = (choix + dir + n) % n;
    }

    static bool Valider() => Input.GetButtonDown("P1_B1") || Input.GetButtonDown("P2_B1") || Input.GetKeyDown(KeyCode.Return);
    static bool Retour() => Input.GetButtonDown("P1_B2") || Input.GetButtonDown("P2_B2") || Input.GetKeyDown(KeyCode.Escape);

    // ---------- Affichage ----------

    void Styles()
    {
        if (grand != null) return;
        grand = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        moyen = new GUIStyle(grand) { fontStyle = FontStyle.Normal };
        option = new GUIStyle(grand);
        petit = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
    }

    void OnGUI()
    {
        Styles();
        float k = Screen.height / 1080f;
        grand.fontSize = Mathf.RoundToInt(72 * k);
        moyen.fontSize = Mathf.RoundToInt(32 * k);
        option.fontSize = Mathf.RoundToInt(40 * k);
        petit.fontSize = Mathf.RoundToInt(24 * k);
        grand.normal.textColor = GameSettings.CouleurInterface; // couleur d'accent du back-office (Dev C)
        moyen.normal.textColor = petit.normal.textColor = Color.white;

        switch (ecran)
        {
            case Ecran.Titre:
                if (AttractMode.Instance != null && AttractMode.Instance.Actif) break; // l'attract mode est affiché
                Voile(0.75f);
                Centre(titreJeu, grand, -220f * k);
                Menu(k, -60f * k);
                Centre("Joueur 2 : Attaque à tout moment pour rejoindre", moyen, 300f * k);
                break;
            case Ecran.ChoixEtage:
                Voile(0.75f);
                Centre("Tester une salle : quel étage ?", grand, -260f * k);
                Menu(k, -120f * k);
                Centre("Attaque : choisir   ·   Esquive : retour", moyen, 380f * k);
                break;
            case Ecran.ChoixSalle:
                Voile(0.75f);
                Centre($"Étage {(etageChoisi != null ? etageChoisi.Numero : 0)} : quelle salle ?", grand, -300f * k);
                Menu(k, -180f * k);
                Centre("Attaque : jouer cette salle   ·   Esquive : retour", moyen, 420f * k);
                break;
            case Ecran.Jeu:
                Hud(k);
                break;
            case Ecran.Defaite:
                if (FinDePartie.EnCours) break; // l'écran de score est affiché
                Hud(k);
                Voile(0.6f);
                Centre("Les lutins sont tombés…", grand, -60f * k);
                Centre($"Temps : {Chrono()}   ·   Attaque pour recommencer", moyen, 40f * k);
                break;
            case Ecran.Victoire:
                if (FinDePartie.EnCours) break; // l'écran de score est affiché
                Hud(k);
                Voile(0.6f);
                Centre("L'étoile est sauvée !", grand, -60f * k);
                Centre($"Temps : {Chrono()}   ·   Attaque pour rejouer", moyen, 40f * k);
                break;
        }
    }

    // Liste des options, la ligne choisie en jaune. Un clic sur une ligne la valide.
    // Longue liste (banque de 20 salles) : on n'affiche que les lignes autour du choix.
    const int LignesVisibles = 10;
    void Menu(float k, float dy)
    {
        var lignes = Options();
        float h = 56f * k;
        int debut = lignes.Count <= LignesVisibles ? 0 : Mathf.Clamp(choix - LignesVisibles / 2, 0, lignes.Count - LignesVisibles);
        int fin = Mathf.Min(lignes.Count, debut + LignesVisibles);
        option.normal.textColor = new Color(1f, 1f, 1f, 0.5f);
        if (debut > 0) GUI.Label(new Rect(0f, Screen.height * 0.5f + dy - h * 0.8f, Screen.width, h), "▲", option);
        if (fin < lignes.Count) GUI.Label(new Rect(0f, Screen.height * 0.5f + dy + (fin - debut) * h - h * 0.2f, Screen.width, h), "▼", option);
        for (int i = debut; i < fin; i++)
        {
            bool actif = i == choix;
            option.normal.textColor = actif ? GameSettings.CouleurInterface : new Color(1f, 1f, 1f, 0.75f);
            var r = new Rect(0f, Screen.height * 0.5f + dy + (i - debut) * h, Screen.width, h);
            GUI.Label(r, actif ? $"▶  {lignes[i]}  ◀" : lignes[i], option);
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && r.Contains(ev.mousePosition))
            {
                choix = i;
                ev.Use();
                Activer(i);
                return;
            }
        }
    }

    void Hud(float k)
    {
        if (HudJeu.Instance != null)
        {
            // Le vrai HUD (Dev C) affiche les lutins, le chrono et le boss : il ne reste ici que le mode test.
            if (modeTest != null)
                GUI.Label(new Rect(20f * k, Screen.height - 50f * k, 800f * k, 40f * k), modeTest, petit);
            Seed(k);
            Fps(k);
            return;
        }
        Seed(k);
        Fps(k);
        var m = LutinsManager.Instance;
        if (m != null)
            for (int i = 0; i < m.Players.Count; i++)
                PanneauJoueur(m.Players[i], new Rect(20f * k + i * 380f * k, 20f * k, 360f * k, 120f * k), k);
        if (m == null || m.Players.Count < 2)
            GUI.Label(new Rect(400f * k, 30f * k, 600f * k, 40f * k), "J2 : Attaque pour rejoindre", petit);

        GUI.Label(new Rect(Screen.width - 220f * k, 20f * k, 200f * k, 40f * k), Chrono(), petit);
        if (modeTest != null)
            GUI.Label(new Rect(Screen.width - 620f * k, 60f * k, 600f * k, 40f * k), modeTest, petit);

        var boss = BossBase.Actuel;
        if (boss != null && !boss.EstMort)
        {
            float w = 800f * k, x = (Screen.width - w) * 0.5f, y = Screen.height - 80f * k;
            GUI.Label(new Rect(x, y - 36f * k, w, 34f * k), boss.NomAffiche, petit);
            Barre(new Rect(x, y, w, 24f * k), boss.Vie01, new Color(0.85f, 0.2f, 0.2f));
        }
    }

    // Images par seconde (moyenne sur une demi-seconde), en petit au-dessus de la seed : pour suivre les perfs.
    float fpsCumul, fps;
    int fpsImages;

    void MesurerFps()
    {
        fpsCumul += Time.unscaledDeltaTime;
        fpsImages++;
        if (fpsCumul < 0.5f) return;
        fps = fpsImages / fpsCumul;
        fpsCumul = 0f;
        fpsImages = 0;
    }

    void Fps(float k)
    {
        if (fps <= 0f) return;
        var avant = petit.normal.textColor;
        petit.normal.textColor = fps >= 55f ? new Color(0.6f, 1f, 0.6f, 0.8f) : fps >= 30f ? new Color(1f, 0.85f, 0.4f, 0.85f) : new Color(1f, 0.45f, 0.4f, 0.9f);
        GUI.Label(new Rect(Screen.width - 260f * k, Screen.height - 80f * k, 250f * k, 40f * k), $"{Mathf.RoundToInt(fps)} FPS", petit);
        petit.normal.textColor = avant;
    }

    // Seed de la partie (étages générés), en petit en bas à droite : pour rejouer ou signaler un étage.
    void Seed(float k)
    {
        if (GenerateurEtage.Tous.Count == 0) return;
        var avant = petit.normal.textColor;
        petit.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
        GUI.Label(new Rect(Screen.width - 260f * k, Screen.height - 46f * k, 250f * k, 40f * k), $"Seed {GenerateurEtage.Tous[0].Seed}", petit);
        petit.normal.textColor = avant;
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

    // Chrono de la partie en temps réel (ScoreDePartie) : il continue pendant le loot et chez le marchand.
    string Chrono() => ScoreDePartie.Instance != null ? ScoreDePartie.Instance.TempsTexte : "00:00";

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
