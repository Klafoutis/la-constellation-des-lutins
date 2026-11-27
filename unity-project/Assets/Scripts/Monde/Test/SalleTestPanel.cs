using UnityEngine;

// OUTIL DE TEST de la scène Test_Salle uniquement (pas pour le jeu final).
// Affiche l'état de chaque salle, le nombre de salles terminées (numéro du score) et le dernier événement.
public class SalleTestPanel : MonoBehaviour
{
    [SerializeField] Salle[] salles = new Salle[0];

    string dernierEvenement = "—";
    GUIStyle style;
    Etage[] etages;

    void OnEnable()
    {
        GameEvents.RoomEntered += OnEntree;
        GameEvents.RoomCleared += OnTerminee;
        GameEvents.PlayerDied += OnMort;
        GameEvents.StarCollected += OnEtoile;
        GameEvents.RunWon += OnVictoire;
    }

    void OnDisable()
    {
        GameEvents.RoomEntered -= OnEntree;
        GameEvents.RoomCleared -= OnTerminee;
        GameEvents.PlayerDied -= OnMort;
        GameEvents.StarCollected -= OnEtoile;
        GameEvents.RunWon -= OnVictoire;
    }

    // Raccourcis de test (PC uniquement) :
    //   B : emmène les lutins à l'entrée de la dernière salle de la liste (la salle du boss)
    //   N : tue tous les ennemis des salles en combat (pour avancer vite)
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.B) && salles.Length > 0) AllerALaSalle("boss");
        if (Input.GetKeyDown(KeyCode.V) && salles.Length > 0) AllerALaSalle("marchand");
        if (Input.GetKeyDown(KeyCode.N))
            foreach (var s in salles)
                if (s != null && s.CombatEnCours)
                    foreach (var e in s.GetComponentsInChildren<Ennemi>())
                        if (!e.EstMort) e.TakeHit(9999f, null);
    }

    void AllerALaSalle(string mot)
    {
        Salle cible = null;
        foreach (var s in salles) if (s != null && s.name.Contains(mot)) cible = s;
        if (cible == null || LutinsManager.Instance == null) return;
        Vector3 entree = cible.transform.position + new Vector3(0f, 0.1f, -4f);
        int i = 0;
        foreach (var p in LutinsManager.Instance.Players)
            if (p != null) p.GetComponent<LutinController>()?.Teleport(entree + Vector3.right * 1.5f * i++);
        Noter($"Test : lutins amenés à la salle du {mot}");
    }

    void OnEtoile(int etage) => Noter($"StarCollected (étage {etage})");
    void OnVictoire() => Noter("RunWon");

    void OnEntree(int etage, int salle) => Noter($"RoomEntered {etage}-{salle}");
    void OnTerminee(int etage, int salle) => Noter($"RoomCleared {etage}-{salle}");
    void OnMort(int joueur) => Noter($"PlayerDied P{joueur}");

    void Noter(string texte)
    {
        dernierEvenement = texte;
        Debug.Log(texte);
    }

    void OnGUI()
    {
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 20 };
        if (etages == null) etages = FindObjectsByType<Etage>(FindObjectsSortMode.None);

        GUILayout.BeginArea(new Rect(Screen.width - 560, 20, 540, 380), GUI.skin.box);
        foreach (var e in etages)
            if (e != null) GUILayout.Label($"Étage {e.Numero} · salles terminées : {e.SallesTerminees}", style);
        foreach (var s in salles)
        {
            if (s == null) continue;
            int vivants = 0;
            foreach (var e in s.GetComponentsInChildren<Ennemi>()) if (!e.EstMort) vivants++;
            string numero = s.NumeroSalle > 0 ? $" ({s.NumeroEtage}-{s.NumeroSalle})" : "";
            GUILayout.Label($"{s.name}{numero} : {s.EtatSalle} · {vivants} ennemi(s)", style);
        }
        GUILayout.Label("Dernier événement : " + dernierEvenement, style);
        GUILayout.Label("Test : B salle du boss · V marchand · N tuer les ennemis", style);
        GUILayout.EndArea();
    }
}
