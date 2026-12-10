using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Bruitages et musiques du jeu (chiptune 8-bit avec du poids, instrument signature « lame étoilée »).
// Les sons sont dans Assets/Resources/Sons/ et chargés par leur nom.
// SonsDuJeu se crée tout seul au lancement (aucun objet à poser dans la scène) et écoute les événements
// du jeu (GameEvents, lutins). Les autres scripts appellent simplement SonsDuJeu.Jouer(Son.Xxx).
//
// Musique en deux couches de même longueur, lancées ensemble : « exploration » toujours jouée,
// « combat » qui monte en fondu quand les portes d'une salle se ferment et redescend à la fin du combat.
// Sous la musique, un fond sonore sans musique (vent, gouttes, torches…) propre à chaque étage.
public enum Son
{
    // Lutin
    Epee, EpeeTouche, Esquive, LutinBlesse, LutinMort, LutinRevient, Joueur2Arrive, ArmureBrisee, Potion, Poison,
    SacLourd, SacLeger,
    // Ennemis
    EnnemiTouche, EnnemiMort, EnnemiAttaque, BossReveil, BossMort, BombePose, Explosion,
    // Objets et interface
    Coffre, Ramasser, RamasserRare, RamasserPrecieux, Etoile, SalleTerminee, PortesFermees,
    MenuDeplacer, MenuValider, MenuAnnuler, Echange, DebutPartie, Victoire, Defaite,
}

public enum Ambiance { Aucune, Titre, Etage1, Etage2, Etage3, Etage4, Boss }

public class SonsDuJeu : MonoBehaviour
{
    // Volumes généraux (0 à 1) : pourront être réglés depuis le back-office.
    public static float VolumeBruitages = 0.8f;
    public static float VolumeMusique = 0.4f;
    public static float VolumeFond = 0.35f;

    // Nom du fichier, volume propre et variation de hauteur (évite la répétition sur les sons fréquents),
    // dans l'ordre de l'enum Son.
    static readonly (string fichier, float volume, float variation)[] reglages =
    {
        ("epee", 0.7f, 0.08f), ("epee_touche", 0.85f, 0.06f), ("esquive", 0.6f, 0.04f), ("lutin_blesse", 0.9f, 0.03f),
        ("lutin_mort", 1f, 0f), ("lutin_revient", 0.8f, 0f), ("joueur2_arrive", 0.8f, 0f), ("armure_brisee", 0.8f, 0.03f),
        ("potion", 0.8f, 0f), ("poison", 0.5f, 0.05f), ("sac_lourd", 0.9f, 0f), ("sac_leger", 0.7f, 0f),
        ("ennemi_touche", 0.6f, 0.1f), ("ennemi_mort", 0.75f, 0.08f), ("ennemi_attaque", 0.35f, 0.1f),
        ("boss_reveil", 1f, 0f), ("boss_mort", 1f, 0f), ("bombe_pose", 0.6f, 0.03f), ("explosion", 0.9f, 0.06f),
        ("coffre", 0.8f, 0f), ("ramasser", 0.8f, 0f), ("ramasser_rare", 0.85f, 0f), ("ramasser_precieux", 0.9f, 0f),
        ("etoile", 1f, 0f), ("salle_terminee", 0.8f, 0f), ("portes_fermees", 0.7f, 0f),
        ("menu_deplacer", 0.5f, 0f), ("menu_valider", 0.6f, 0f), ("menu_annuler", 0.6f, 0f),
        ("echange", 0.7f, 0f), ("debut_partie", 0.8f, 0f), ("victoire", 1f, 0f), ("defaite", 1f, 0f),
    };

    // Dans l'ordre de l'enum Ambiance : couche exploration, couche combat (null = pas de couche combat).
    static readonly (string exploration, string combat)[] fichiersAmbiance =
    {
        (null, null), ("ambiance_titre", null),
        ("ambiance_etage1", "ambiance_etage1_combat"), ("ambiance_etage2", "ambiance_etage2_combat"),
        ("ambiance_etage3", "ambiance_etage3_combat"), ("ambiance_etage4", "ambiance_etage4_combat"),
        ("ambiance_boss", null),
    };

    // Fonds sonores : écran titre (village la nuit), puis étages 1 à 4.
    static readonly string[] fichiersFond = { "fond_titre", "fond_etage1", "fond_etage2", "fond_etage3", "fond_etage4" };

    // Rareté de tirage (ItemData.regles.rarete, 1 = normal) sous laquelle un objet est « rare » / « précieux ».
    const float SeuilRare = 0.75f;
    const float SeuilPrecieux = 0.35f;

