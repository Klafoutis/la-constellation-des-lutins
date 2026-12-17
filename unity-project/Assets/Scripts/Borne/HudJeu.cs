using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD de la partie (T41) : santé et bonus actifs, « sans surcharger l'écran » (GDD, brief Dev C).
// - Un panneau par lutin : joueur 1 en haut à gauche, joueur 2 en haut à droite.
//   Nom dans la couleur du lutin (back-office), vie, armure (si le lutin en porte), palier de poids
//   (léger / normal / lourd, lisible sans chiffres) et objets portés.
// - Sans joueur 2 : « Joueur 2 · Attaque pour rejoindre » à sa place.
// - En haut au centre : chrono (temps réel, ScoreDePartie) et étage.
// - En bas au centre : vie du boss pendant son combat.
// Caché sur l'écran titre et ses menus (MenuAffiche, renseigné par l'écran de la démo), pendant l'attract mode
// et l'écran de fin. Les menus de loot et du marchand (ordre 100) passent par-dessus.
// Interface provisoire, construite dans le code, en attendant les maquettes de la créa (T47) :
// les objets n'ont pas encore d'icônes, ils sont montrés par des pastilles de la couleur de leur catégorie.
public class HudJeu : MonoBehaviour
{
    public static HudJeu Instance { get; private set; }

    // Vrai pendant l'écran titre et les menus de la démo : le HUD est caché.
    public static bool MenuAffiche { get; set; }

    const int PastillesMax = 10; // au-delà : « +N »

    Canvas canvas;
    readonly Panneau[] panneaux = new Panneau[2];
    TextMeshProUGUI invitationJ2, chrono, etage;
    GameObject boss;
    RectTransform remplissageBoss, traineeBoss;
    TextMeshProUGUI titreBoss;
    Image imageBoss;
    readonly List<Image> seuilsBoss = new List<Image>();
    BossBase bossSuivi;
    float vieAffichee = 1f, vieTrainee = 1f, traineeAttend, secousseBoss, flashPhase;
    int dernierePhase = -1;
    static readonly Color RougeBoss = new Color(0.85f, 0.2f, 0.2f);
    static readonly Color OrSeuil = new Color(1f, 0.82f, 0.35f);
    string dernierNomBoss;
    string dernierChrono;
    int dernierEtage = -1;

    // Tuto du début de partie : rappel des deux boutons sur les côtés, pendant 2 minutes de jeu (hors pauses).
    const float DureeTuto = 120f, FonduTuto = 2f;
    readonly GameObject[] tuto = new GameObject[2];
    readonly CanvasGroup[] groupesTuto = new CanvasGroup[2];
    float tempsTuto;

    public static HudJeu Assurer(GameObject hote)
    {
        if (Instance != null) return Instance;
        return hote.AddComponent<HudJeu>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        Construire();
    }

    void OnEnable() => GameEvents.RunStarted += NouvellePartie;

    void OnDisable() => GameEvents.RunStarted -= NouvellePartie;

