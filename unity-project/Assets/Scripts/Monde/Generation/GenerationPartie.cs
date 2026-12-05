using UnityEngine;
using UnityEngine.SceneManagement;

// Seed de la partie : une par chargement de scène (une partie), commune à tous les étages générés.
// Elle s'affiche dans le HUD de la démo et peut être rejouée (EcranDemo : « Rejouer la seed … »,
// ou GenerateurEtage.seedForcee dans l'inspecteur).
public static class GenerationPartie
{
    static int seed;
    static int sceneDeLaSeed = -1;
    static int demandee; // 0 = aucune

    // Seed de la partie en cours (tirée au premier appel après un chargement de scène).
    public static int Seed
    {
        get
        {
            int scene = SceneManager.GetActiveScene().handle;
            if (scene != sceneDeLaSeed)
            {
                sceneDeLaSeed = scene;
                if (seed != 0) Precedente = seed;
                seed = demandee != 0 ? demandee : NouvelleSeed();
                demandee = 0;
            }
            return seed;
        }
    }

    // Seed de la partie d'avant (0 = aucune) : pour la rejouer.
    public static int Precedente { get; private set; }

    // Seed imposée pour la partie qui commence (le générateur appelle ensuite Seed).
    public static void Imposer(int s)
    {
        sceneDeLaSeed = SceneManager.GetActiveScene().handle;
        if (seed != 0 && seed != s) Precedente = seed;
        seed = s;
    }

    // La prochaine scène chargée prendra cette seed.
    public static void DemanderPourLaSuite(int s) => demandee = s;

    static int NouvelleSeed() => Random.Range(1, 1000000);
}
