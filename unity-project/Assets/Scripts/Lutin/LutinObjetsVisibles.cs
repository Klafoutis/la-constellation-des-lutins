using System;
using System.Collections.Generic;
using UnityEngine;

// Les objets pris se voient sur le lutin (il n'y a pas d'inventaire consultable), tous sans exception.
//
// Règle de placement, à chaque changement d'objets (AddItem, RemoveItem) :
//   - un objet du catalogue va sur son emplacement préféré (tête, ceinture…) ;
//   - un objet sans entrée dans le catalogue prend le premier emplacement libre ;
//   - si l'emplacement est déjà pris (ou s'il n'y en a plus de libre), l'objet s'empile sur le sac à dos.
//
// La pile suit le sommet du sac quand il grossit, mais les objets gardent leur taille :
// la pile n'est pas enfant du sac, elle recopie seulement la position de son sommet à chaque image.
// Un objet sans modèle est montré par une petite forme provisoire dont la taille dépend de son poids.
[RequireComponent(typeof(PlayerStats))]
public class LutinObjetsVisibles : MonoBehaviour
{
    [Serializable]
    public class Point
    {
        public Emplacement emplacement;
        public Transform ancre;
    }

    [Tooltip("Désactivé pour l'instant (retour de Roman, 18/12) : rien ne s'affiche sur la lutine. Cocher pour réactiver.")]
    [SerializeField] bool afficherObjets = false;

    [SerializeField] CatalogueObjetsVisibles catalogue;
    [Tooltip("Points d'accroche sur le modèle du lutin, dans l'ordre où on les remplit")]
    [SerializeField] Point[] points = new Point[0];

    [Header("Pile sur le sac à dos")]
    [Tooltip("Point placé au sommet du sac, enfant du sac : il monte quand le sac grossit")]
    [SerializeField] Transform sommetDuSac;
    [Tooltip("Objets par couche de la pile (2 = côte à côte, 4 = carré de 2 × 2)")]
    [SerializeField, Range(1, 4)] int objetsParCouche = 4;
    [Tooltip("Écart entre deux objets d'une même couche")]
    [SerializeField] float ecart = 0.28f;
    [Tooltip("Petit espace entre deux objets empilés l'un sur l'autre")]
    [SerializeField] float espaceVertical = 0.01f;

    [Tooltip("Couleur de la forme provisoire des objets sans modèle")]
    [SerializeField] Color couleurProvisoire = new Color(0.95f, 0.75f, 0.2f);

    PlayerStats stats;
    Transform pile;
    readonly List<ItemData> affiches = new List<ItemData>();
    readonly List<GameObject> instances = new List<GameObject>();
    readonly float[] hauteurColonnes = new float[4]; // hauteur déjà empilée dans chaque colonne de la pile
    Material materielProvisoire;