    void NouvellePartie() => tempsTuto = 0f;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void LateUpdate()
    {
        var m = LutinsManager.Instance;
        bool attract = AttractMode.Instance != null && AttractMode.Instance.Actif;
        bool visible = !MenuAffiche && !attract && !FinDePartie.EnCours && m != null && m.Players.Count > 0;
        canvas.enabled = visible;
        if (!visible) return;

        for (int i = 0; i < panneaux.Length; i++)
            panneaux[i].Mettre(i < m.Players.Count ? m.Players[i] : null);

        // Invitation du joueur 2, qui pulse doucement.
        bool seul = m.Players.Count < 2;
        invitationJ2.gameObject.SetActive(seul);
        if (seul)
        {
            var c = GameSettings.CouleurLutin2;
            c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2f));
            invitationJ2.color = c;
        }

        var s = ScoreDePartie.Instance;
        string t = s != null ? s.TempsTexte : "00:00";
        if (t != dernierChrono) { dernierChrono = t; chrono.text = t; }
        chrono.color = GameSettings.CouleurInterface;
        int e = s != null ? s.Etage : 1;
        if (e != dernierEtage) { dernierEtage = e; etage.text = $"Étage {e}"; }

        MettreTuto(m);

        var b = BossBase.Actuel;
        bool combatBoss = b != null && !b.EstMort;
        boss.SetActive(combatBoss);
        if (combatBoss) MettreBoss(b);
    }

    // Temps de jeu = temps à l'échelle du jeu : il s'arrête pendant les menus de loot et du marchand.
    void MettreTuto(LutinsManager m)
    {
        tempsTuto += Time.deltaTime;
        float reste = DureeTuto - tempsTuto;
        for (int i = 0; i < tuto.Length; i++)
        {
            bool actif = reste > 0f && i < m.Players.Count;
            tuto[i].SetActive(actif);
            if (actif) groupesTuto[i].alpha = Mathf.Clamp01(reste / FonduTuto) * 0.9f;
        }
    }

    // Jauge du boss : traînée claire qui rattrape la vie après un instant, secousse à chaque coup, encoches aux
    // seuils des phases (Roman, 16/12) et éclat doré quand une phase tombe.
    void MettreBoss(BossBase b)
    {
        float dt = Time.unscaledDeltaTime;
        float v = b.Vie01;
        if (b != bossSuivi)
        {
            bossSuivi = b;
            vieAffichee = vieTrainee = v;
            dernierePhase = -1;
            PlacerSeuils(b.SeuilsPhases);
        }
        if (v < vieAffichee - 0.0001f)
        {
            secousseBoss = Mathf.Min(1f, secousseBoss + 0.35f + (vieAffichee - v) * 8f);
            traineeAttend = 0.45f;
        }
        vieAffichee = v;
        if (traineeAttend > 0f) traineeAttend -= dt;
        else vieTrainee = Mathf.MoveTowards(vieTrainee, v, dt * Mathf.Max(0.12f, (vieTrainee - v) * 3f));
        if (vieTrainee < v) vieTrainee = v;
        remplissageBoss.anchorMax = new Vector2(v, 1f);
        traineeBoss.anchorMax = new Vector2(vieTrainee, 1f);

        secousseBoss = Mathf.Max(0f, secousseBoss - dt * 4f);
        var rt = (RectTransform)boss.transform;
        float s = secousseBoss * secousseBoss * 9f;
        rt.anchoredPosition = new Vector2(Random.Range(-s, s), 48f + Random.Range(-s, s) * 0.6f);

        var seuils = b.SeuilsPhases;
        int phase = b.PhaseActuelle;
        if (phase != dernierePhase)
        {
            if (dernierePhase >= 0 && phase > dernierePhase) flashPhase = 1f;
            dernierePhase = phase;
            for (int i = 0; i < seuilsBoss.Count; i++)
                seuilsBoss[i].color = i < phase ? new Color(1f, 1f, 1f, 0.25f) : OrSeuil;
        }
        flashPhase = Mathf.Max(0f, flashPhase - dt * 1.5f);
        imageBoss.color = Color.Lerp(RougeBoss, OrSeuil, flashPhase);
        if (flashPhase > 0f) rt.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(flashPhase * Mathf.PI));
        else rt.localScale = Vector3.one;
        if (b.NomAffiche != dernierNomBoss) { dernierNomBoss = b.NomAffiche; titreBoss.text = dernierNomBoss; }
    }

    void PlacerSeuils(float[] seuils)
    {
        int n = seuils != null ? seuils.Length : 0;
        var fond = (RectTransform)remplissageBoss.parent;
        while (seuilsBoss.Count < n)
        {
            var img = Carre(fond, "SeuilPhase", OrSeuil);
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
            r.sizeDelta = new Vector2(5f, 34f);
            var losange = Carre(r, "Losange", Color.white).rectTransform;
            losange.anchorMin = losange.anchorMax = new Vector2(0.5f, 1f);
            losange.sizeDelta = new Vector2(11f, 11f);
            losange.anchoredPosition = new Vector2(0f, 2f);
            losange.localRotation = Quaternion.Euler(0f, 0f, 45f);
            seuilsBoss.Add(img);
        }
        for (int i = 0; i < seuilsBoss.Count; i++)
        {
            bool actif = i < n;
            seuilsBoss[i].gameObject.SetActive(actif);
            if (!actif) continue;
            var r = seuilsBoss[i].rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(seuils[i], 0.5f);
            r.anchoredPosition = Vector2.zero;
            r.SetAsLastSibling();
        }
    }

    // ---------- Panneau d'un lutin ----------

    class Panneau
    {
        public GameObject racine;
        public Image bordure;
        public TextMeshProUGUI nom, etat, texteVie, palier;
        public RectTransform vie, armure, poids;
        public GameObject barreArmure;
        public Image remplissagePoids;
        public RectTransform seuilNormal, seuilLourd;
        public RectTransform objets;
        public TextMeshProUGUI plus;
        public readonly List<Pastille> pastilles = new List<Pastille>();

        PlayerStats lutin;
        string signatureObjets;
        float derniereVie = -1f, derniereVieMax = -1f;

        public void Mettre(PlayerStats p)
        {
            racine.SetActive(p != null);
            if (p == null) { lutin = null; return; }
            if (p != lutin) { lutin = p; signatureObjets = null; derniereVie = -1f; nom.text = $"Lutin {p.PlayerIndex}"; }

            var couleur = GameSettings.CouleurLutin(p.PlayerIndex);
            nom.color = couleur;
            bordure.color = couleur;
            etat.gameObject.SetActive(p.IsDead);

            // Vie
            float max = p.MaxHealth;
            vie.anchorMax = new Vector2(Mathf.Clamp01(p.Health / max), 1f);
            if (!Mathf.Approximately(p.Health, derniereVie) || !Mathf.Approximately(max, derniereVieMax))
            {
                derniereVie = p.Health; derniereVieMax = max;
                texteVie.text = $"{Mathf.CeilToInt(p.Health)} / {Mathf.CeilToInt(max)}";
            }

            // Armure : seulement si le lutin en porte.
            bool aArmure = p.MaxArmor > 0f;
            barreArmure.SetActive(aArmure);
            if (aArmure) armure.anchorMax = new Vector2(Mathf.Clamp01(p.Armor / p.MaxArmor), 1f);

            // Poids : la barre va de 0 au poids maximum du back-office, avec les seuils des paliers.
            var reglages = p.Settings;
            float plein = GameSettings.MaxWeight > 0f ? GameSettings.MaxWeight : Mathf.Max(reglages.lourdFrom * 1.5f, 1f);
            poids.anchorMax = new Vector2(Mathf.Clamp01(p.TotalWeight / plein), 1f);
            seuilNormal.anchorMin = seuilNormal.anchorMax = new Vector2(Mathf.Clamp01(reglages.normalFrom / plein), 0.5f);
            seuilLourd.anchorMin = seuilLourd.anchorMax = new Vector2(Mathf.Clamp01(reglages.lourdFrom / plein), 0.5f);
            bool surcharge = GameSettings.MaxWeight > 0f && p.TotalWeight > GameSettings.MaxWeight;
            var tier = p.Tier;
            Color cp = surcharge ? CouleurSurcharge : tier == WeightTier.Lourd ? CouleurLourd : tier == WeightTier.Normal ? CouleurNormal : CouleurLeger;
            remplissagePoids.color = cp;
            palier.color = cp;
            palier.text = surcharge ? "Surchargé" : tier == WeightTier.Lourd ? "Lourd" : tier == WeightTier.Normal ? "Normal" : "Léger";

            MettreObjets(p);
        }

        // Objets portés, regroupés (« ×2 ») dans l'ordre où ils ont été pris.
        void MettreObjets(PlayerStats p)
        {
            var sb = new StringBuilder();
            foreach (var it in p.Items) if (it != null) sb.Append(it.GetInstanceID()).Append(',');
            string sig = sb.ToString();
            if (sig == signatureObjets) return;
            signatureObjets = sig;

            var groupes = new List<KeyValuePair<ItemData, int>>();
            foreach (var it in p.Items)
            {
                if (it == null) continue;
                int k = groupes.FindIndex(g => g.Key == it);
                if (k >= 0) groupes[k] = new KeyValuePair<ItemData, int>(it, groupes[k].Value + 1);
                else groupes.Add(new KeyValuePair<ItemData, int>(it, 1));
            }

            int visibles = groupes.Count > PastillesMax ? PastillesMax - 1 : groupes.Count;
            for (int i = 0; i < pastilles.Count; i++)
            {
                bool active = i < visibles;
                pastilles[i].racine.SetActive(active);
                if (active) pastilles[i].Mettre(groupes[i].Key, groupes[i].Value);
            }
            int reste = groupes.Count - visibles;
            plus.gameObject.SetActive(reste > 0);
            if (reste > 0)
            {
                plus.text = $"+{reste}";
                ((RectTransform)plus.transform).anchoredPosition = new Vector2(visibles * EcartPastille, 0f);
            }
        }
    }

    class Pastille
    {
        public GameObject racine;
        public Image fond, icone;
        public TextMeshProUGUI lettres, nombre;

        public void Mettre(ItemData item, int n)
        {
            bool aIcone = item.icon != null;
            icone.gameObject.SetActive(aIcone);
            if (aIcone) icone.sprite = item.icon;
            fond.color = CouleurCategorie(item.categorie);
            lettres.gameObject.SetActive(!aIcone);
            lettres.text = Initiales(item.displayName);
            nombre.gameObject.SetActive(n > 1);
            nombre.text = $"×{n}";
        }
    }

    static readonly Color CouleurLeger = new Color(0.45f, 0.85f, 0.55f);
    static readonly Color CouleurNormal = new Color(0.95f, 0.8f, 0.3f);
    static readonly Color CouleurLourd = new Color(0.95f, 0.5f, 0.25f);
    static readonly Color CouleurSurcharge = new Color(0.95f, 0.25f, 0.25f);
    const float EcartPastille = 38f;

    static Color CouleurCategorie(BonusCategorie c)
    {
        switch (c)
        {
            case BonusCategorie.Arme: return new Color(0.78f, 0.32f, 0.28f);
            case BonusCategorie.Attaque: return new Color(0.86f, 0.52f, 0.2f);
            case BonusCategorie.Defense: return new Color(0.38f, 0.52f, 0.72f);
            case BonusCategorie.Mobilite: return new Color(0.3f, 0.66f, 0.4f);
            case BonusCategorie.Esquive: return new Color(0.25f, 0.65f, 0.72f);
            case BonusCategorie.Elementaire: return new Color(0.58f, 0.36f, 0.78f);
            case BonusCategorie.Soin: return new Color(0.86f, 0.42f, 0.6f);
            case BonusCategorie.Compagnon: return new Color(0.78f, 0.66f, 0.25f);
            default: return new Color(0.5f, 0.5f, 0.58f);
        }
    }

    // « Plume rouge » → « PR », « Casque » → « Ca », « Couronne de pierre de lune » → « CP ».
    static string Initiales(string nom)
    {
        if (string.IsNullOrEmpty(nom)) return "?";
        var mots = new List<string>();
        foreach (var m in nom.Split(' ', '\'', '’', '-'))
            if (m.Length > 2) mots.Add(m);
        if (mots.Count >= 2) return char.ToUpper(mots[0][0]).ToString() + char.ToUpper(mots[1][0]);
        string seul = mots.Count == 1 ? mots[0] : nom.Trim();
        return seul.Length >= 2 ? char.ToUpper(seul[0]) + seul.Substring(1, 1).ToLower() : seul.ToUpper();
    }

    // ---------- Construction de l'interface ----------

    void Construire()
    {
        var go = new GameObject("HUD (interface)");
        go.transform.SetParent(transform, false);
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50; // sous les menus de loot et du marchand (100) et les écrans de la borne
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var racine = (RectTransform)go.transform;

        panneaux[0] = ConstruirePanneau(racine, false);
        panneaux[1] = ConstruirePanneau(racine, true);

        invitationJ2 = Texte(racine, "Joueur 2\nAttaque pour rejoindre", 26, TextAlignmentOptions.TopRight, FontStyles.Bold);
        Placer(invitationJ2.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(440f, 80f));

        chrono = Texte(racine, "00:00", 36, TextAlignmentOptions.Top, FontStyles.Bold);
        Placer(chrono.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(240f, 46f));
        etage = Texte(racine, "Étage 1", 22, TextAlignmentOptions.Top);
        etage.color = new Color(1f, 1f, 1f, 0.8f);
        Placer(etage.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(240f, 30f));

        tuto[0] = ConstruireTuto(racine, 1, false, 0);
        tuto[1] = ConstruireTuto(racine, 2, true, 1);

        // Vie du boss
        boss = new GameObject("Boss", typeof(RectTransform));
        boss.transform.SetParent(racine, false);
        Placer((RectTransform)boss.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(800f, 64f));
        titreBoss = Texte((RectTransform)boss.transform, "Gardien de l'étoile", 24, TextAlignmentOptions.Top, FontStyles.Bold);
        Etirer(titreBoss.rectTransform, 0f, 1f, 30f);
        remplissageBoss = Barre((RectTransform)boss.transform, new Vector2(0f, 0f), 800f, 22f, RougeBoss, 0f);
        imageBoss = remplissageBoss.GetComponent<Image>();
        traineeBoss = Carre((RectTransform)remplissageBoss.parent, "Trainee", new Color(1f, 0.92f, 0.8f, 0.85f)).rectTransform;
        traineeBoss.anchorMin = Vector2.zero;
        traineeBoss.anchorMax = new Vector2(0f, 1f);
        traineeBoss.sizeDelta = Vector2.zero;
        traineeBoss.anchoredPosition = Vector2.zero;
        traineeBoss.SetSiblingIndex(0);
        boss.SetActive(false);
    }

    Panneau ConstruirePanneau(RectTransform parent, bool droite)
    {
        var p = new Panneau();
        var ancre = droite ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
        p.racine = new GameObject(droite ? "Joueur 2" : "Joueur 1", typeof(RectTransform), typeof(Image));
        p.racine.transform.SetParent(parent, false);
        var rt = (RectTransform)p.racine.transform;
        Placer(rt, ancre, ancre, new Vector2(droite ? -24f : 24f, -24f), new Vector2(440f, 158f));
        var fond = p.racine.GetComponent<Image>();
        fond.color = new Color(0.04f, 0.05f, 0.12f, 0.6f);
        fond.raycastTarget = false;

        p.bordure = Carre(rt, "Bordure", Color.white);
        var brt = p.bordure.rectTransform;
        brt.anchorMin = new Vector2(droite ? 1f : 0f, 0f);
        brt.anchorMax = new Vector2(droite ? 1f : 0f, 1f);
        brt.pivot = new Vector2(droite ? 1f : 0f, 0.5f);
        brt.sizeDelta = new Vector2(6f, 0f);
        brt.anchoredPosition = Vector2.zero;

        const float x = 22f, largeur = 396f;

        p.nom = Texte(rt, "Lutin", 28, TextAlignmentOptions.TopLeft, FontStyles.Bold);
        Ligne(p.nom.rectTransform, x, -8f, 200f, 34f);
        p.etat = Texte(rt, "à terre", 22, TextAlignmentOptions.TopRight, FontStyles.Bold);
        p.etat.color = CouleurSurcharge;
        Ligne(p.etat.rectTransform, x + largeur - 200f, -12f, 200f, 30f);

        // Vie, avec le nombre de points par-dessus.
        p.vie = Barre(rt, new Vector2(x, -46f), largeur, 24f, new Color(0.3f, 0.82f, 0.4f), 1f, true);
        p.texteVie = Texte((RectTransform)p.vie.parent, "", 18, TextAlignmentOptions.Center, FontStyles.Bold);
        Etirer(p.texteVie.rectTransform, 0f, 1f, 0f);

        // Armure, fine barre sous la vie.
        p.armure = Barre(rt, new Vector2(x, -74f), largeur, 8f, new Color(0.62f, 0.76f, 0.96f), 0f, true);
        p.barreArmure = p.armure.parent.gameObject;

        // Poids : barre avec les seuils des paliers, et le nom du palier à droite.
        p.poids = Barre(rt, new Vector2(x, -92f), 270f, 14f, CouleurLeger, 0f, true);
        p.remplissagePoids = p.poids.GetComponent<Image>();
        var fondPoids = (RectTransform)p.poids.parent;
        p.seuilNormal = Seuil(fondPoids);
        p.seuilLourd = Seuil(fondPoids);
        p.palier = Texte(rt, "Léger", 22, TextAlignmentOptions.Left, FontStyles.Bold);
        Ligne(p.palier.rectTransform, x + 282f, -86f, 120f, 26f);

        // Objets portés
        var objets = new GameObject("Objets", typeof(RectTransform));
        objets.transform.SetParent(rt, false);
        p.objets = (RectTransform)objets.transform;
        Ligne(p.objets, x, -116f, largeur, 32f);
        for (int i = 0; i < PastillesMax; i++) p.pastilles.Add(ConstruirePastille(p.objets, i));
        p.plus = Texte(p.objets, "+0", 20, TextAlignmentOptions.Left, FontStyles.Bold);
        Ligne(p.plus.rectTransform, 0f, 0f, 60f, 32f);
        p.plus.gameObject.SetActive(false);

        p.racine.SetActive(false);
        return p;
    }

    // Rappel des boutons d'un lutin, en bas de l'écran sur le côté de son panneau (joueur 1 à gauche, 2 à droite).
    GameObject ConstruireTuto(RectTransform parent, int joueur, bool droite, int index)
    {
        var ancre = new Vector2(droite ? 1f : 0f, 0f);
        var go = new GameObject("Tuto joueur " + joueur, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        Placer(rt, ancre, ancre, new Vector2(droite ? -24f : 24f, 24f), new Vector2(330f, 150f));
        var fond = go.GetComponent<Image>();
        fond.color = new Color(0.04f, 0.05f, 0.12f, 0.6f);
        fond.raycastTarget = false;
        groupesTuto[index] = go.GetComponent<CanvasGroup>();
        groupesTuto[index].blocksRaycasts = false;
        var couleur = GameSettings.CouleurLutin(joueur);

        var bord = Carre(rt, "Bordure", couleur).rectTransform;
        bord.anchorMin = new Vector2(droite ? 1f : 0f, 0f);
        bord.anchorMax = new Vector2(droite ? 1f : 0f, 1f);
        bord.pivot = new Vector2(droite ? 1f : 0f, 0.5f);
        bord.sizeDelta = new Vector2(6f, 0f);
        bord.anchoredPosition = Vector2.zero;

        var titre = Texte(rt, "Lutin " + joueur + " · Comment jouer", 22, TextAlignmentOptions.TopLeft, FontStyles.Bold);
        titre.color = couleur;
        Ligne(titre.rectTransform, 22f, -8f, 300f, 30f);
        LigneTuto(rt, "1", "Attaquer · ouvrir", -44f);
        LigneTuto(rt, "2", "Esquiver", -78f);
        var note = Texte(rt, "Pas d'esquive pendant un coup", 17, TextAlignmentOptions.TopLeft);
        note.color = new Color(1f, 1f, 1f, 0.7f);
        Ligne(note.rectTransform, 22f, -116f, 300f, 24f);
        go.SetActive(false);
        return go;
    }

    void LigneTuto(RectTransform parent, string numero, string action, float y)
    {
        var badge = Carre(parent, "Bouton " + numero, new Color(0.95f, 0.8f, 0.3f));
        Ligne(badge.rectTransform, 22f, y, 30f, 30f);
        var n = Texte(badge.rectTransform, numero, 22, TextAlignmentOptions.Center, FontStyles.Bold);
        n.color = new Color(0.1f, 0.08f, 0.04f);
        Etirer(n.rectTransform, 0f, 1f, 0f);
        var t = Texte(parent, "Bouton " + numero + " : " + action, 22, TextAlignmentOptions.Left);
        Ligne(t.rectTransform, 64f, y, 260f, 30f);
    }

    Pastille ConstruirePastille(RectTransform parent, int i)
    {
        var p = new Pastille();
        p.fond = Carre(parent, "Objet " + (i + 1), Color.gray);
        p.racine = p.fond.gameObject;
        Ligne(p.fond.rectTransform, i * EcartPastille, 0f, 32f, 32f);
        p.icone = Carre(p.fond.rectTransform, "Icône", Color.white);
        p.icone.preserveAspect = true;
        Etirer(p.icone.rectTransform, 0f, 1f, 0f);
        p.lettres = Texte(p.fond.rectTransform, "", 16, TextAlignmentOptions.Center, FontStyles.Bold);
        Etirer(p.lettres.rectTransform, 0f, 1f, 0f);
        p.nombre = Texte(p.fond.rectTransform, "", 13, TextAlignmentOptions.BottomRight, FontStyles.Bold);
        p.nombre.outlineWidth = 0.25f;
        p.nombre.outlineColor = Color.black;
        Placer(p.nombre.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(6f, -6f), new Vector2(30f, 18f));
        p.racine.SetActive(false);
        return p;
    }

    // ---------- Petits outils ----------

    static TextMeshProUGUI Texte(RectTransform parent, string texte, float taille, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
    {
        var go = new GameObject("Texte", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = texte;
        t.fontSize = taille;
        t.alignment = align;
        t.fontStyle = style;
        t.color = Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static Image Carre(RectTransform parent, string nom, Color c)
    {
        var go = new GameObject(nom, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    // Barre (fond sombre + remplissage) en haut à gauche du parent, ou centrée en bas pour la barre du boss.
    // Retourne le remplissage, dont anchorMax.x donne la part remplie.
    static RectTransform Barre(RectTransform parent, Vector2 position, float largeur, float hauteur, Color c, float rempli, bool enHautAGauche = false)
    {
        var fond = Carre(parent, "Barre", new Color(0f, 0f, 0f, 0.6f));
        if (enHautAGauche) Ligne(fond.rectTransform, position.x, position.y, largeur, hauteur);
        else Placer(fond.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position + new Vector2(0f, hauteur * 0.5f), new Vector2(largeur, hauteur));
        var r = Carre(fond.rectTransform, "Remplissage", c).rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = new Vector2(rempli, 1f);
        r.sizeDelta = Vector2.zero;
        r.anchoredPosition = Vector2.zero;
        return r;
    }

    static RectTransform Seuil(RectTransform barre)
    {
        var s = Carre(barre, "Seuil", new Color(1f, 1f, 1f, 0.7f)).rectTransform;
        s.anchorMin = s.anchorMax = new Vector2(0f, 0.5f);
        s.sizeDelta = new Vector2(2f, 20f);
        s.anchoredPosition = Vector2.zero;
        return s;
    }

    static void Placer(RectTransform rt, Vector2 ancre, Vector2 pivot, Vector2 position, Vector2 taille)
    {
        rt.anchorMin = rt.anchorMax = ancre;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = taille;
    }

    // Élément placé depuis le coin haut gauche de son parent.
    static void Ligne(RectTransform rt, float x, float y, float largeur, float hauteur) =>
        Placer(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, y), new Vector2(largeur, hauteur));

    // Étire sur toute la largeur du parent ; hauteur 0 = toute la hauteur, sinon une bande collée en haut.
    static void Etirer(RectTransform rt, float min, float max, float hauteur)
    {
        if (hauteur <= 0f)
        {
            rt.anchorMin = new Vector2(min, 0f);
            rt.anchorMax = new Vector2(max, 1f);
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
        }
        else
        {
            rt.anchorMin = new Vector2(min, 1f);
            rt.anchorMax = new Vector2(max, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, hauteur);
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
