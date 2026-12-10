using UnityEngine;

// Lit les commandes d'un joueur (axes P1_ / P2_ du toolkit Anatidae).
// Bouton 1 = attaque / interaction, bouton 2 = esquive.
// S'exécute avant les autres scripts du lutin pour qu'ils lisent l'entrée de la frame.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(PlayerStats))]
public class LutinInput : MonoBehaviour
{
    PlayerStats stats;

    // Direction du joystick après dead zone : une des 8 directions, de longueur 1 (ou zéro).
    public Vector2 Move { get; private set; }
    public bool AttackPressed { get; private set; }
    public bool DodgePressed { get; private set; }

    void Awake() => stats = GetComponent<PlayerStats>();

    void Update()
    {
        // Partie en pause (menu de loot, marchand) ou terminée (saisie du nom au joystick) :
        // le lutin n'écoute plus ses commandes.
        if (Time.timeScale == 0f || LutinsManager.PartieFinie)
        {
            Move = Vector2.zero;
            AttackPressed = DodgePressed = false;
            return;
        }

        string p = "P" + stats.PlayerIndex;
        Move = ApplyDeadZone(Input.GetAxisRaw(p + "_Horizontal"), Input.GetAxisRaw(p + "_Vertical"), stats.Settings.deadZone);
        AttackPressed = Input.GetButtonDown(p + "_B1");
        DodgePressed = Input.GetButtonDown(p + "_B2");
    }

    // Dead zone (T13) : sous le seuil, l'axe vaut 0 ; au-dessus, il vaut -1 ou 1.
    // Le joystick de la borne est numérique : on obtient ainsi 8 directions nettes,
    // avec la même vitesse en diagonale qu'en ligne droite.
    public static Vector2 ApplyDeadZone(float x, float y, float deadZone)
    {
        float sx = Mathf.Abs(x) < deadZone ? 0f : Mathf.Sign(x);
        float sy = Mathf.Abs(y) < deadZone ? 0f : Mathf.Sign(y);
        return new Vector2(sx, sy).normalized;
    }
}