    const int NombreDeVoix = 12;          // sons joués en même temps au maximum
    const float EcartMinimum = 0.05f;     // un même son n'est pas rejoué plus vite (10 ennemis touchés = 1 son)
    const float DureeFondu = 1f;          // passage d'une musique à l'autre
    const float VitesseCouche = 1.5f;     // montée / descente de la couche combat (par seconde)

    static SonsDuJeu instance;

    AudioClip[] clips;
    AudioClip[] clipsExploration, clipsCombat;
    AudioSource[] voix;
    float[] dernierJeu;
    int prochaineVoix;

    // Deux lecteurs de musique (pour le fondu), chacun avec ses deux couches.
    class Lecteur { public AudioSource exploration, combat; public float volume; }
    Lecteur actif, sortant;
    Ambiance ambianceActuelle = Ambiance.Aucune;
    float fondu = 1f;           // 0 → 1 pendant le passage d'un lecteur à l'autre
    float coucheCombat;         // 0 = exploration seule, 1 = combat
    bool enCombat;

    // Fond sonore : deux sources pour passer de l'un à l'autre en fondu (-1 = aucun).
    AudioClip[] clipsFond;
    AudioSource fondActif, fondSortant;
    float fonduFond = 1f;
    int fondActuel = -1;

    int etageActuel = 1;
    bool combatDeBoss;
    readonly Dictionary<PlayerStats, WeightTier> paliers = new Dictionary<PlayerStats, WeightTier>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Creer()
    {
        if (instance != null) return;
        var go = new GameObject("SonsDuJeu");
        DontDestroyOnLoad(go);
        go.AddComponent<SonsDuJeu>();
    }

    // ---------- Appels depuis les autres scripts ----------

    public static void Jouer(Son son)
    {
        if (instance != null) instance.JouerSon(son, 1f);
    }

    // Objet ramassé : son selon sa rareté, plus grave quand l'objet est lourd (le poids, mécanique du jeu).
    public static void JouerObjet(ItemData objet)
    {
        if (instance == null || objet == null) return;
        float rarete = objet.regles != null ? objet.regles.rarete : 1f;
        var son = rarete < SeuilPrecieux ? Son.RamasserPrecieux : rarete < SeuilRare ? Son.RamasserRare : Son.Ramasser;
        float hauteur = Mathf.Clamp(1.1f - objet.weight * 0.05f, 0.8f, 1.1f);
        instance.JouerSon(son, hauteur);
    }

    public static void ChangerAmbiance(Ambiance ambiance)
    {
        if (instance != null) instance.Fondu(ambiance);
    }

    // Le boss se réveille : grondement et musique de combat.
    public static void DebutBoss()
    {
        if (instance == null) return;
        instance.combatDeBoss = true;
        instance.JouerSon(Son.BossReveil, 1f);
        instance.Fondu(Ambiance.Boss);
    }

    // Le boss meurt : la musique s'arrête, elle revient quand l'étoile est prise.
    public static void FinBoss()
    {
        if (instance == null) return;
        instance.combatDeBoss = false;
        instance.enCombat = false;
        instance.JouerSon(Son.BossMort, 1f);
        instance.Fondu(Ambiance.Aucune);
    }

    // ---------- Fonctionnement ----------

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;

        clips = new AudioClip[reglages.Length];
        for (int i = 0; i < reglages.Length; i++) clips[i] = Charger(reglages[i].fichier);
        clipsExploration = new AudioClip[fichiersAmbiance.Length];
        clipsCombat = new AudioClip[fichiersAmbiance.Length];
        for (int i = 1; i < fichiersAmbiance.Length; i++)
        {
            clipsExploration[i] = Charger(fichiersAmbiance[i].exploration);
            if (fichiersAmbiance[i].combat != null) clipsCombat[i] = Charger(fichiersAmbiance[i].combat);
        }

        clipsFond = new AudioClip[fichiersFond.Length];
        for (int i = 0; i < fichiersFond.Length; i++) clipsFond[i] = Charger(fichiersFond[i]);
        fondActif = NouvelleSource(true);
        fondSortant = NouvelleSource(true);

