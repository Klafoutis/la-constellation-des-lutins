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
}
