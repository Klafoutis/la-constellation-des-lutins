using System.Collections.Generic;
using UnityEngine;

// Chrono et score de la partie (T44), d'après le GDD :
// - Le chrono compte en temps réel (Time.unscaledDeltaTime) : il continue pendant le loot et chez le marchand.
// - Salle atteinte : « étage-salle » de la dernière salle où les lutins sont entrés (ex. 3-5).
// - Salles franchies : nombre de salles terminées (RoomCleared) depuis le début de la partie.
// - Points de classement = salles franchies × 120 + (3600 − temps en secondes), jamais négatif.
//   C'est ce nombre qui est envoyé à la borne (info.json : score, tri décroissant).
// Le chrono démarre à RunStarted et s'arrête à RunLost ou RunWon.
public class ScoreDePartie : MonoBehaviour
{
    public static ScoreDePartie Instance { get; private set; }

    [Tooltip("Points par salle franchie (GDD : 120, à régler une fois le jeu jouable)")]
    [SerializeField] int pointsParSalle = 120;
    [Tooltip("Temps de référence en secondes : on gagne (référence − temps) points")]
    [SerializeField] int tempsDeReference = 3600;

    readonly HashSet<(int, int)> sallesTerminees = new HashSet<(int, int)>();
    bool enCours;

    public float Chrono { get; private set; }
    public int Etage { get; private set; } = 1;
    public int Salle { get; private set; }
    public int SallesFranchies => sallesTerminees.Count;
    public bool EnCours => enCours;
    public bool Gagnee { get; private set; }

    public string SalleAtteinte => $"{Etage}-{Salle}";
    public string TempsTexte => $"{(int)(Chrono / 60f):00}:{(int)(Chrono % 60f):00}";
    public int Points => Mathf.Max(0, SallesFranchies * pointsParSalle + Mathf.Max(0, tempsDeReference - Mathf.FloorToInt(Chrono)));

    // Ajoute le score à la scène s'il n'y est pas encore (appelé par l'écran de la démo).
    public static ScoreDePartie Assurer(GameObject hote)
    {
        if (Instance != null) return Instance;
        return hote.AddComponent<ScoreDePartie>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        GameEvents.RunStarted += Demarrer;
        GameEvents.RoomEntered += Entree;
        GameEvents.RoomCleared += Terminee;
        GameEvents.RunLost += Perdue;
        GameEvents.RunWon += Gagne;
    }

    void OnDisable()
    {
        GameEvents.RunStarted -= Demarrer;
        GameEvents.RoomEntered -= Entree;
        GameEvents.RoomCleared -= Terminee;
        GameEvents.RunLost -= Perdue;
        GameEvents.RunWon -= Gagne;
    }

    void Demarrer()
    {
        sallesTerminees.Clear();
        Chrono = 0f;
        Etage = 1;
        Salle = 0;
        Gagnee = false;
        enCours = true;
    }

    void Entree(int etage, int salle)
    {
        Etage = etage;
        Salle = salle;
    }

    void Terminee(int etage, int salle) => sallesTerminees.Add((etage, salle));

    void Perdue() => enCours = false;

    void Gagne()
    {
        Gagnee = true;
        enCours = false;
    }

    void Update()
    {
        if (enCours) Chrono += Time.unscaledDeltaTime; // temps réel : ne s'arrête pas pendant les menus
    }
}
