using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Dortoir (étage 2) : posé sur la racine de la salle. Les gobelins de la salle dorment couchés sur leurs
// paillasses, les yeux fermés, des « Z » qui montent de leur bouche ; l'entrée des lutins ne les réveille pas
// (Ennemi.Dort). Au premier coup porté à l'un d'eux, TOUS se lèvent et le combat commence.
// Les yeux fermés : une paupière (couleur peau sombre de l'atlas des gobelins) posée sur chaque œil, accrochée à
// l'os de la tête ; les yeux sont retrouvés dans le maillage (sommets noirs de l'atlas près de la tête).
public class DortoirGobelins : MonoBehaviour
{
    [Tooltip("Hauteur du dormeur au-dessus du sol (épaisseur de la paillasse)")]
    [SerializeField] float hauteurCouche = 0.38f;
    [Tooltip("Vitesse de l'animation d'attente pendant le sommeil (respiration lente)")]
    [SerializeField] float vitesseSommeil = 0.25f;
    [Tooltip("Secondes entre deux « Z » d'un même dormeur")]
    [SerializeField] float intervalleZ = 1.1f;

    // Atlas KayKit des gobelins (4 palettes côte à côte, barbare en premier) : yeux = case (2,0) du barbare.
    static readonly Rect CaseNoir = new Rect(2f / 32f, 0.75f, 1f / 32f, 0.25f);
    static readonly Vector2 UvPaupiere = new Vector2(5.35f / 32f, 0.171f);   // peau sombre
    static readonly Vector2 UvTrait = new Vector2(2.35f / 32f, 0.92f);        // noir des yeux

    class Dormeur
    {
        public Ennemi ennemi;
        public Transform modele, tete;
        public Vector3 position;
        public Quaternion rotation;
        public Animator animator;
        public readonly List<GameObject> paupieres = new List<GameObject>();
        public Vector3 bouche; // dans le repère de la tête
        public float prochainZ;
    }

    class Z { public Transform t; public TextMeshPro texte; public float age; public Vector3 depart; public float derive; }

    readonly List<Dormeur> dormeurs = new List<Dormeur>();
    readonly List<Z> zs = new List<Z>();
    bool reveilles;
    Camera cam;
    static Mesh meshPaupiere, meshTrait;

    void Start()
    {
        foreach (var e in GetComponentsInChildren<Ennemi>(true))
        {
            var d = new Dormeur { ennemi = e, animator = e.GetComponentInChildren<Animator>() };
            d.modele = e.transform.Find("Modele");
            if (d.modele == null && d.animator != null) d.modele = d.animator.transform;
            FermerLesYeux(d);
            if (d.modele != null)
            {
                d.position = d.modele.localPosition;
                d.rotation = d.modele.localRotation;
                // Couché sur le dos, les pieds vers l'avant du gobelin, la tête vers l'arrière.
                d.modele.localRotation = Quaternion.Euler(-90f, 0f, 0f) * d.rotation;
                d.modele.localPosition = d.position + Vector3.up * hauteurCouche;
            }
            if (d.animator != null) d.animator.speed = vitesseSommeil;
            d.prochainZ = Time.time + Random.Range(0f, intervalleZ);
            e.Dort = true;
            e.Touche += Reveil;
            e.Mort += Reveil;
            dormeurs.Add(d);
        }
    }

