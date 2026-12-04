using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Lien entre le jeu et le site du VPS (T62, T63).
// - L'adresse de l'API et sa clé sont dans « config-vps.json », à côté de index.html sur la borne,
//   jamais dans le dépôt : { "url": "https://…/api/", "cle": "…" }.
//   Sans ce fichier, le jeu marche normalement, sans le site (réglages par défaut).
// - Sur la borne, le jeu passe par le proxy d'Anatidae (http://localhost:3000/proxy?url=…) :
//   le navigateur bloquerait un appel direct vers le VPS (CORS).
// - Au lancement et à chaque nouvelle partie : lit la difficulté et le poids maximum du back-office.
// - Début de partie, fin de partie (salle atteinte, temps à part) et score avec le nom : envoyés au site.
public class ServeurDuJeu : MonoBehaviour
{
    public static ServeurDuJeu Instance { get; private set; }

    [SerializeField] string fichierConfig = "config-vps.json";
    [SerializeField] float delaiMax = 8f;

    [Serializable] class Config { public string url; public string cle; }
    [Serializable] class Parametres
    {
        public float difficulte = 1f; public float poidsMax = 25f;
        public string couleurLutin1, couleurLutin2, couleurLumiere, couleurInterface; // #RRGGBB
    }
    [Serializable] class Debut { public string cle; public int joueurs; }
    [Serializable] class Fin { public string cle; public bool victoire; public int temps; public int etage; public int salle; public int salles; }
    [Serializable] class Score { public string cle; public string nom; public int points; public int temps; public int etage; public int salle; }

    Config config;
    bool configLue;

    public bool Disponible => config != null;

    public static ServeurDuJeu Assurer(GameObject hote)
    {
        if (Instance != null) return Instance;
        return hote.AddComponent<ServeurDuJeu>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        CouleursDuJeu.Assurer(gameObject); // lumière de la tour réglée depuis le back-office
    }

    void OnEnable()
    {
        GameEvents.RunStarted += PartieCommencee;
        GameEvents.RunLost += PartiePerdue;
        GameEvents.RunWon += PartieGagnee;
    }

    void OnDisable()
    {
        GameEvents.RunStarted -= PartieCommencee;
        GameEvents.RunLost -= PartiePerdue;
        GameEvents.RunWon -= PartieGagnee;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    IEnumerator Start()
    {
        yield return LireConfig();
        if (Disponible) yield return LireParametres();
    }

    // ---------- Événements du jeu ----------

    void PartieCommencee()
    {
        StartCoroutine(Commencer());
    }

    IEnumerator Commencer()
    {
        if (!configLue) yield return LireConfig();
        if (!Disponible) yield break;
        yield return LireParametres(); // un réglage changé dans le back-office vaut pour la partie suivante
        var m = LutinsManager.Instance;
        yield return Envoyer("debut", JsonUtility.ToJson(new Debut { cle = config.cle, joueurs = m != null && m.IsDuo ? 2 : 1 }));
    }

    void PartiePerdue() => StartCoroutine(Terminer(false));
    void PartieGagnee() => StartCoroutine(Terminer(true));

    IEnumerator Terminer(bool victoire)
    {
        yield return null; // le chrono (ScoreDePartie) s'arrête sur le même événement
        var s = ScoreDePartie.Instance;
        if (!Disponible || s == null) yield break;
        yield return Envoyer("fin", JsonUtility.ToJson(new Fin
        {
            cle = config.cle,
            victoire = victoire,
            temps = Mathf.FloorToInt(s.Chrono),
            etage = s.Etage,
            salle = s.Salle,
            salles = s.SallesFranchies,
        }));
    }

    // Appelé par l'écran de fin quand le joueur valide son nom (en plus du classement de la borne).
    public void EnvoyerScore(string nom, int points)
    {
        var s = ScoreDePartie.Instance;
        if (!Disponible || s == null) return;
        StartCoroutine(Envoyer("score", JsonUtility.ToJson(new Score
        {
            cle = config.cle,
            nom = nom,
            points = points,
            temps = Mathf.FloorToInt(s.Chrono),
            etage = s.Etage,
            salle = s.Salle,
        })));
    }

    // ---------- Réseau ----------

    IEnumerator LireConfig()
    {
        if (configLue) yield break;
        configLue = true;
        string adresse = AdresseConfig();
        if (string.IsNullOrEmpty(adresse)) yield break;

        using (var req = UnityWebRequest.Get(adresse))
        {
            req.timeout = Mathf.CeilToInt(delaiMax);
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.Log("Site du jeu : pas de " + fichierConfig + ", le jeu tourne sans le site");
                yield break;
            }
            try
            {
                var c = JsonUtility.FromJson<Config>(req.downloadHandler.text);
                if (c != null && !string.IsNullOrEmpty(c.url) && !string.IsNullOrEmpty(c.cle)) config = c;
                else Debug.LogWarning("Site du jeu : " + fichierConfig + " incomplet (url et cle attendues)");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Site du jeu : " + fichierConfig + " illisible (" + e.Message + ")");
            }
        }
    }

