// VERSION PROVISOIRE — appartient à Dev C (borne et web).
// Réglages lus au démarrage depuis le back-office (valeurs par défaut si le VPS ne répond pas).
// Dev A n'y lit pour l'instant que le poids maximum ; les autres réglages du lutin
// sont dans l'asset LutinSettings (inspecteur), que Dev C pourra écraser au démarrage.
public static class GameSettings
{
    // Poids maximum qu'un lutin peut porter. 0 ou moins = pas de limite.
    public static float MaxWeight = 0f;
}