        voix = new AudioSource[NombreDeVoix];
        for (int i = 0; i < NombreDeVoix; i++) voix[i] = NouvelleSource(false);
        dernierJeu = new float[reglages.Length];
        for (int i = 0; i < dernierJeu.Length; i++) dernierJeu[i] = -1f;
        actif = new Lecteur { exploration = NouvelleSource(true), combat = NouvelleSource(true) };
        sortant = new Lecteur { exploration = NouvelleSource(true), combat = NouvelleSource(true) };
    }

    static AudioClip Charger(string fichier)
    {
        var clip = Resources.Load<AudioClip>("Sons/" + fichier);
        if (clip == null) Debug.LogWarning("SonsDuJeu : son introuvable Resources/Sons/" + fichier);
        return clip;
    }

    AudioSource NouvelleSource(bool boucle)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = boucle;
        s.spatialBlend = 0f; // sons 2D : vue d'ensemble isométrique, borne en stéréo simple
        return s;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += SceneChargee;
        LutinsManager.PlayerJoined += LutinArrive;
        GameEvents.RunStarted += PartieCommence;
        GameEvents.RoomEntered += SalleEntree;
        GameEvents.RoomCleared += SalleTerminee;
        GameEvents.StarCollected += EtoilePrise;
        GameEvents.RunWon += Gagne;
        GameEvents.RunLost += Perdu;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= SceneChargee;
        LutinsManager.PlayerJoined -= LutinArrive;
        GameEvents.RunStarted -= PartieCommence;
        GameEvents.RoomEntered -= SalleEntree;
        GameEvents.RoomCleared -= SalleTerminee;
        GameEvents.StarCollected -= EtoilePrise;
        GameEvents.RunWon -= Gagne;
        GameEvents.RunLost -= Perdu;
    }

    void JouerSon(Son son, float hauteur)
    {
        int i = (int)son;
        if (i < 0 || i >= clips.Length || clips[i] == null) return;
        float maintenant = Time.unscaledTime;
        if (dernierJeu[i] >= 0f && maintenant - dernierJeu[i] < EcartMinimum) return;
        dernierJeu[i] = maintenant;

        var r = reglages[i];
        var s = voix[prochaineVoix];
        prochaineVoix = (prochaineVoix + 1) % voix.Length;
        s.pitch = hauteur * (1f + Random.Range(-r.variation, r.variation));
        s.volume = r.volume * VolumeBruitages;
        s.clip = clips[i];
        s.Play();
    }

    // Passe à une autre musique : le lecteur actif devient sortant et s'éteint, l'autre démarre.
    void Fondu(Ambiance ambiance)
    {
        if (ambiance == ambianceActuelle) return;
        ambianceActuelle = ambiance;

        var tmp = sortant; sortant = actif; actif = tmp;
        // sortant.volume garde le niveau atteint par l'ancien lecteur : il s'éteint à partir de là.
        actif.exploration.Stop();
        actif.combat.Stop();
        actif.volume = 0f;
        fondu = 0f;

        int i = (int)ambiance;
        if (ambiance == Ambiance.Aucune || clipsExploration[i] == null) return;
        // Les deux couches démarrent au même échantillon : elles restent calées en boucle.
        double debut = AudioSettings.dspTime + 0.05;
        actif.exploration.clip = clipsExploration[i];
        actif.exploration.volume = 0f;
        actif.exploration.PlayScheduled(debut);
        actif.combat.clip = clipsCombat[i];
        actif.combat.volume = 0f;
        if (clipsCombat[i] != null) actif.combat.PlayScheduled(debut);
    }

    // 0 = écran titre, 1 à 4 = étage, -1 = silence.
    void ChangerFond(int fond)
    {
        if (fond == fondActuel) return;
        fondActuel = fond;
        var tmp = fondSortant; fondSortant = fondActif; fondActif = tmp;
        fondActif.Stop();
        fondActif.volume = 0f;
        fonduFond = 0f;
        if (fond < 0 || fond >= clipsFond.Length || clipsFond[fond] == null) return;
        fondActif.clip = clipsFond[fond];
        // Départ à un endroit au hasard : le fond ne recommence pas toujours pareil.
        fondActif.time = Random.Range(0f, clipsFond[fond].length * 0.9f);
        fondActif.Play();
    }

    // Temps réel : la musique continue pendant les menus (Time.timeScale = 0) et les arrêts sur image.
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        fondu = Mathf.MoveTowards(fondu, 1f, dt / DureeFondu);
        coucheCombat = Mathf.MoveTowards(coucheCombat, enCombat ? 1f : 0f, dt * VitesseCouche);

        bool joue = ambianceActuelle != Ambiance.Aucune;
        actif.volume = joue ? fondu : 0f;
        actif.exploration.volume = VolumeMusique * actif.volume;
        actif.combat.volume = VolumeMusique * actif.volume * coucheCombat;

        float resteSortant = sortant.volume * (1f - fondu);
        sortant.exploration.volume = VolumeMusique * resteSortant;
        sortant.combat.volume = VolumeMusique * resteSortant * coucheCombat;
        if (fondu >= 1f && sortant.exploration.isPlaying)
        {
            sortant.exploration.Stop();
            sortant.combat.Stop();
        }

        float niveauFondSortant = fondSortant.volume;
        fonduFond = Mathf.MoveTowards(fonduFond, 1f, dt / DureeFondu);
        fondActif.volume = fondActuel >= 0 ? VolumeFond * fonduFond : 0f;
        fondSortant.volume = Mathf.Min(niveauFondSortant, VolumeFond * (1f - fonduFond));
        if (fonduFond >= 1f && fondSortant.isPlaying) fondSortant.Stop();
    }

    static Ambiance AmbianceEtage(int etage)
    {
        switch (etage)
        {
            case 2: return Ambiance.Etage2;
            case 3: return Ambiance.Etage3;
            case 4: return Ambiance.Etage4;
            default: return Ambiance.Etage1;
        }
    }

    // ---------- Événements du jeu ----------

    // Appelé après les Awake de la scène : sans écran titre, la partie a déjà commencé (RunStarted).
    void SceneChargee(Scene scene, LoadSceneMode mode)
    {
        paliers.Clear();
        // EcranDemo met le temps en pause sur l'écran titre.
        if (Time.timeScale == 0f)
        {
            combatDeBoss = false;
            enCombat = false;
            Fondu(Ambiance.Titre);
            ChangerFond(0);
        }
    }

    void PartieCommence()
    {
        combatDeBoss = false;
        enCombat = false;
        etageActuel = 1;
        JouerSon(Son.DebutPartie, 1f);
        Fondu(AmbianceEtage(etageActuel));
        ChangerFond(etageActuel);
    }

    // Salle.Demarrer : les portes se ferment, le combat commence.
    void SalleEntree(int etage, int salle)
    {
        etageActuel = etage;
        enCombat = true;
        if (!combatDeBoss) Fondu(AmbianceEtage(etage));
        ChangerFond(Mathf.Clamp(etage, 1, fichiersFond.Length - 1));
    }

    void SalleTerminee(int etage, int salle)
    {
        enCombat = false;
        JouerSon(Son.SalleTerminee, 1f);
    }

    void EtoilePrise(int etage)
    {
        enCombat = false;
        JouerSon(Son.Etoile, 1f);
        Fondu(AmbianceEtage(etageActuel));
    }

    void Gagne()
    {
        combatDeBoss = false;
        enCombat = false;
        Fondu(Ambiance.Aucune);
        ChangerFond(-1);
        JouerSon(Son.Victoire, 1f);
    }

    void Perdu()
    {
        combatDeBoss = false;
        enCombat = false;
        Fondu(Ambiance.Aucune);
        JouerSon(Son.Defaite, 1f);
    }

    void LutinArrive(PlayerStats lutin)
    {
        if (lutin.PlayerIndex == 2) JouerSon(Son.Joueur2Arrive, 1f);
        paliers[lutin] = lutin.Tier;

        lutin.Damaged += (s, d) => JouerSon(Son.LutinBlesse, 1f);
        lutin.Died += s => JouerSon(Son.LutinMort, 1f);
        lutin.Revived += s => JouerSon(Son.LutinRevient, 1f);
        lutin.ArmorBroken += s => JouerSon(Son.ArmureBrisee, 1f);
        lutin.ItemUsed += (s, item) => JouerSon(Son.Potion, 1f);
        lutin.HealthLost += (s, d) => JouerSon(Son.Poison, 1f);
        lutin.StatsChanged += PoidsChange;

        var controleur = lutin.GetComponent<LutinController>();
        if (controleur != null) controleur.Dodged += (c, poids) => JouerSon(Son.Esquive, 1f);

        var attaque = lutin.GetComponent<LutinAttack>();
        if (attaque != null)
        {
            attaque.Attacked += a => JouerSon(Son.Epee, 1f);
            attaque.HitLanded += (a, cible, col) => JouerSon(Son.EpeeTouche, 1f);
        }
    }

    // Le sac change de palier de poids (léger, normal, lourd) : on l'entend.
    void PoidsChange(PlayerStats lutin)
    {
        var palier = lutin.Tier;
        if (!paliers.TryGetValue(lutin, out var avant)) { paliers[lutin] = palier; return; }
        if (palier == avant) return;
        paliers[lutin] = palier;
        JouerSon(palier > avant ? Son.SacLourd : Son.SacLeger, 1f);
    }
}