    // Les yeux sont cherchés dans le maillage au repos (sommets noirs de l'atlas portés par l'os de la tête), puis
    // placés dans le repère de cet os : ça ne dépend ni de la pose du moment ni de l'orientation du gobelin.
    void FermerLesYeux(Dormeur d)
    {
        var smr = d.ennemi.GetComponentInChildren<SkinnedMeshRenderer>();
        if (smr == null || smr.sharedMesh == null) return;
        int idx = -1;
        for (int i = 0; i < smr.bones.Length; i++) if (smr.bones[i] != null && smr.bones[i].name == "head") idx = i;
        if (idx < 0) return;
        d.tete = smr.bones[idx];
        var mesh = smr.sharedMesh;
        var v = mesh.vertices;
        var uv = mesh.uv;
        var bw = mesh.boneWeights;
        var B = mesh.bindposes[idx];
        // Axes du gobelin dans le repère du maillage.
        var haut = smr.transform.InverseTransformDirection(d.ennemi.transform.up).normalized;
        var avant = smr.transform.InverseTransformDirection(d.ennemi.transform.forward).normalized;
        var droite = smr.transform.InverseTransformDirection(d.ennemi.transform.right).normalized;
        float echelle = Mathf.Max(1e-4f, smr.transform.lossyScale.x); // maillage -> monde

        var noirs = new List<Vector3>();
        for (int i = 0; i < v.Length && i < uv.Length && i < bw.Length; i++)
            if (CaseNoir.Contains(uv[i]) && bw[i].boneIndex0 == idx && bw[i].weight0 > 0.5f) noirs.Add(v[i]);
        if (noirs.Count < 6) return;
        float hMax = float.MinValue, hMin = float.MaxValue;
        foreach (var p in noirs) { float h = Vector3.Dot(p, haut); hMax = Mathf.Max(hMax, h); hMin = Mathf.Min(hMin, h); }
        float seuil = hMax - (hMax - hMin) * 0.35f;
        var centre = Vector3.zero; int n = 0;
        foreach (var p in noirs) if (Vector3.Dot(p, haut) >= seuil) { centre += p; n++; }
        centre /= Mathf.Max(1, n);
        var gauche = new List<Vector3>(); var droit = new List<Vector3>(); var bas = new List<Vector3>();
        foreach (var p in noirs)
        {
            if (Vector3.Dot(p, haut) < seuil) { bas.Add(p); continue; }
            (Vector3.Dot(p - centre, droite) < 0f ? gauche : droit).Add(p);
        }
        var avantOs = B.MultiplyVector(avant);
        var hautOs = B.MultiplyVector(haut);
        float versOs = avantOs.magnitude; // maillage -> repère de l'os
        var rotation = Quaternion.LookRotation(avantOs, hautOs);
        foreach (var oeil in new[] { gauche, droit })
        {
            if (oeil.Count == 0) continue;
            var b = new Bounds(oeil[0], Vector3.zero);
            foreach (var p in oeil) b.Encapsulate(p);
            float r = Mathf.Max(b.size.x, b.size.y, b.size.z) * 0.5f;
            d.paupieres.Add(Paupiere("Paupiere", B.MultiplyPoint3x4(b.center + avant * r * 0.25f), rotation,
                new Vector3(r * 2.5f, r * 2.3f, r * 2.2f) * versOs, d, MeshUv(ref meshPaupiere, UvPaupiere)));
            d.paupieres.Add(Paupiere("Oeil ferme", B.MultiplyPoint3x4(b.center + avant * r * 1.05f - haut * r * 0.15f), rotation,
                new Vector3(r * 2.4f, r * 0.35f, r * 0.6f) * versOs, d, MeshUv(ref meshTrait, UvTrait)));
        }
        var bouche = centre;
        if (bas.Count > 0) { bouche = Vector3.zero; foreach (var p in bas) bouche += p; bouche /= bas.Count; }
        d.bouche = B.MultiplyPoint3x4(bouche + avant * (0.05f / echelle));
    }

    GameObject Paupiere(string nom, Vector3 positionOs, Quaternion rotationOs, Vector3 tailleOs, Dormeur d, Mesh mesh)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(d.tete, false);
        go.transform.localPosition = positionOs;
        go.transform.localRotation = rotationOs;
        go.transform.localScale = tailleOs;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = d.ennemi.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // Sphère unité dont tous les sommets pointent la même case de l'atlas (une seule couleur).
    static Mesh MeshUv(ref Mesh cache, Vector2 uv)
    {
        if (cache != null) return cache;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cache = Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
        Destroy(tmp);
        var uvs = new Vector2[cache.vertexCount];
        for (int i = 0; i < uvs.Length; i++) uvs[i] = uv;
        cache.uv = uvs;
        return cache;
    }

    void Update()
    {
        if (!reveilles)
            foreach (var d in dormeurs)
            {
                if (d.tete == null || d.ennemi == null || Time.time < d.prochainZ) continue;
                d.prochainZ = Time.time + intervalleZ * Random.Range(0.8f, 1.25f);
                LacherZ(d.tete.TransformPoint(d.bouche));
            }
        if (cam == null) cam = Camera.main;
        for (int i = zs.Count - 1; i >= 0; i--)
        {
            var z = zs[i];
            z.age += Time.deltaTime;
            float k = z.age / 2.4f;
            if (k >= 1f || z.t == null) { if (z.t != null) Destroy(z.t.gameObject); zs.RemoveAt(i); continue; }
            z.t.position = z.depart + Vector3.up * (k * 1.4f) + Vector3.right * Mathf.Sin(k * 6f + z.derive) * 0.18f;
            z.t.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.3f, k);
            var c = z.texte.color;
            c.a = k < 0.15f ? k / 0.15f : 1f - Mathf.InverseLerp(0.6f, 1f, k);
            z.texte.color = c;
            if (cam != null) z.t.rotation = cam.transform.rotation;
        }
    }

    void LacherZ(Vector3 depart)
    {
        var go = new GameObject("Z");
        go.transform.SetParent(transform, true);
        go.transform.position = depart;
        var t = go.AddComponent<TextMeshPro>();
        t.text = "z";
        t.fontSize = 3.2f;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.85f, 0.92f, 1f, 0f);
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(30, 40, 70, 255);
        zs.Add(new Z { t = go.transform, texte = t, depart = depart, derive = Random.Range(0f, 6.28f) });
    }

    void Reveil(Ennemi _)
    {
        if (reveilles) return;
        reveilles = true;
        foreach (var z in zs) if (z.t != null) Destroy(z.t.gameObject);
        zs.Clear();
        foreach (var d in dormeurs)
        {
            foreach (var p in d.paupieres) if (p != null) Destroy(p);
            d.paupieres.Clear();
            if (d.ennemi == null) continue;
            d.ennemi.Dort = false;
            if (d.modele != null && !d.ennemi.EstMort)
            {
                d.modele.localRotation = d.rotation;
                d.modele.localPosition = d.position;
            }
            if (d.animator != null) d.animator.speed = 1f;
            if (!d.ennemi.EstMort) d.ennemi.Reveiller();
        }
    }
}
