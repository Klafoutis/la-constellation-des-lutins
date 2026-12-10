using System;
using System.Collections.Generic;
using UnityEngine;

// Fait apparaître les lutins (T39) : le joueur 1 au début, le joueur 2 dès qu'il appuie
// sur son bouton d'attaque, à n'importe quel moment de la partie.
// Gère aussi l'écart maximum entre les deux lutins et leur point de retour en duo.
public class LutinsManager : MonoBehaviour
{
    public static LutinsManager Instance { get; private set; }

    [SerializeField] PlayerStats lutinPrefab;
    [SerializeField] LutinSettings settings;
    [SerializeField] Transform spawnPoint;
    [Tooltip("Décalage du joueur 2 par rapport au joueur 1 quand il arrive ou revient")]
    [SerializeField] Vector3 partnerOffset = new Vector3(1.5f, 0f, 0f);
    [Tooltip("Couleurs provisoires des deux lutins (matériaux Player1 et Player2)")]
    [SerializeField] Material[] playerMaterials;

    readonly List<PlayerStats> players = new List<PlayerStats>();

    public IReadOnlyList<PlayerStats> Players => players;
    public bool IsDuo => players.Count >= 2;

    // Pour le HUD (Dev C) : un nouveau lutin vient d'apparaître.
    public static event Action<PlayerStats> PlayerJoined;

    // Partie terminée (défaite ou victoire) : écran de fin et saisie du nom au joystick.
    // Les lutins n'écoutent plus leurs commandes, le joueur 2 ne peut plus rejoindre
    // et un lutin mort ne revient plus (même si sa salle se vide ensuite).
    public static bool PartieFinie { get; private set; }
    static void Finir() => PartieFinie = true;
    static void Reprendre() => PartieFinie = false;

    void Awake()
    {
        Instance = this;
        PartieFinie = false; // scène rechargée : nouvelle partie
        TirageBonus.NouvellePartie(); // une scène de jeu chargée = une nouvelle partie
        HudJeu.Assurer(gameObject); // vie, poids et objets des lutins, chrono, boss (Dev C)
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Couleurs des lutins réglables depuis le back-office (relues au début de chaque partie).
    void OnEnable()
    {
        GameSettings.Changed += AppliquerCouleurs;
        GameEvents.RunLost += Finir;
        GameEvents.RunWon += Finir;
        GameEvents.RunStarted += Reprendre;
    }

    void OnDisable()
    {
        GameSettings.Changed -= AppliquerCouleurs;
        GameEvents.RunLost -= Finir;
        GameEvents.RunWon -= Finir;
        GameEvents.RunStarted -= Reprendre;
    }

    void AppliquerCouleurs()
    {
        foreach (var p in players) if (p != null) AppliquerCouleur(p);
    }

    // Teinte les objets nommés « Corps » du lutin (instance de son matériau : Player1 / Player2 restent intacts).
    static void AppliquerCouleur(PlayerStats lutin)
    {
        var couleur = GameSettings.CouleurLutin(lutin.PlayerIndex);
        foreach (var r in lutin.GetComponentsInChildren<Renderer>())
            if (r.name == "Corps") r.material.color = couleur;
    }

    void Start()
    {
        Vector3 start = spawnPoint != null ? spawnPoint.position : transform.position;
        Spawn(1, start);
    }

    void Update()
    {
        if (players.Count >= 2 || Time.timeScale == 0f || PartieFinie) return;
        if (!Input.GetButtonDown("P2_B1")) return;

        // Le joueur 2 arrive à côté du joueur 1 (vivant de préférence).
        var anchor = FirstAlive() ?? players[0];
        Spawn(2, anchor.transform.position + partnerOffset);
    }

    PlayerStats Spawn(int index, Vector3 position)
    {
        var lutin = Instantiate(lutinPrefab, position, Quaternion.identity);
        lutin.name = "Lutin P" + index;
        lutin.Setup(index, settings);
        // Effets des objets bonus (compagnons, joyau, bombes, taille…).
        if (lutin.GetComponent<LutinBonus>() == null) lutin.gameObject.AddComponent<LutinBonus>();

        // Couleur provisoire : appliquée aux objets nommés « Corps » dans le prefab.
        if (playerMaterials != null && playerMaterials.Length >= index && playerMaterials[index - 1] != null)
            foreach (var r in lutin.GetComponentsInChildren<Renderer>())
                if (r.name == "Corps") r.sharedMaterial = playerMaterials[index - 1];
        AppliquerCouleur(lutin);

        players.Add(lutin);
        PlayerJoined?.Invoke(lutin);
        return lutin;
    }

    PlayerStats FirstAlive()
    {
        foreach (var p in players) if (!p.IsDead) return p;
        return null;
    }

    PlayerStats PartnerOf(LutinController lutin)
    {
        foreach (var p in players)
            if (p.gameObject != lutin.gameObject) return p;
        return null;
    }

    // Vrai si tous les lutins présents sont morts (Dev C peut s'en servir pour décider RunLost).
    public bool AllDead()
    {
        if (players.Count == 0) return false;
        return FirstAlive() == null;
    }

    // Écart maximum en duo : solution la plus simple et la moins coûteuse, la caméra ne zoome pas.
    // Si le pas éloigne le lutin au-delà de la limite, on retire la partie du pas qui l'éloigne.
    public Vector3 LimitSeparation(LutinController lutin, Vector3 step)
    {
        var partner = PartnerOf(lutin);
        if (partner == null || partner.IsDead) return step;

        float max = (settings != null ? settings : LutinSettings.Default).maxSeparation;
        Vector3 offset = lutin.transform.position + step - partner.transform.position;
        offset.y = 0f;
        if (offset.magnitude <= max) return step;

        Vector3 away = offset.normalized;
        float outward = Vector3.Dot(step, away);
        if (outward > 0f) step -= away * outward;
        return step;
    }

    // Point de retour d'un lutin ressuscité : à côté de son partenaire vivant.
    public bool TryGetRevivePosition(LutinController lutin, out Vector3 position)
    {
        var partner = PartnerOf(lutin);
        if (partner == null || partner.IsDead)
        {
            position = default;
            return false;
        }
        position = partner.transform.position + partnerOffset;
        return true;
    }
}
