using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Menu « Prendre / Laisser » du loot (T25).
// - Met la partie en pause pour les deux joueurs (timeScale = 0). Le chrono de Dev C continue,
//   car il compte en temps non mis à l'échelle. Ce menu fonctionne lui aussi pendant la pause.
// - Seul le joueur qui a ouvert le menu choisit : joystick gauche / droite, attaque pour valider,
//   esquive pour laisser (annulation).
// - Affiche le poids et la capacité de l'objet, et le poids après l'avoir pris (palier compris).
// Interface provisoire construite par le code, en attendant les maquettes de la créa (T47).
public class MenuLoot : MonoBehaviour
{
    static MenuLoot instance;

    public static bool EstOuvert => instance != null && instance.ouvert;

    public static void Ouvrir(ObjetAuSol objet, PlayerStats joueur)
    {
        if (objet == null || joueur == null || EstOuvert) return;
        if (instance == null)
        {
            instance = new GameObject("MenuLoot").AddComponent<MenuLoot>();
            instance.Construire();
        }
        instance.Afficher(objet, joueur);
    }

    static readonly Color Fond = new Color(0.09f, 0.1f, 0.2f, 0.94f);
    static readonly Color Or = new Color(0.95f, 0.75f, 0.25f);
    static readonly Color OptionNormale = new Color(1f, 1f, 1f, 0.08f);
    static readonly Color TexteClair = new Color(0.94f, 0.94f, 0.98f);
    static readonly Color TexteDoux = new Color(0.68f, 0.7f, 0.82f);
    static readonly Color TexteSombre = new Color(0.12f, 0.1f, 0.18f);

    GameObject panneau;
    TextMeshProUGUI titreJoueur, nom, infos, apres;
    Image icone;
    Image[] fonds = new Image[2];
    TextMeshProUGUI[] libelles = new TextMeshProUGUI[2];

    bool ouvert;
    ObjetAuSol objet;
    PlayerStats joueur;
    int choix;              // 0 = Prendre, 1 = Laisser
    int frameOuverture;
    bool axeRelache;
    float timeScaleAvant = 1f;

    void Afficher(ObjetAuSol o, PlayerStats j)
    {
        objet = o;
        joueur = j;
        choix = 0;
        frameOuverture = Time.frameCount;
        axeRelache = false;
        ouvert = true;

        var item = o.Objet;
        titreJoueur.text = $"Joueur {j.PlayerIndex}";
        nom.text = item.displayName;
        infos.text = $"Poids {item.weight:0.#}   ·   {Capacite(item)}";
        float total = j.TotalWeight + item.weight;
        var palier = j.Settings.TierFor(total);
        string max = GameSettings.MaxWeight > 0f ? $" / {GameSettings.MaxWeight:0.#}" : "";
        string surcharge = GameSettings.MaxWeight > 0f && total > GameSettings.MaxWeight ? " · surchargé, encore plus lent" : "";
        apres.text = $"Après : poids {total:0.#}{max} · {NomPalier(palier)}{surcharge}";
        icone.sprite = item.icon;
        icone.gameObject.SetActive(item.icon != null);
        MettreAJourChoix();

        timeScaleAvant = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f; // pause pour les deux joueurs
        panneau.SetActive(true);
    }

    void Fermer(bool prendre)
    {
        ouvert = false;
        panneau.SetActive(false);
        Time.timeScale = timeScaleAvant;
        if (prendre && objet != null) objet.Ramasser(joueur);
        objet = null;
        joueur = null;
    }

    void Update()
    {
        if (!ouvert) return;
        if (objet == null || joueur == null) { Fermer(false); return; }
        if (Time.frameCount == frameOuverture) return; // l'appui qui a ouvert le menu ne valide pas

        string p = "P" + joueur.PlayerIndex;
        float x = Input.GetAxisRaw(p + "_Horizontal");
        if (Mathf.Abs(x) < 0.5f) axeRelache = true;
        else if (axeRelache)
        {
            choix = x < 0f ? 0 : 1;   // gauche = Prendre, droite = Laisser
            axeRelache = false;
            MettreAJourChoix();
        }

        if (Input.GetButtonDown(p + "_B1")) Fermer(choix == 0);
        else if (Input.GetButtonDown(p + "_B2")) Fermer(false); // esquive = annuler = laisser
    }

    void MettreAJourChoix()
    {
        for (int i = 0; i < 2; i++)
        {
            bool actif = i == choix;
            fonds[i].color = actif ? Or : OptionNormale;
            libelles[i].color = actif ? TexteSombre : TexteClair;
        }
    }

    public static string Capacite(ItemData item)
    {
        float v = item.effectValue;
        switch (item.effect)
        {
            case ItemEffect.MaxHealth: return $"+{v:0} vie max";
            case ItemEffect.AttackDamage: return $"+{v:0} dégâts";
            case ItemEffect.AttackSpeed: return $"+{v * 100f:0} % vitesse d'attaque";
            case ItemEffect.FireDamage: return $"Feu +{v:0}";
            default: return "Aucune capacité";
        }
    }

    public static string NomPalier(WeightTier t) =>
        t == WeightTier.Lourd ? "lourd" : t == WeightTier.Normal ? "normal" : "léger";

    // ---------- Construction de l'interface ----------

    void Construire()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        panneau = Bloc("Panneau", transform, Vector2.zero, new Vector2(760f, 440f), Fond);

        titreJoueur = Texte("Joueur", panneau.transform, new Vector2(0f, 180f), 26, Or, FontStyles.Bold);
        icone = Bloc("Icone", panneau.transform, new Vector2(0f, 100f), new Vector2(96f, 96f), Color.white).GetComponent<Image>();
        icone.preserveAspect = true;
        nom = Texte("Nom", panneau.transform, new Vector2(0f, 30f), 48, TexteClair, FontStyles.Bold);
        infos = Texte("Infos", panneau.transform, new Vector2(0f, -25f), 30, TexteClair, FontStyles.Normal);
        apres = Texte("Apres", panneau.transform, new Vector2(0f, -68f), 24, TexteDoux, FontStyles.Normal);

        string[] noms = { "Prendre", "Laisser" };
        for (int i = 0; i < 2; i++)
        {
            var option = Bloc(noms[i], panneau.transform, new Vector2(i == 0 ? -150f : 150f, -135f), new Vector2(240f, 64f), OptionNormale);
            fonds[i] = option.GetComponent<Image>();
            libelles[i] = Texte("Libelle", option.transform, Vector2.zero, 32, TexteClair, FontStyles.Bold);
            libelles[i].text = noms[i];
        }

        var aide = Texte("Aide", panneau.transform, new Vector2(0f, -195f), 20, TexteDoux, FontStyles.Normal);
        aide.text = "Joystick : choisir   ·   Attaque : valider   ·   Esquive : laisser";

        panneau.SetActive(false);
    }

    static GameObject Bloc(string nomObjet, Transform parent, Vector2 position, Vector2 taille, Color couleur)
    {
        var go = new GameObject(nomObjet, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = position;
        rt.sizeDelta = taille;
        go.GetComponent<Image>().color = couleur;
        return go;
    }

    static TextMeshProUGUI Texte(string nomObjet, Transform parent, Vector2 position, float taille, Color couleur, FontStyles style)
    {
        var go = new GameObject(nomObjet, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(720f, taille * 1.4f);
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
