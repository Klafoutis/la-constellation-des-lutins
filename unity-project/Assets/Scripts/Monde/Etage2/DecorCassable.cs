using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Décor de l'étage 2 cassé d'un seul coup (pas de chiffre de dégâts, ne compte pas dans le combat) :
// - avec un remplacement : le modèle est échangé (linge -> linge déchiré, chaudron -> chaudron renversé),
//   plus un objet posé à côté (flaque de bouillon devant le chaudron) ;
// - sinon : il éclate en morceaux comme les statues de l'étage 1 (BrisurePierre) puis disparaît.
// Les morceaux ont les couleurs de l'objet : des points du modèle (UV + matériau) sont relevés dans l'éditeur
// (le maillage n'est pas toujours lisible en jeu) ; à défaut, les cases de la palette « casesMorceaux ».
// Les lumières du décor s'éteignent (braises du chaudron renversé).
public class DecorCassable : MonoBehaviour, IDamageable
{
    const int NombreCouleurs = 16;

    [Tooltip("Prefab mis à la place (même position) ; vide = le décor éclate et disparaît")]
    [SerializeField] GameObject remplacement;
    [Tooltip("Prefab posé en plus (ex. flaque de bouillon)")]
    [SerializeField] GameObject enPlus;
    [Tooltip("Position de « en plus », dans le repère du décor")]
    [SerializeField] Vector3 decalageEnPlus;
    [Tooltip("Cases de la palette des morceaux, si les couleurs de l'objet n'ont pas pu être relevées")]
    [SerializeField] Vector2Int[] casesMorceaux = { new Vector2Int(7, 3) };
    [SerializeField] float forceMorceaux = 0.7f;
    [Tooltip("Palette des morceaux pour un décor qui n'est pas peint avec la palette (packs KayKit)")]
    [SerializeField] Material paletteMorceaux;
    [Tooltip("Aucun morceau (linge qui se déchire)")]
    [SerializeField] bool sansMorceaux;

    [Tooltip("Petit obstacle : un lutin qui marche dessus le casse (rayon autour du centre, 0 = seulement aux coups)")]
    [SerializeField] float rayonPassage;

    [SerializeField, HideInInspector] Vector2[] uvsCouleurs;
    [SerializeField, HideInInspector] Material[] materiauxCouleurs;

    bool casse;
    float prochainTest;

    // Prévenu quand le décor casse (porte de l'enclos de l'élevage : les rats sont lâchés).
    public event System.Action<DecorCassable> Casse;

    // Petit obstacle (tonneau, tabouret…) : il casse quand un lutin passe dessus, pour ne pas gêner le jeu.
    public void CasserAuPassage(float rayon) => rayonPassage = rayon;

    public void SansMorceaux() => sansMorceaux = true;

    void Update()
    {
        if (casse || rayonPassage <= 0f || Time.time < prochainTest) return;
        prochainTest = Time.time + 0.1f;
        var m = LutinsManager.Instance;
        if (m == null) return;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            var d = p.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < rayonPassage * rayonPassage) { TakeHit(1f, p); return; }
        }
    }

    public void Definir(GameObject remplacement, GameObject enPlus, Vector3 decalage, Vector2Int[] cases, Material palette = null)
    {
        this.remplacement = remplacement;
        this.enPlus = enPlus;
        decalageEnPlus = decalage;
        if (cases != null) casesMorceaux = cases;
        paletteMorceaux = palette;
        ReleverCouleurs();
    }

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (casse || damage <= 0f) return;
        casse = true;
        Casse?.Invoke(this);
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;

        if (remplacement != null)
        {
            Instantiate(remplacement, transform.position, transform.rotation, transform.parent);
            if (enPlus != null)
                Instantiate(enPlus, transform.TransformPoint(decalageEnPlus), transform.rotation, transform.parent);
            if (!sansMorceaux) Briser(forceMorceaux * 0.5f);
            Destroy(gameObject);
            return;
        }
        StartCoroutine(Eclater());
    }

    void Briser(float force)
    {
        if (uvsCouleurs != null && uvsCouleurs.Length > 0 && materiauxCouleurs != null && materiauxCouleurs.Length == uvsCouleurs.Length)
            BrisurePierre.Briser(gameObject, force, uvsCouleurs, materiauxCouleurs);
        else
            BrisurePierre.Briser(gameObject, casesMorceaux, force, paletteMorceaux);
    }

    IEnumerator Eclater()
    {
        if (sansMorceaux) foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        else Briser(forceMorceaux);
        yield return null;
        Destroy(gameObject);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (uvsCouleurs == null || uvsCouleurs.Length == 0) ReleverCouleurs();
    }
#endif

    // Relève NombreCouleurs points du modèle, tirés au hasard (graine fixe) en proportion de la surface des
    // triangles : l'UV au centre du triangle et le matériau de son sous-maillage. Dans l'éditeur seulement.
    public void ReleverCouleurs()
    {
#if UNITY_EDITOR
        var tris = new List<(Mesh mesh, Material mat, int a, int b, int c, float aire)>();
        float total = 0f;
        foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = mf.sharedMesh;
            var mr = mf.GetComponent<MeshRenderer>();
            if (mesh == null || mr == null) continue;
            var v = mesh.vertices;
            if (mesh.uv == null || mesh.uv.Length != v.Length) continue;
            var echelle = mf.transform.lossyScale;
            for (int s = 0; s < mesh.subMeshCount && s < mr.sharedMaterials.Length; s++)
            {
                var mat = mr.sharedMaterials[s];
                if (mat == null || mat.mainTexture == null) continue;
                var t = mesh.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    var ab = Vector3.Scale(v[t[i + 1]] - v[t[i]], echelle);
                    var ac = Vector3.Scale(v[t[i + 2]] - v[t[i]], echelle);
                    float aire = Vector3.Cross(ab, ac).magnitude * 0.5f;
                    if (aire <= 0f) continue;
                    tris.Add((mesh, mat, t[i], t[i + 1], t[i + 2], aire));
                    total += aire;
                }
            }
        }
        if (tris.Count == 0 || total <= 0f) { uvsCouleurs = new Vector2[0]; materiauxCouleurs = new Material[0]; return; }
        var hasard = new System.Random(name.GetHashCode());
        uvsCouleurs = new Vector2[NombreCouleurs];
        materiauxCouleurs = new Material[NombreCouleurs];
        var uvs = new Dictionary<Mesh, Vector2[]>();
        for (int k = 0; k < NombreCouleurs; k++)
        {
            float x = (float)hasard.NextDouble() * total;
            var tri = tris[tris.Count - 1];
            foreach (var t in tris) { x -= t.aire; if (x <= 0f) { tri = t; break; } }
            if (!uvs.TryGetValue(tri.mesh, out var uv)) uvs[tri.mesh] = uv = tri.mesh.uv;
            uvsCouleurs[k] = (uv[tri.a] + uv[tri.b] + uv[tri.c]) / 3f;
            materiauxCouleurs[k] = tri.mat;
        }
#endif
    }
}
