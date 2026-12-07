using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Optimisation du rendu d'un étage généré, sans rien changer à l'image (appelé par GenerateurEtage) :
// - Matériaux : les copies identiques (le matériau « texture » intégré à chaque modèle KayKit, les MI_Trim_* de
//   chaque modèle Quaternius…) sont remplacées par un seul exemplaire : moins de changements d'état au rendu,
//   et le regroupement statique peut réunir ces objets.
// - Regroupement statique (static batching) du décor immobile : dalles, modules de mur, plantes, torches, décor
//   des salles… Les objets qui bougent ou portent un script (ennemis, statues dormantes, portes, coffres,
//   étalages, murs qui s'abaissent) restent à part. Le brouillard continue de montrer ou cacher chaque objet.
//   Les modèles doivent être en Read/Write (import) pour que le regroupement marche dans le build.
public static class OptimisationEtage
{
    // ---------- Matériaux ----------

    static readonly Dictionary<Material, Material> canoniques = new Dictionary<Material, Material>();
    static readonly Dictionary<string, Material> parSignature = new Dictionary<string, Material>();

    // Le premier matériau rencontré qui a exactement les mêmes réglages (shader, propriétés, mots-clés, file).
    public static Material Canonique(Material m)
    {
        if (m == null) return null;
        if (canoniques.TryGetValue(m, out var c) && c != null) return c;
        var sig = Signature(m);
        if (!parSignature.TryGetValue(sig, out c) || c == null) parSignature[sig] = c = m;
        canoniques[m] = c;
        return c;
    }

    public static void UnifierMateriaux(Renderer r)
    {
        if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) return;
        var mats = r.sharedMaterials;
        bool change = false;
        for (int i = 0; i < mats.Length; i++)
        {
            var c = Canonique(mats[i]);
            if (c != mats[i]) { mats[i] = c; change = true; }
        }
        if (change) r.sharedMaterials = mats;
    }

    public static void UnifierMateriaux(Transform racine)
    {
        foreach (var r in racine.GetComponentsInChildren<Renderer>(true)) UnifierMateriaux(r);
    }

    static string Signature(Material m)
    {
        var s = new StringBuilder();
        var sh = m.shader;
        s.Append(sh != null ? sh.GetInstanceID() : 0).Append('|').Append(m.renderQueue).Append('|');
        var mots = m.shaderKeywords;
        System.Array.Sort(mots);
        s.Append(string.Join(",", mots)).Append('|');
        if (sh == null) return s.ToString();
        int n = sh.GetPropertyCount();
        for (int i = 0; i < n; i++)
        {
            int id = sh.GetPropertyNameId(i);
            switch (sh.GetPropertyType(i))
            {
                case UnityEngine.Rendering.ShaderPropertyType.Color: s.Append(m.GetColor(id)); break;
                case UnityEngine.Rendering.ShaderPropertyType.Vector: s.Append(m.GetVector(id)); break;
                case UnityEngine.Rendering.ShaderPropertyType.Float:
                case UnityEngine.Rendering.ShaderPropertyType.Range: s.Append(m.GetFloat(id).ToString("R")); break;
                case UnityEngine.Rendering.ShaderPropertyType.Int: s.Append(m.GetInteger(id)); break;
                case UnityEngine.Rendering.ShaderPropertyType.Texture:
                    var t = m.GetTexture(id);
                    s.Append(t != null ? t.GetInstanceID() : 0).Append(m.GetTextureScale(id)).Append(m.GetTextureOffset(id));
                    break;
            }
            s.Append(';');
        }
        return s.ToString();
    }

    // ---------- Regroupement statique ----------

    // Scripts qui ne font que décrire l'espace : leurs objets ne bougent pas.
    static bool ScriptImmobile(MonoBehaviour mb) => mb is ZoneEtage || mb is Salle || mb is ModeleSalle;

    // Regroupe le décor immobile sous racine. exclus : objets qui changent de taille ou de place (murs qui
    // s'abaissent), avec tout ce qu'ils portent.
    public static void Regrouper(Transform racine, ICollection<Transform> exclus)
    {
        var mobiles = new Dictionary<Transform, bool>();
        var objets = new List<GameObject>();
        foreach (var mr in racine.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if (Mobile(mr.transform, racine, exclus, mobiles)) continue;
            objets.Add(mr.gameObject);
        }
        if (objets.Count > 1) StaticBatchingUtility.Combine(objets.ToArray(), racine.gameObject);
    }

    static bool Mobile(Transform t, Transform racine, ICollection<Transform> exclus, Dictionary<Transform, bool> cache)
    {
        if (t == null || t == racine) return false;
        if (cache.TryGetValue(t, out var m)) return m;
        m = exclus != null && exclus.Contains(t);
        if (!m)
            foreach (var c in t.GetComponents<Component>())
            {
                if (c is MonoBehaviour mb) { if (mb != null && !ScriptImmobile(mb)) { m = true; break; } }
                else if (c is Animator || c is Animation || c is Rigidbody || c is CharacterController || c is ParticleSystem || c is Light)
                { m = true; break; }
            }
        if (!m) m = Mobile(t.parent, racine, exclus, cache);
        cache[t] = m;
        return m;
    }
}
