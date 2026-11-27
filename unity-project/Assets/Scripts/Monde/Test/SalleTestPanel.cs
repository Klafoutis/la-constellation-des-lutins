using UnityEngine;

// OUTIL DE TEST de la scène Test_Salle uniquement (pas pour le jeu final).
// Affiche la salle en cours (étage-salle), son état, et les derniers événements de partie.
public class SalleTestPanel : MonoBehaviour
{
    [SerializeField] Salle[] salles = new Salle[0];

    string dernierEvenement = "—";
    GUIStyle style;

    void OnEnable()
    {
        GameEvents.RoomEntered += OnEntree;
        GameEvents.RoomCleared += OnTerminee;
        GameEvents.PlayerDied += OnMort;
    }

    void OnDisable()
    {
        GameEvents.RoomEntered -= OnEntree;
        GameEvents.RoomCleared -= OnTerminee;
        GameEvents.PlayerDied -= OnMort;
    }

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
        GUILayout.BeginArea(new Rect(Screen.width - 520, 20, 500, 220), GUI.skin.box);
        foreach (var s in salles)
        {
            if (s == null) continue;
            int vivants = 0;
            foreach (var e in s.GetComponentsInChildren<Ennemi>()) if (!e.EstMort) vivants++;
            GUILayout.Label($"Salle {s.NumeroEtage}-{s.NumeroSalle} : {s.EtatSalle} · {vivants} ennemi(s)", style);
        }
        GUILayout.Label("Dernier événement : " + dernierEvenement, style);
        GUILayout.EndArea();
    }
}
