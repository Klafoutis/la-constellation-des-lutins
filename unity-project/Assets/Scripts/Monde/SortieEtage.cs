using UnityEngine;

// Escalier de sortie de l'étage, dans la salle du boss.
// - Fermé (barrière) tant que l'étoile n'a pas été prise.
// - Quand un lutin vivant arrive en haut de l'escalier, les lutins passent à l'étage suivant :
//   ils arrivent à son point de départ, et on ne peut plus redescendre (pas de retour à l'étage d'avant).
// - S'il n'y a pas d'étage suivant (dernier étage jouable, l'étage 4) : RunWon.
public class SortieEtage : MonoBehaviour
{
    [Tooltip("Barrière qui bloque l'escalier tant que l'étoile n'est pas prise")]
    [SerializeField] Porte barriere;
    [Tooltip("Zone en haut de l'escalier (coordonnées locales) : y arriver fait passer à l'étage suivant")]
    [SerializeField] Vector3 zoneCentre = new Vector3(0f, 1.5f, 0f);
    [SerializeField] Vector3 zoneTaille = new Vector3(2f, 2f, 2f);
    [Tooltip("Étage suivant. Vide = dernier étage jouable : la partie est gagnée (RunWon).")]
    [SerializeField] Etage etageSuivant;

    bool ouverte;
    bool franchie;

    // Salle du boss instanciée par GenerateurEtage : l'étage suivant est donné au moment de la génération.
    public void DefinirEtageSuivant(Etage suivant) => etageSuivant = suivant;

    void Start()
    {
        if (barriere != null) barriere.Fermer();
    }

    public void Ouvrir()
    {
        ouverte = true;
        if (barriere != null) barriere.Ouvrir();
    }

    void Update()
    {
        if (!ouverte || franchie) return;
        var m = LutinsManager.Instance;
        if (m == null) return;

        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            var local = transform.InverseTransformPoint(p.transform.position);
            if (new Bounds(zoneCentre, zoneTaille).Contains(local))
            {
                Franchir();
                return;
            }
        }
    }

    void Franchir()
    {
        franchie = true;
        if (etageSuivant == null)
        {
            GameEvents.RaiseRunWon();
            return;
        }

        // Tous les lutins (même un lutin mort, qui reviendra à la fin de la prochaine salle) changent d'étage.
        var m = LutinsManager.Instance;
        Vector3 depart = etageSuivant.PointDeDepart;
        int i = 0;
        foreach (var p in m.Players)
        {
            if (p == null) continue;
            var controller = p.GetComponent<LutinController>();
            if (controller != null) controller.Teleport(depart + Vector3.right * 1.5f * i);
            i++;
        }
        var cam = Camera.main != null ? Camera.main.GetComponent<LutinCamera>() : null;
        if (cam != null) cam.Recentrer();
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(zoneCentre, zoneTaille);
    }
}
