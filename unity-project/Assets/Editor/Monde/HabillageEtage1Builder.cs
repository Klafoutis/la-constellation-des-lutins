using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Crée l'habillage de l'étage 1 (Assets/Data/Salles/Habillage_Etage1.asset) avec le pack KayKit Dungeon
// (CC0, Assets/ThirdParty/KayKit_Dungeon) et le branche sur la banque de salles de l'étage 1.
// Ne remplace jamais un habillage existant (retouches à la main dans l'inspecteur) : supprimer l'asset pour
// repartir des valeurs ci-dessous.
public static class HabillageEtage1Builder
{
    const string Kit = "Assets/ThirdParty/KayKit_Dungeon/";
    const string Chemin = "Assets/Data/Salles/Habillage_Etage1.asset";
    const string Banque = "Assets/Data/Salles/BanqueSalles_Etage1.asset";

    // À chaque compilation : l'habillage existant reçoit tout seul ses nouveaux réglages (champs encore vides).
    [InitializeOnLoadMethod]
    static void CompleterAuChargement()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var h = AssetDatabase.LoadAssetAtPath<HabillageEtage>(Chemin);
            if (h == null) return;
            Completer(h);
            AssetDatabase.SaveAssets();
            // Une fois : herbes retirées là où elles traversaient (murs, tapis, obstacles) dans les salles.
            const string cle = "Lutins.HabillageEtage1.HerbesNettoyees.v1";
            if (!EditorPrefs.GetBool(cle, false)) { NettoyerHerbes(); EditorPrefs.SetBool(cle, true); }
        };
    }

    [MenuItem("Monde/Retirer les herbes mal placées (salles de l'étage 1)")]
    public static void NettoyerHerbes()
    {
        if (EditorApplication.isPlaying) return;
        var h = AssetDatabase.LoadAssetAtPath<HabillageEtage>(Chemin);
        if (h == null) return;
        int total = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DossierSalles }))
        {
            var chemin = AssetDatabase.GUIDToAssetPath(guid);
            var racine = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                var modele = racine.GetComponent<ModeleSalle>();
                if (modele == null) continue;
                var rects = modele.Rectangles;
                var t = racine.transform;
                bool PresDuMur(Vector3 monde)
                {
                    var p = t.InverseTransformPoint(monde);
                    foreach (var o in new[] { new Vector2(1.1f, 0f), new Vector2(-1.1f, 0f), new Vector2(0f, 1.1f), new Vector2(0f, -1.1f) })
                    {
                        var q = new Vector2(p.x, p.z) + o;
                        bool dedans = false;
                        foreach (var r in rects) if (q.x > r.xMin && q.x < r.xMax && q.y > r.yMin && q.y < r.yMax) { dedans = true; break; }
                        if (!dedans) return true;
                    }
                    return false;
                }
                int n = h.NettoyerHerbes(t, PresDuMur);
                if (n > 0) { PrefabUtility.SaveAsPrefabAsset(racine, chemin); total += n; }
            }
            finally { PrefabUtility.UnloadPrefabContents(racine); }
        }
        Debug.Log($"Herbes retirées : {total} dalles remplacées dans les salles de l'étage 1.");
    }

    [MenuItem("Monde/Créer ou compléter l'habillage de l'étage 1 (KayKit)")]
    public static void Creer()
    {
        var h = AssetDatabase.LoadAssetAtPath<HabillageEtage>(Chemin);
        if (h == null)
        {
            h = ScriptableObject.CreateInstance<HabillageEtage>();
            h.dalles = Pieces(("floor_tile_small", 6f), ("floor_tile_small_broken_A", 1f), ("floor_tile_small_broken_B", 1f),
                              ("floor_tile_small_weeds_A", 1.2f), ("floor_tile_small_weeds_B", 1.2f));
            h.coteDalle = 2f;
            h.mursHauts = Pieces(("wall", 6f), ("wall_cracked", 1.5f));
            h.longueurMurHaut = 4f;
            h.mursBas = Pieces(("barrier", 1f));
            h.longueurMurBas = 4f;
            AssetDatabase.CreateAsset(h, Chemin);
            Debug.Log("Habillage de l'étage 1 créé : " + Chemin);
        }
        Completer(h);

        var banque = AssetDatabase.LoadAssetAtPath<BanqueSalles>(Banque);
        if (banque != null && banque.habillage == null)
        {
            banque.habillage = h;
            EditorUtility.SetDirty(banque);
            Debug.Log("Habillage branché sur " + Banque);
        }
        AssetDatabase.SaveAssets();
        Selection.activeObject = h;
    }

    // Remplit seulement les réglages encore vides (nouveaux champs) : rien de ce qui a été retouché n'est perdu.
    static void Completer(HabillageEtage h)
    {
        bool change = false;
        if (h.shaderCoupe == null) { h.shaderCoupe = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/MurCoupe.shader"); change = true; }
        if (h.arase == null)
        {
            const string chemin = "Assets/Materials/Monde/Arase_Etage1.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null)
            {
                System.IO.Directory.CreateDirectory("Assets/Materials/Monde");
                m = new Material(Shader.Find("Standard")) { color = new Color(0.2f, 0.19f, 0.18f) };
                m.SetFloat("_Glossiness", 0.1f);
                AssetDatabase.CreateAsset(m, chemin);
            }
            h.arase = m; change = true;
        }
        if (h.torche == null || h.torche.modele == null)
        {
            h.torche = new HabillageEtage.DecorMural { modele = Modele("torch_mounted"), echelle = 1f, hauteur = 1.6f };
            change = true;
        }
        if (h.materiauBrume == null) { h.materiauBrume = MateriauBrume(); change = true; }
        if (h.sousSol == null)
        {
            const string chemin = "Assets/Materials/Monde/Terre_SousSol.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null)
            {
                m = new Material(Shader.Find("Standard")) { color = new Color(0.16f, 0.13f, 0.1f) };
                m.SetFloat("_Glossiness", 0.05f);
                AssetDatabase.CreateAsset(m, chemin);
            }
            h.sousSol = m; change = true;
        }
        if (h.plantesSol.Count == 0 || h.plantesPiedDeMur.Count == 0 || h.lierres.Count == 0)
        {
            var v = VegetationBuilder.Creer();
            List<HabillageEtage.Piece> L(List<GameObject> l)
            {
                var r = new List<HabillageEtage.Piece>();
                foreach (var g in l) r.Add(new HabillageEtage.Piece { modele = g, poids = g.name.StartsWith("Fleurs") ? 0.5f : 1f, vegetal = true });
                return r;
            }
            if (h.plantesSol.Count == 0) h.plantesSol = L(v.sol);
            if (h.plantesPiedDeMur.Count == 0) { h.plantesPiedDeMur = L(v.piedDeMur); h.plantesPiedDeMur.AddRange(L(v.sol.FindAll(g => g.name.StartsWith("Mousse")))); }
            if (h.lierres.Count == 0) h.lierres = L(v.lierres);
            change = true;
        }
        bool rideaux = h.lierres.Exists(p => p.modele != null && p.modele.name.StartsWith("Lierre_Rideau"));
        if (h.racines.Count == 0 || h.moussesMurales.Count == 0 || h.moussesCrete.Count == 0 || h.herbesFissures.Count == 0 || !rideaux)
        {
            var a = VegetationBuilder.CreerAbandon();
            List<HabillageEtage.Piece> Liste(List<GameObject> l, float poids)
            {
                var r = new List<HabillageEtage.Piece>();
                foreach (var g in l) r.Add(new HabillageEtage.Piece { modele = g, poids = poids, vegetal = true });
                return r;
            }
            if (h.racines.Count == 0) h.racines = Liste(a.racines, 1f);
            if (h.moussesMurales.Count == 0) h.moussesMurales = Liste(a.moussesMurales, 1f);
            if (h.moussesCrete.Count == 0) h.moussesCrete = Liste(a.moussesCrete, 1f);
            if (h.herbesFissures.Count == 0) h.herbesFissures = Liste(a.fissures, 1f);
            if (!rideaux) h.lierres.AddRange(Liste(a.lierresRideau, 0.7f));
            change = true;
        }
        if (h.materiauFlamme == null)
        {
            const string chemin = "Assets/Materials/Monde/Flamme.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null)
            {
                MateriauBrume(); // crée la texture de volute, réutilisée pour la flamme
                m = new Material(Shader.Find("Legacy Shaders/Particles/Additive"));
                m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Brume_volute.png"));
                m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
                AssetDatabase.CreateAsset(m, chemin);
            }
            h.materiauFlamme = m; change = true;
        }
        if (h.porteDouble == null)
        {
            h.porteDouble = AssetDatabase.LoadAssetAtPath<GameObject>(PorteDoubleBuilder.CheminPrefab);
            if (h.porteDouble == null) h.porteDouble = PorteDoubleBuilder.Creer();
            change = true;
        }
        if (h.decorsMuraux.Count == 0)
        {
            h.decorsMuraux = Decors(("banner_red", 2f, 0.75f, 0f), ("banner_patternA_red", 1.5f, 0.75f, 0f),
                                    ("banner_shield_red", 1f, 0.75f, 0f), ("banner_thin_yellow", 1f, 0.75f, 0f),
                                    ("sword_shield", 1.5f, 0.8f, 1.7f), ("sword_shield_broken", 0.7f, 0.8f, 1.6f),
                                    ("shelf_small_candles", 1f, 1f, 1.3f), ("shelves", 0.8f, 0.75f, 0f),
                                    ("keyring_hanging", 0.4f, 1f, 2.1f));
            change = true;
        }
        if (change)
        {
            EditorUtility.SetDirty(h);
            Debug.Log("Habillage de l'étage 1 complété (shader de coupe, arase, torche, décors muraux) : " + Chemin);
        }
    }

    // Volute de brume : tache ronde et douce, un peu irrégulière (bruit), sur fond transparent.
    static Material MateriauBrume()
    {
        const string cheminTex = "Assets/Textures/Brume_volute.png", cheminMat = "Assets/Materials/Monde/Brume.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(cheminMat);
        if (m != null) return m;
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex) == null)
        {
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float bruit = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.6f + Mathf.PerlinNoise(x * 0.15f + 30f, y * 0.15f) * 0.4f;
                    float a = Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d);
                    a *= Mathf.Lerp(0.45f, 1f, bruit);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            System.IO.Directory.CreateDirectory("Assets/Textures");
            System.IO.File.WriteAllBytes(cheminTex, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(cheminTex);
            var imp = (TextureImporter)AssetImporter.GetAtPath(cheminTex);
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
        m = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended"));
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex));
        m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        System.IO.Directory.CreateDirectory("Assets/Materials/Monde");
        AssetDatabase.CreateAsset(m, cheminMat);
        return m;
    }

    static List<HabillageEtage.DecorMural> Decors(params (string nom, float poids, float echelle, float hauteur)[] liste)
    {
        var l = new List<HabillageEtage.DecorMural>();
        foreach (var (nom, poids, echelle, hauteur) in liste)
        {
            var m = Modele(nom);
            if (m != null) l.Add(new HabillageEtage.DecorMural { modele = m, poids = poids, echelle = echelle, hauteur = hauteur });
        }
        return l;
    }

    const string DossierSalles = "Assets/Prefabs/Salles/Etage1";

    // Pose les dalles une fois pour toutes dans chaque prefab de salle de l'étage 1 (Speciales compris) :
    // elles se retouchent ensuite à la main. Le cube « Sol » garde son collider mais n'est plus dessiné, et le
    // générateur ne repose pas de dalles dessus. Un sol déjà habillé (cube non dessiné) n'est pas retouché.
    [MenuItem("Monde/Poser les dalles dans les salles de l'étage 1")]
    public static void PoserDalles()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Arrêter Play avant de modifier les prefabs."); return; }
        var h = AssetDatabase.LoadAssetAtPath<HabillageEtage>(Chemin);
        if (h == null) { Creer(); h = AssetDatabase.LoadAssetAtPath<HabillageEtage>(Chemin); }
        if (h == null || h.dalles.Count == 0) { Debug.LogError("Pas d'habillage (ou pas de dalles) : " + Chemin); return; }
        int salles = 0, sols = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DossierSalles }))
        {
            var chemin = AssetDatabase.GUIDToAssetPath(guid);
            var racine = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                if (racine.GetComponent<ModeleSalle>() == null) continue;
                var cubes = new List<Transform>();
                foreach (var r in racine.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "Sol") cubes.Add(r.transform);
                bool tapis = false;
                foreach (var r in racine.GetComponentsInChildren<Renderer>(true)) if (r.name == "Tapis") tapis = true;
                if (cubes.Count == 0 && !tapis) continue;
                foreach (var c in cubes) h.HabillerSol(c);
                HabillageEtage.PoserTapisSurDalles(racine.transform);
                PrefabUtility.SaveAsPrefabAsset(racine, chemin);
                salles++; sols += cubes.Count;
            }
            finally { PrefabUtility.UnloadPrefabContents(racine); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Dalles posées : {sols} sols dans {salles} salles ({DossierSalles}).");
    }

    static List<HabillageEtage.Piece> Pieces(params (string nom, float poids)[] liste)
    {
        var l = new List<HabillageEtage.Piece>();
        foreach (var (nom, poids) in liste)
        {
            var m = Modele(nom);
            if (m != null) l.Add(new HabillageEtage.Piece { modele = m, poids = poids });
        }
        return l;
    }

    static GameObject Modele(string nom)
    {
        var m = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + nom + ".fbx");
        if (m == null) Debug.LogWarning("Modèle KayKit introuvable : " + Kit + nom + ".fbx");
        return m;
    }
}
