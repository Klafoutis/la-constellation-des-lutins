using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Menus du marchand (T27, T76). Le jeu est en pause ; seul le joueur qui a ouvert le menu choisit.
// En duo, chacun son tour : l'autre joueur attend que le menu soit fermé.
// Commandes : joystick haut / bas pour choisir, attaque pour valider, esquive pour revenir ou partir.
//
// - Étalage : choisir un des 3 objets proposés, puis l'objet donné en échange.
// - Dialogue : donner des objets au marchand contre de la vie, autant qu'on veut.
// Le chrono de Dev C continue (temps non mis à l'échelle). Interface provisoire, en attendant les maquettes (T47).
public class MenuMarchand : MonoBehaviour
{
    enum Mode { Etalage, ChoixDuDon, Dialogue }

    static MenuMarchand instance;
    public static bool EstOuvert => instance != null && instance.ouvert;

    public static void OuvrirEtalage(Etalage etalage, PlayerStats joueur)
    {
        if (EstOuvert || MenuLoot.EstOuvert) return;
        Instance().Ouvrir(Mode.Etalage, joueur, etalage, null);
    }

    public static void OuvrirDialogue(Marchand marchand, PlayerStats joueur)
    {
        if (EstOuvert || MenuLoot.EstOuvert) return;
        Instance().Ouvrir(Mode.Dialogue, joueur, null, marchand);
    }

    static MenuMarchand Instance()
    {
        if (instance == null)
        {
            instance = new GameObject("MenuMarchand").AddComponent<MenuMarchand>();
            instance.Construire();
        }
        return instance;
    }

    const int LignesVisibles = 8;
    static readonly Color Fond = new Color(0.09f, 0.1f, 0.2f, 0.94f);
    static readonly Color Or = new Color(0.95f, 0.75f, 0.25f);
    static readonly Color LigneNormale = new Color(1f, 1f, 1f, 0.06f);
    static readonly Color TexteClair = new Color(0.94f, 0.94f, 0.98f);
    static readonly Color TexteDoux = new Color(0.68f, 0.7f, 0.82f);
    static readonly Color TexteSombre = new Color(0.12f, 0.1f, 0.18f);

    // Interface
    GameObject panneau;
    TextMeshProUGUI titre, sousTitre, infos, message, aide;
    readonly Image[] fondsLignes = new Image[LignesVisibles];
    readonly TextMeshProUGUI[] textesLignes = new TextMeshProUGUI[LignesVisibles];

    // État
    bool ouvert;
    Mode mode;
    PlayerStats joueur;
    Etalage etalage;
    Marchand marchand;
    ItemData objetChoisi;                       // objet de l'étalage en attente d'échange
    readonly List<string> lignes = new List<string>();
    readonly List<ItemData> objetsDesLignes = new List<ItemData>(); // null = « Partir » / « Retour »
    int selection, decalage, frameOuverture;
    bool axeRelache;
    float timeScaleAvant = 1f;

    void Ouvrir(Mode m, PlayerStats j, Etalage e, Marchand mc)
    {
        joueur = j;
        etalage = e;
        marchand = mc;
        objetChoisi = null;
        message.text = "";
        frameOuverture = Time.frameCount;
        axeRelache = false;
        ouvert = true;
        timeScaleAvant = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        panneau.SetActive(true);
        Passer(m);
    }

    void Fermer()
    {
        ouvert = false;
        panneau.SetActive(false);
        Time.timeScale = timeScaleAvant;
        joueur = null;
    }

    void Passer(Mode m)
    {
        mode = m;
        selection = 0;
        decalage = 0;
        Remplir();
    }

    // Construit la liste du mode en cours.
    void Remplir()
    {
        lignes.Clear();
        objetsDesLignes.Clear();
        bool aDesObjets = joueur.Items.Count > 0;

        switch (mode)
        {
            case Mode.Etalage:
                titre.text = "L'étalage du marchand";
                sousTitre.text = aDesObjets ? "Choisis un objet à prendre" : "Tu n'as aucun objet à échanger";
                if (aDesObjets)
                {
                    var offre = etalage.OffrePour(joueur);
                    foreach (var it in offre) Ajouter(Description(it), it);
                    if (offre.Count == 0) sousTitre.text = "L'étalage est vide";
                }
                Ajouter("Partir", null);
                break;

            case Mode.ChoixDuDon:
                titre.text = $"Échanger contre « {objetChoisi.displayName} »";
                sousTitre.text = "Quel objet donnes-tu en échange ?";
                foreach (var it in joueur.Items) Ajouter(Description(it), it);
                Ajouter("Retour", null);
                break;

            case Mode.Dialogue:
                titre.text = "Le marchand";
                sousTitre.text = aDesObjets ? "Donne-moi un objet, je te rends de la vie" : "Tu n'as aucun objet à donner";
                foreach (var it in joueur.Items) Ajouter($"{Description(it)}   →   +{marchand.VieRendue(it):0} PV", it);
                Ajouter("Partir", null);
                break;
        }

        string max = GameSettings.MaxWeight > 0f ? $" / {GameSettings.MaxWeight:0.#}" : "";
        infos.text = $"Joueur {joueur.PlayerIndex}   ·   vie {joueur.Health:0}/{joueur.MaxHealth:0}   ·   poids {joueur.TotalWeight:0.#}{max} ({MenuLoot.NomPalier(joueur.Tier)})";
        selection = Mathf.Clamp(selection, 0, lignes.Count - 1);
        Afficher();
    }