    IEnumerator LireParametres()
    {
        using (var req = UnityWebRequest.Get(Adresse("parametres")))
        {
            req.timeout = Mathf.CeilToInt(delaiMax);
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("Site du jeu : réglages non lus (" + req.error + ")");
                yield break;
            }
            Parametres p;
            try { p = JsonUtility.FromJson<Parametres>(req.downloadHandler.text); }
            catch (Exception) { Debug.LogWarning("Site du jeu : réponse illisible pour les réglages"); yield break; }
            if (p == null) yield break;

            GameSettings.Difficulty = Mathf.Clamp(p.difficulte, 0.5f, 2f);
            GameSettings.MaxWeight = Mathf.Clamp(p.poidsMax, 5f, 100f);
            Ennemi.AppliquerDifficulte();
            // Une couleur absente ou mal écrite garde sa valeur actuelle.
            LireCouleur(p.couleurLutin1, ref GameSettings.CouleurLutin1);
            LireCouleur(p.couleurLutin2, ref GameSettings.CouleurLutin2);
            LireCouleur(p.couleurLumiere, ref GameSettings.CouleurLumiere);
            LireCouleur(p.couleurInterface, ref GameSettings.CouleurInterface);
            GameSettings.RaiseChanged(); // lutins, lumière et écrans prennent les nouvelles couleurs
            Debug.Log($"Site du jeu : difficulté {GameSettings.Difficulty}, poids maximum {GameSettings.MaxWeight}, " +
                      $"couleurs {p.couleurLutin1} {p.couleurLutin2} {p.couleurLumiere} {p.couleurInterface}");
        }
    }

    static void LireCouleur(string hex, ref Color couleur)
    {
        if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c)) couleur = c;
    }

    IEnumerator Envoyer(string action, string json)
    {
        using (var req = new UnityWebRequest(Adresse(action), "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = Mathf.CeilToInt(delaiMax);
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success || !req.downloadHandler.text.Contains("\"ok\""))
                Debug.LogWarning($"Site du jeu : « {action} » non enregistré ({req.error} {req.downloadHandler.text})");
        }
    }

    // Adresse d'une action de l'API, à travers le proxy d'Anatidae dans le navigateur.
    string Adresse(string action)
    {
        string api = config.url + (config.url.Contains("?") ? "&" : "?") + "action=" + action;
#if UNITY_WEBGL && !UNITY_EDITOR
        string page = Application.absoluteURL;
        var uri = new Uri(page);
        return uri.GetLeftPart(UriPartial.Authority) + "/proxy?url=" + Uri.EscapeDataString(api);
#else
        return api; // dans l'éditeur, pas de CORS : appel direct
#endif
    }

    string AdresseConfig()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        string page = Application.absoluteURL;
        if (string.IsNullOrEmpty(page)) return null;
        int fin = page.IndexOfAny(new[] { '?', '#' });
        if (fin >= 0) page = page.Substring(0, fin);
        return page.Substring(0, page.LastIndexOf('/') + 1) + fichierConfig;
#else
        // Dans l'éditeur : le fichier du dossier du jeu d'Anatidae en local (hors dépôt).
        string chemin = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../anatidae-arcade/public/tourdesetoiles", fichierConfig));
        return System.IO.File.Exists(chemin) ? new Uri(chemin).AbsoluteUri : null;
#endif
    }
}
