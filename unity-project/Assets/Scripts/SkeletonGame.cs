using TMPro;
using UnityEngine;

// Squelette de jeu : attract mode (image fixe) puis "partie" factice.
// Quitte tout seul vers le menu Anatidae après AutoQuitTime secondes.
// Le bouton blanc (Echap) est géré par MenuManager (appui long) et par ce script (appui court).
public class SkeletonGame : MonoBehaviour
{
    [SerializeField] GameObject attractScreen;
    [SerializeField] GameObject gameScreen;
    [SerializeField] TMP_Text countdownText;
    [SerializeField] float autoQuitTime = 30f;

    float timer;
    bool playing;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void BackToMenu();
#endif

    void Start()
    {
        SetPlaying(false);
    }

    void Update()
    {
        timer += Time.deltaTime;
        float remaining = Mathf.Max(0f, autoQuitTime - timer);
        countdownText.text = "Retour au menu dans " + Mathf.CeilToInt(remaining) + " s";

        if (!playing && (Input.GetButtonDown("P1_Start") || Input.GetButtonDown("P2_Start")))
            SetPlaying(true);

        if (Input.GetButtonDown("Coin") || remaining <= 0f)
            Quit();
    }

    void SetPlaying(bool value)
    {
        playing = value;
        attractScreen.SetActive(!value);
        gameScreen.SetActive(value);
    }

    void Quit()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        BackToMenu();
#else
        Debug.Log("Retour au menu (actif uniquement dans le build WebGL)");
        enabled = false;
#endif
    }
}