    void Ajouter(string texte, ItemData item)
    {
        lignes.Add(texte);
        objetsDesLignes.Add(item);
    }

    static string Description(ItemData it) => $"{it.displayName}   ·   poids {it.weight:0.#}   ·   {MenuLoot.Capacite(it)}";

    void Update()
    {
        if (!ouvert) return;
        if (joueur == null) { Fermer(); return; }
        if (Time.frameCount == frameOuverture) return; // l'appui qui a ouvert le menu ne valide pas

        string p = "P" + joueur.PlayerIndex;
        float y = Input.GetAxisRaw(p + "_Vertical");
        if (Mathf.Abs(y) < 0.5f) axeRelache = true;
        else if (axeRelache)
        {
            axeRelache = false;
            selection = (selection + (y > 0f ? -1 : 1) + lignes.Count) % lignes.Count; // haut = ligne du dessus
            Afficher();
            SonsDuJeu.Jouer(Son.MenuDeplacer);
        }

        if (Input.GetButtonDown(p + "_B1")) Valider();
        else if (Input.GetButtonDown(p + "_B2")) { SonsDuJeu.Jouer(Son.MenuAnnuler); Retour(); }
    }

    void Valider()
    {
        var item = objetsDesLignes[selection];
        // Échange ou don fait : jingle du marchand ; sinon simple validation.
        bool transaction = item != null && mode != Mode.Etalage;
        SonsDuJeu.Jouer(transaction ? Son.Echange : Son.MenuValider);
        switch (mode)
        {
            case Mode.Etalage:
                if (item == null) { Fermer(); return; }
                objetChoisi = item;
                Passer(Mode.ChoixDuDon);
                break;

            case Mode.ChoixDuDon:
                if (item == null) { Passer(Mode.Etalage); return; }
                etalage.Echanger(joueur, objetChoisi, item);
                message.text = $"Échange fait : « {item.displayName} » contre « {objetChoisi.displayName} »";
                objetChoisi = null;
                Passer(Mode.Etalage);
                break;

            case Mode.Dialogue:
                if (item == null) { Fermer(); return; }
                float vie = marchand.VieRendue(item);
                marchand.Donner(joueur, item);
                message.text = $"« {item.displayName} » donné : +{vie:0} PV";
                Remplir();
                break;
        }
    }

    void Retour()
    {
        if (mode == Mode.ChoixDuDon) Passer(Mode.Etalage);
        else Fermer();
    }

    // Affiche les lignes visibles ; la liste défile si elle est plus longue que l'écran.
    void Afficher()
    {
        if (selection < decalage) decalage = selection;
        if (selection >= decalage + LignesVisibles) decalage = selection - LignesVisibles + 1;
        for (int i = 0; i < LignesVisibles; i++)
        {
            int index = decalage + i;
            bool visible = index < lignes.Count;
            fondsLignes[i].gameObject.SetActive(visible);
            if (!visible) continue;
            bool actif = index == selection;
            textesLignes[i].text = lignes[index];
            fondsLignes[i].color = actif ? Or : LigneNormale;
            textesLignes[i].color = actif ? TexteSombre : TexteClair;
        }
    }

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

        panneau = Bloc("Panneau", transform, Vector2.zero, new Vector2(1000f, 760f), Fond);
        titre = Texte("Titre", panneau.transform, new Vector2(0f, 330f), 42, TexteClair, FontStyles.Bold);
        sousTitre = Texte("SousTitre", panneau.transform, new Vector2(0f, 280f), 26, Or, FontStyles.Normal);
        infos = Texte("Infos", panneau.transform, new Vector2(0f, 238f), 22, TexteDoux, FontStyles.Normal);

        for (int i = 0; i < LignesVisibles; i++)
        {
            var ligne = Bloc("Ligne " + i, panneau.transform, new Vector2(0f, 175f - i * 58f), new Vector2(900f, 50f), LigneNormale);
            fondsLignes[i] = ligne.GetComponent<Image>();
            textesLignes[i] = Texte("Texte", ligne.transform, Vector2.zero, 24, TexteClair, FontStyles.Normal);
            textesLignes[i].rectTransform.sizeDelta = new Vector2(860f, 46f);
        }

        message = Texte("Message", panneau.transform, new Vector2(0f, -305f), 24, Or, FontStyles.Bold);
        aide = Texte("Aide", panneau.transform, new Vector2(0f, -350f), 20, TexteDoux, FontStyles.Normal);
        aide.text = "Joystick : choisir   ·   Attaque : valider   ·   Esquive : retour / partir";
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
        rt.sizeDelta = new Vector2(940f, taille * 1.4f);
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
