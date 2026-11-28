using UnityEngine;

// OUTIL DE TEST de la scène Test_Lutin uniquement (pas pour le jeu final).
//
// Raccourcis clavier (PC uniquement, pas de bouton sur la borne) :
//   K : simule « salle terminée » (RoomCleared) → résurrection en duo
//   L : retire le dernier objet du joueur 1 (simule le marchand)
//   M : retire le dernier objet du joueur 2
//   H : soigne les deux lutins de 30
// Affiche aussi l'état des lutins à l'écran.
public class LutinTestPanel : MonoBehaviour
{
    void OnEnable() => GameEvents.PlayerDied += OnPlayerDied;
    void OnDisable() => GameEvents.PlayerDied -= OnPlayerDied;

    void OnPlayerDied(int index)
    {
        var m = LutinsManager.Instance;
        Debug.Log(m != null && m.AllDead()
            ? $"P{index} est mort : tous les lutins sont morts → fin de partie (décidée par Dev C)"
            : $"P{index} est mort : il reviendra à la fin de la salle (touche K)");
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void BackToMenu();
#endif

    void Update()
    {
        // Bouton blanc / Échap : retour au menu Anatidae (dans le build WebGL uniquement).
        // Dans le jeu final, c'est géré par Dev C avec le toolkit.
        if (Input.GetButtonDown("Coin"))
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            BackToMenu();
#else
            Debug.Log("Retour au menu (actif uniquement dans le build WebGL)");
#endif
        }

        var m = LutinsManager.Instance;
        if (m == null) return;

        if (Input.GetKeyDown(KeyCode.K))
        {
            int dead = 0;
            foreach (var p in m.Players) if (p.IsDead) dead++;
            GameEvents.RaiseRoomCleared(1, 1);
            ShowMessage(dead > 0
                ? $"Salle terminée : {dead} lutin(s) ressuscité(s)"
                : "Salle terminée : aucun lutin mort, rien à ressusciter");
        }
        if (Input.GetKeyDown(KeyCode.L)) RemoveLast(m, 0);
        if (Input.GetKeyDown(KeyCode.M)) RemoveLast(m, 1);
        if (Input.GetKeyDown(KeyCode.H)) foreach (var p in m.Players) p.Heal(30f);
    }

    static void RemoveLast(LutinsManager m, int i)
    {
        if (m.Players.Count <= i) return;
        var p = m.Players[i];
        if (p.Items.Count > 0) p.RemoveItem(p.Items[p.Items.Count - 1]);
    }

    GUIStyle style;
    string message;
    float messageUntil;

    // Mesure des performances (test sur la borne H205) : images par seconde moyennes
    // et pire image des 2 dernières secondes (les saccades se voient là).
    float fpsMoyen = 60f;
    float pireImage, pireImageAffichee, finFenetre;

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        fpsMoyen = Mathf.Lerp(fpsMoyen, 1f / dt, 0.05f);
        pireImage = Mathf.Max(pireImage, dt);
        if (Time.unscaledTime >= finFenetre)
        {
            pireImageAffichee = pireImage;
            pireImage = 0f;
            finFenetre = Time.unscaledTime + 2f;
        }
    }

    // Valeurs brutes des axes, avant notre dead zone : pour régler la dead zone sur le vrai joystick.
    static string Axes(string p) =>
        $"{p} brut : X {Input.GetAxisRaw(p + "_Horizontal"),6:0.000}  Y {Input.GetAxisRaw(p + "_Vertical"),6:0.000}";

    void ShowMessage(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + 3f;
        Debug.Log(text);
    }

    void OnGUI()
    {
        var m = LutinsManager.Instance;
        if (m == null) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 20 };

        GUILayout.BeginArea(new Rect(20, 20, 900, 400), GUI.skin.box);
        GUILayout.Label($"{fpsMoyen:0} images/s · pire image {pireImageAffichee * 1000f:0} ms · écran {Screen.width} × {Screen.height}", style);
        GUILayout.Label($"{Axes("P1")}     {Axes("P2")}", style);
        GUILayout.Label("P1 : WASD, Espace attaque, Alt esquive   |   P2 : flèches, pavé 1 attaque (et arrivée), pavé 2 esquive", style);
        GUILayout.Label("K salle terminée · L / M retirer un objet P1 / P2 · H soigner · P / R mesures de poids", style);
        string max = GameSettings.MaxWeight > 0f ? $" / {GameSettings.MaxWeight:0.#}" : "";
        foreach (var p in m.Players)
        {
            string state = p.IsDead ? "MORT" : (p.IsInvincible ? "invincible" : "");
            GUILayout.Label($"P{p.PlayerIndex} : vie {p.Health:0}/{p.MaxHealth:0} · poids {p.TotalWeight:0.#}{max} · {p.Tier} · objets {p.Items.Count}  {state}", style);
        }
        if (m.Players.Count < 2) GUILayout.Label("Joueur 2 : appuyer sur son bouton d'attaque pour rejoindre", style);
        if (Time.unscaledTime < messageUntil) GUILayout.Label("→ " + message, style);
        GUILayout.EndArea();
    }
}
