// VERSION PROVISOIRE — appartient à Dev C (borne et web).
// Réglages lus au démarrage depuis le back-office (valeurs par défaut si le VPS ne répond pas).
// Dev A n'y lit pour l'instant que le poids maximum ; les autres réglages du lutin
// sont dans l'asset LutinSettings (inspecteur), que Dev C pourra écraser au démarrage.
public static class GameSettings
{
    // « Poids maximum » affiché par la jauge (réglable depuis le back-office). Ce n'est PAS une limite :
    // décision d'équipe du 27/11, on peut prendre des objets à l'infini. Au-delà de ce poids,
    // le lutin continue de ralentir sans jamais s'arrêter (voir LutinSettings.OverloadSpeedFactor).
    // Valeur par défaut : objets de poids 1 à 5, environ 8 objets moyens. 0 ou moins = pas de surcharge.
    public static float MaxWeight = 25f;

    // Difficulté réglable depuis le back-office : multiplie la vie et les dégâts des ennemis.
    // 1 = normal, 0.75 = plus facile, 1.5 = plus dur. (Ajout de Dev B, à reprendre par Dev C.)
    public static float Difficulty = 1f;

    // Couleurs réglables depuis le back-office. Valeurs par défaut = couleurs d'origine du jeu.
    public static UnityEngine.Color CouleurLutin1 = new UnityEngine.Color(0.902f, 0.149f, 0.149f);  // #E62626 (Player1.mat)
    public static UnityEngine.Color CouleurLutin2 = new UnityEngine.Color(0.2f, 0.4f, 0.949f);      // #3366F2 (Player2.mat)
    public static UnityEngine.Color CouleurLumiere = UnityEngine.Color.white;                       // teinte de la lumière principale
    public static UnityEngine.Color CouleurInterface = new UnityEngine.Color(0.949f, 0.749f, 0.251f); // #F2BF40, accent des écrans

    public static UnityEngine.Color CouleurLutin(int index) => index == 2 ? CouleurLutin2 : CouleurLutin1;

    // Déclenché quand les réglages viennent d'être lus sur le site (au démarrage et à chaque partie).
    public static event System.Action Changed;
    public static void RaiseChanged() => Changed?.Invoke();
}
