using UnityEngine;

// OUTIL DE TEST de la scène Test_Salle uniquement (pas pour le jeu final).
// Affiche l'état de chaque salle, le nombre de salles terminées (numéro du score) et le dernier événement.
public class SalleTestPanel : MonoBehaviour
{
    [SerializeField] Salle[] salles = new Salle[0];

    string dernierEvenement = "—";
    GUIStyle style;
    Etage etage;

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
        if (etage == null) etage = FindAnyObjectByType<Etage>();

        GUILayout.BeginArea(new Rect(Screen.width - 560, 20, 540, 300), GUI.skin.box);
        if (etage != null) GUILayout.Label($"Étage {etage.Numero} · salles terminées : {etage.SallesTerminees}", style);
        foreach (var s in salles)
        {
            if (s == null) continue;
            int vivants = 0;
            foreach (var e in s.GetComponentsInChildren<Ennemi>()) if (!e.EstMort) vivants++;
            string numero = s.NumeroSalle > 0 ? $" ({s.NumeroEtage}-{s.NumeroSalle})" : "";
            GUILayout.Label($"{s.name}{numero} : {s.EtatSalle} · {vivants} ennemi(s)", style);
        }
        GUILayout.Label("Dernier événement : " + dernierEvenement, style);
        GUILayout.EndArea();
    }
}
