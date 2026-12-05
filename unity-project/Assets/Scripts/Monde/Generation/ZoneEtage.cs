using System.Collections.Generic;
using UnityEngine;

// Une zone de l'étage généré : une salle, un couloir, le palier de départ… (GenerateurEtage).
// Sert au brouillard (BrouillardEtage, façon Project Zomboid) : chaque zone connaît sa forme au sol
// et ses Renderers, pour les cacher tant qu'elle n'est pas découverte et les montrer ensuite.
public class ZoneEtage : MonoBehaviour
{
    public enum Type { Depart, Couloir, Salle, Marchand, Boss, FaussePorte }

    [SerializeField] Type type;
    [Tooltip("Rectangles au sol de la zone (coordonnées de l'étage, en mètres)")]
    [SerializeField] List<RectInt> rectangles = new List<RectInt>();

    readonly List<Renderer> rendus = new List<Renderer>();

    public Type TypeZone => type;
    public IReadOnlyList<RectInt> Rectangles => rectangles;
    public IReadOnlyList<Renderer> Rendus => rendus;
    public bool Decouverte { get; set; }
    // Zones reliées par une porte ou un passage.
    public List<ZoneEtage> Voisines { get; } = new List<ZoneEtage>();

    public void Definir(Type type, IEnumerable<RectInt> rectangles)
    {
        this.type = type;
        this.rectangles.Clear();
        this.rectangles.AddRange(rectangles);
    }

    // Appelé par le générateur quand la zone est construite (murs, portes et contenu compris).
    public void RelireRendus()
    {
        rendus.Clear();
        GetComponentsInChildren(true, rendus);
    }

    // Vrai si le point (coordonnées du monde) est au sol de la zone.
    public bool Contient(Vector3 positionMonde, Transform etage)
    {
        var p = etage != null ? etage.InverseTransformPoint(positionMonde) : positionMonde;
        foreach (var r in rectangles)
            if (p.x >= r.xMin && p.x <= r.xMax && p.z >= r.yMin && p.z <= r.yMax) return true;
        return false;
    }
}
