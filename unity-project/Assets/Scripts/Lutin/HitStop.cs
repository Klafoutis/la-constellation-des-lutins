using UnityEngine;

// Arrêt sur image très court quand un coup porte (repris du prototype ExemplePF) :
// le temps passe à 5 % de sa vitesse pendant quelques centièmes de seconde, ce qui donne du poids aux coups.
// Ne fait rien pendant une pause (menu de loot, marchand : timeScale = 0).
public class HitStop : MonoBehaviour
{
    const float Ralenti = 0.05f;
    static HitStop instance;
    float jusqua;
    bool actif;

    public static bool Actif => instance != null && instance.actif;

    public static void Declencher(float duree)
    {
        if (duree <= 0f) return;
        if (!Actif && !Mathf.Approximately(Time.timeScale, 1f)) return; // pause ou autre ralenti en cours
        if (instance == null)
        {
            var go = new GameObject("HitStop");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<HitStop>();
        }
        instance.jusqua = Mathf.Max(instance.jusqua, Time.unscaledTime + duree);
        if (!instance.actif)
        {
            instance.actif = true;
            Time.timeScale = Ralenti;
        }
    }

    // Arrête tout de suite l'arrêt sur image (ex. un menu qui met la partie en pause s'ouvre).
    public static void Annuler()
    {
        if (!Actif) return;
        instance.actif = false;
        if (Mathf.Approximately(Time.timeScale, Ralenti)) Time.timeScale = 1f;
    }

    void Update()
    {
        if (actif && Time.unscaledTime >= jusqua) Annuler();
    }
}
