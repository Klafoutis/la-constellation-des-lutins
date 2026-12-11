using UnityEngine;

// Modèle de salle d'une banque (BanqueSalles), posé sur la racine d'un prefab de salle.
// Le prefab contient seulement le sol et le contenu (ennemis, statues dormantes, obstacles) :
// les murs et les portes sont construits par GenerateurEtage selon les côtés d'entrée / sortie tirés.
//
// Coordonnées : en mètres, dans le repère local du prefab (x vers la droite, z vers le haut de l'écran),
// origine au centre de la pièce principale. Un RectInt (x, y, largeur, hauteur) décrit un rectangle
// du sol : son « y » est le z du monde. Toutes les valeurs sont entières (cases d'1 m).
public class ModeleSalle : MonoBehaviour
{
    public enum Forme { Petite, Fine, LargeCouloir, Moyenne, Grande, EnL, Speciale }

    [SerializeField] string nomSalle = "";
    [SerializeField] Forme forme = Forme.Moyenne;
    [Tooltip("Rectangles du sol (coordonnées locales, en mètres). Le premier est la pièce principale ; un second pour une salle en L.")]
    [SerializeField] RectInt[] rectangles = { new RectInt(-6, -6, 12, 12) };
    [Tooltip("Zones où une porte ne peut pas donner (obstacles, vide) et où les ennemis ne sont pas posés")]
    [SerializeField] RectInt[] zonesBloquees = new RectInt[0];
    [Tooltip("Où sort le coffre de fin de salle (coordonnées locales)")]
    [SerializeField] Vector3 positionCoffre = Vector3.zero;
    [Tooltip("Entrée imposée au milieu du côté bas (-z local) : salle du boss (étoile au fond) et marchand")]
    [SerializeField] bool entreeImposee;
    [Tooltip("Salle sombre : ni lanternes aux murs ni lumière d'ambiance, seulement les lumières de son décor")]
    [SerializeField] bool sombre;
    [Tooltip("Quarts de tour permis à la génération (bit k = Euler(0, 90k, 0)) ; 0 = tous. Pour garder un décor mural sur un mur haut.")]
    [SerializeField] int rotationsPermises;

    public string NomSalle => string.IsNullOrEmpty(nomSalle) ? name : nomSalle;
    public Forme FormeSalle => forme;
    public RectInt[] Rectangles => rectangles;
    public RectInt[] ZonesBloquees => zonesBloquees;
    public Vector3 PositionCoffre => positionCoffre;
    public bool EntreeImposee => entreeImposee;
    public bool Sombre => sombre;

    public void RendreSombre(bool oui) => sombre = oui;
    public bool RotationPermise(int k) => rotationsPermises == 0 || (rotationsPermises & (1 << k)) != 0;
    public void PermettreRotations(int masque) => rotationsPermises = masque;

    // Utilisé par le builder de la banque.
    public void Definir(string nom, Forme forme, RectInt[] rectangles, RectInt[] zonesBloquees, Vector3 positionCoffre, bool entreeImposee)
    {
        nomSalle = nom;
        this.forme = forme;
        this.rectangles = rectangles;
        this.zonesBloquees = zonesBloquees;
        this.positionCoffre = positionCoffre;
        this.entreeImposee = entreeImposee;
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.8f, 0.2f);
        foreach (var r in rectangles)
            Gizmos.DrawWireCube(new Vector3(r.center.x, 0.05f, r.center.y), new Vector3(r.width, 0.1f, r.height));
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        foreach (var r in zonesBloquees)
            Gizmos.DrawWireCube(new Vector3(r.center.x, 0.3f, r.center.y), new Vector3(r.width, 0.6f, r.height));
    }
}