    public int ObjetsSurLaPile { get; private set; }

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        // La pile est rangée à côté du sac (même parent), pas dedans : elle ne grossit pas avec lui.
        pile = new GameObject("PileSurSac").transform;
        var parent = sommetDuSac != null && sommetDuSac.parent != null ? sommetDuSac.parent.parent : transform;
        pile.SetParent(parent != null ? parent : transform, false);
    }

    void OnEnable() => stats.StatsChanged += Rafraichir;
    void OnDisable() => stats.StatsChanged -= Rafraichir;
    void Start() => Rafraichir(stats);

    void LateUpdate()
    {
        // Suit le sommet du sac (position et orientation), sans recopier son échelle.
        if (sommetDuSac != null) pile.SetPositionAndRotation(sommetDuSac.position, sommetDuSac.rotation);
    }

    void OnDestroy()
    {
        if (materielProvisoire != null) Destroy(materielProvisoire);
    }

    void Rafraichir(PlayerStats s)
    {
        if (!afficherObjets) { Vider(); return; }
        if (MemesObjets(s.Items)) return; // la vie a changé, pas les objets

        Vider();

        var libres = new List<Point>();
        foreach (var p in points) if (p != null && p.ancre != null) libres.Add(p);

        foreach (var item in s.Items)
        {
            affiches.Add(item);
            var entree = catalogue != null ? catalogue.Trouver(item) : null;

            Transform ancre;
            int colonne = -1;
            var point = Choisir(libres, entree);
            if (point != null)
            {
                libres.Remove(point);
                ancre = point.ancre;
            }
            else
            {
                colonne = ObjetsSurLaPile % objetsParCouche;
                ancre = PlaceSurLaPile(ObjetsSurLaPile++, colonne);
            }

            var go = entree != null && entree.modele != null
                ? Instantiate(entree.modele, ancre, false)
                : FormeProvisoire(item, ancre);
            go.name = "Objet " + (item != null ? item.displayName : "?");
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c); // ne doit rien bloquer ni toucher
            instances.Add(go);

            if (colonne >= 0) PoserSurLaPile(go, ancre, colonne);
        }
    }

    void Vider()
    {
        foreach (var go in instances) if (go != null) Destroy(go);
        instances.Clear();
        affiches.Clear();
        ObjetsSurLaPile = 0;
        Array.Clear(hauteurColonnes, 0, hauteurColonnes.Length);
    }

    // Objet du catalogue : seulement son emplacement préféré, s'il est libre.
    // Objet sans entrée : le premier emplacement libre. Sinon : null, l'objet va sur la pile.
    static Point Choisir(List<Point> libres, CatalogueObjetsVisibles.Entree entree)
    {
        if (entree != null)
        {
            foreach (var p in libres)
                if (p.emplacement == entree.emplacement) return p;
            return null;
        }
        return libres.Count > 0 ? libres[0] : null;
    }

    // Case n° index de la pile : 1 à 4 colonnes côte à côte sur le sac. La case est posée
    // à la hauteur déjà empilée dans sa colonne : le premier objet touche le dessus du sac.
    Transform PlaceSurLaPile(int index, int i)
    {
        float demi = ecart * 0.5f;
        Vector3 offset;
        switch (objetsParCouche)
        {
            case 1: offset = Vector3.zero; break;
            case 2: offset = new Vector3(i == 0 ? -demi : demi, 0f, 0f); break;
            case 3: offset = new Vector3((i - 1) * ecart, 0f, 0f); break;
            default: offset = new Vector3(i % 2 == 0 ? -demi : demi, 0f, i < 2 ? demi : -demi); break;
        }
        offset.y = hauteurColonnes[i];

        var place = new GameObject("Place " + index).transform;
        place.SetParent(pile, false);
        place.localPosition = offset;
        instances.Add(place.gameObject); // détruite avec les objets au prochain rafraîchissement
        return place;
    }

    // Pose l'objet sur ce qu'il y a dessous : son point le plus bas est mis au niveau de la case,
    // puis la colonne monte de la hauteur réelle de l'objet (léger ou lourd, petit ou grand modèle).
    void PoserSurLaPile(GameObject go, Transform place, int colonne)
    {
        if (!HauteurDans(go, place, out float bas, out float haut)) return;
        go.transform.localPosition += Vector3.down * bas;
        hauteurColonnes[colonne] += (haut - bas) + espaceVertical;
    }

    // Bas et haut de l'objet, mesurés dans le repère de sa case (indépendant de la roulade en cours).
    static bool HauteurDans(GameObject go, Transform repere, out float bas, out float haut)
    {
        bas = float.MaxValue;
        haut = float.MinValue;
        bool trouve = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var b = r.localBounds;
            for (int c = 0; c < 8; c++)
            {
                var coin = b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                float y = repere.InverseTransformPoint(r.transform.TransformPoint(coin)).y;
                bas = Mathf.Min(bas, y);
                haut = Mathf.Max(haut, y);
                trouve = true;
            }
        }
        return trouve;
    }

    bool MemesObjets(IReadOnlyList<ItemData> items)
    {
        if (items.Count != affiches.Count) return false;
        for (int i = 0; i < items.Count; i++)
            if (items[i] != affiches[i]) return false;
        return true;
    }

    GameObject FormeProvisoire(ItemData item, Transform ancre)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(ancre, false);
        float poids = item != null ? Mathf.Max(0f, item.weight) : 1f;
        go.transform.localScale = Vector3.one * (0.12f + 0.03f * poids);
        go.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

        var rend = go.GetComponent<Renderer>();
        if (materielProvisoire == null)
            materielProvisoire = new Material(rend.sharedMaterial) { color = couleurProvisoire };
        rend.sharedMaterial = materielProvisoire;
        return go;
    }
}
