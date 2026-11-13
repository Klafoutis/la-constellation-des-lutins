using UnityEngine;

// Mini-jeu de test : un cube par joueur, déplacé avec le joystick (P1_ / P2_).
// P1 est toujours présent, P2 rejoint la partie en appuyant sur P2_Start.
public class MiniGame : MonoBehaviour
{
    [SerializeField] Transform player1;
    [SerializeField] Transform player2;
    [SerializeField] float speed = 8f;
    [SerializeField] float deadZone = 0.2f;

    // Demi-taille de l'écran en unités (caméra orthographique 1920x1080 à 100 px/unité)
    const float HalfWidth = 9.6f;
    const float HalfHeight = 5.4f;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void BackToMenu();
#endif

    void Start()
    {
        player2.gameObject.SetActive(false);
    }

    void Update()
    {
        // Bouton blanc (touche Echap au clavier) : retour immédiat au menu.
        if (Input.GetButtonDown("Coin"))
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            BackToMenu();
#else
            Debug.Log("Retour au menu (actif uniquement dans le build WebGL)");
#endif
        }

        if (Input.GetButtonDown("P2_Start"))
            player2.gameObject.SetActive(!player2.gameObject.activeSelf);

        Move(player1, "P1");
        if (player2.gameObject.activeSelf)
            Move(player2, "P2");
    }

    void Move(Transform cube, string prefix)
    {
        float x = DeadZone(Input.GetAxisRaw(prefix + "_Horizontal"));
        float y = DeadZone(Input.GetAxisRaw(prefix + "_Vertical"));
        Vector3 p = cube.position + new Vector3(x, y, 0f) * speed * Time.deltaTime;
        p.x = Mathf.Clamp(p.x, -HalfWidth + 0.5f, HalfWidth - 0.5f);
        p.y = Mathf.Clamp(p.y, -HalfHeight + 0.5f, HalfHeight - 0.5f);
        cube.position = p;
    }

    float DeadZone(float v) => Mathf.Abs(v) < deadZone ? 0f : v;
}
