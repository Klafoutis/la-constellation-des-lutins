using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Étage 3 (anciens ateliers des gnomes, steampunk raffiné) : PROTOTYPE DE STYLE de l'habillage, à valider par Roman.
// Modèles : blender/etage3_habillage.py -> Assets/Modeles/Etage3/Habillage (5 dalles, 2 murs, porte double, lampe à gaz).
// Menu « Monde > Étage 3 > Créer l'habillage et la salle test (prototype) » :
//   1. réglages d'import des FBX (matériau « texture » -> Palette.mat, « lueur » -> Lueur.mat, Read/Write) ;
//   2. prefab de la porte double gnome (Assets/Prefabs/Monde/Etage3/Porte_double_Gnome.prefab), même structure que
//      celle de l'étage 1 : enfants « Battant G » (charnière à gauche) et « Battant D », pivots aux charnières ;
//   3. Assets/Data/Salles/Habillage_Etage3.asset (sans végétation, lampes à gaz à la place des torches) ;
//   4. scène Assets/Scenes/Test_Etage3.unity : une salle de 12 x 10 habillée par Habillage_Etage3 (murs hauts au fond,
//      murs bas coupés côté caméra, une porte fermée et une porte ouverte), lumière chaude des lampes à gaz.
// La scène ouverte n'est pas touchée : la salle test est construite dans une scène à part, enregistrée puis fermée.
public static class HabillageEtage3Builder
{
    const string Modeles = "Assets/Modeles/Etage3/Habillage/";
    const string DossierPrefabs = "Assets/Prefabs/Monde/Etage3";
    const string CheminPorte = DossierPrefabs + "/Porte_double_Gnome.prefab";
    const string CheminHabillage = "Assets/Data/Salles/Habillage_Etage3.asset";
    const string CheminScene = "Assets/Scenes/Test_Etage3.unity";
    const float L = 1.22f, H = 2.4f, E = 0.14f; // battant de la porte (largeur, hauteur, épaisseur)

    [MenuItem("Monde/Étage 3/Créer l'habillage et la salle test (prototype)")]
    public static void Menu()
    {
        Importer();
        var porte = Porte();
        var h = Habillage(porte);
        Scene(h);
        AssetDatabase.SaveAssets();
        Debug.Log("Étage 3 : habillage prototype prêt (" + CheminHabillage + "), salle test dans " + CheminScene + ".");
    }

    static GameObject M(string nom) => AssetDatabase.LoadAssetAtPath<GameObject>(Modeles + nom + ".fbx");

    // ---------- 1. Import ----------

    public static void Importer()
    {
        var palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Palette.mat");
        var lueur = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Lueur.mat");
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Modeles.TrimEnd('/') }))
        {
            var chemin = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (ModelImporter)AssetImporter.GetAtPath(chemin);
            imp.globalScale = 1f;
            imp.bakeAxisConversion = true;
            imp.importCameras = false; imp.importLights = false;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.isReadable = true; // regroupement statique dans le build
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            if (palette != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "texture"), palette);
            if (lueur != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "lueur"), lueur);
            imp.SaveAndReimport();
        }
    }

    // ---------- 2. Porte double ----------

    public static GameObject Porte()
    {
        if (!AssetDatabase.IsValidFolder(DossierPrefabs)) AssetDatabase.CreateFolder("Assets/Prefabs/Monde", "Etage3");
        var fbx = M("Porte3_Double");
        var racine = new GameObject("Porte double gnome");
        try
        {
            var battants = fbx.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("Battant") && !t.name.Contains("maillage")).ToList();
            foreach (var b in battants)
            {
                var p = fbx.transform.InverseTransformPoint(b.position);
                var copie = Object.Instantiate(b.gameObject, racine.transform);
                // Battant G : celui dont la charnière est à gauche (x < 0), quel que soit le nom venu du FBX.
                copie.name = p.x < 0f ? "Battant G" : "Battant D";
                copie.transform.localPosition = new Vector3(p.x, 0f, 0f);
                copie.transform.localRotation = Quaternion.identity;
                copie.transform.localScale = Vector3.one;
                int s = p.x < 0f ? 1 : -1;
                var c = copie.AddComponent<BoxCollider>();
                c.center = new Vector3(s * L * 0.5f, H * 0.5f, 0f);
                c.size = new Vector3(L, H, E + 0.06f);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(racine, CheminPorte);
            return prefab;
        }
        finally { Object.DestroyImmediate(racine); }
    }

    // ---------- 3. Habillage_Etage3 ----------

    public static HabillageEtage Habillage(GameObject porte)
    {
        var h = AssetDatabase.LoadAssetAtPath<HabillageEtage>(CheminHabillage);
        if (h == null)
        {
            h = ScriptableObject.CreateInstance<HabillageEtage>();
            AssetDatabase.CreateAsset(h, CheminHabillage);
        }
        var h2 = AssetDatabase.LoadAssetAtPath<HabillageEtage>("Assets/Data/Salles/Habillage_Etage2.asset");
        HabillageEtage.Piece P(string nom, float poids) => new HabillageEtage.Piece { modele = M(nom), poids = poids };

        // Retour de Roman (17/12) : « trop carrelage de métal » : pavé de pierre irrégulier (comme aux étages 1 et 2),
        // de rares incrustations de laiton (filet dans un joint, rose des vents, plaque de repère).
        h.dalles = new List<HabillageEtage.Piece> { P("Sol3_Pave_A", 3f), P("Sol3_Pave_B", 3f), P("Sol3_Pave_C", 3f),
            P("Sol3_Pave_Fissure", 1.5f), P("Sol3_Pave_Casse", 0.6f), P("Sol3_Pave_Filet", 0.5f), P("Sol3_Pave_Plaque", 0.3f),
            P("Sol3_Pave_Rosace", 0.15f) };
        h.coteDalle = 2f;
        h.mursHauts = new List<HabillageEtage.Piece> { P("Mur3_A", 1f), P("Mur3_B", 1.5f) };
        h.longueurMurHaut = 4f;
        h.epaisseurVisuelle = 0.6f; // modules de 0,82 m (tuyaux, engrenages) : moins écrasés qu'à 0,4
        h.mursBas = new List<HabillageEtage.Piece>();
        if (h2 != null)
        {
            h.sousSol = h2.sousSol; h.shaderCoupe = h2.shaderCoupe; h.arase = h2.arase;
            h.materiauBrume = h2.materiauBrume; h.couleurBrume = h2.couleurBrume;
        }
        // Lampes à gaz à la place des torches ; pas encore de décors muraux (prochaine étape, sans rien de chevaleresque).
        h.torche = new HabillageEtage.DecorMural { modele = M("Lampe3_Gaz"), echelle = 1f, hauteur = 1.7f };
        h.hauteurFlamme = 0.48f;
        h.materiauFlamme = null;  // le globe brille de lui-même (Lueur.mat)
        h.decorsMuraux = new List<HabillageEtage.DecorMural>();
        // Ateliers habités : ni herbes, ni mousse, ni racines, ni lierre.
        h.plantesSol = new List<HabillageEtage.Piece>(); h.densiteSol = 0f;
        h.plantesPiedDeMur = new List<HabillageEtage.Piece>(); h.chancePiedDeMur = 0f;
        h.lierres = new List<HabillageEtage.Piece>(); h.chanceLierre = 0f;
        h.racines = new List<HabillageEtage.Piece>(); h.chanceRacine = 0f;
        h.moussesMurales = new List<HabillageEtage.Piece>(); h.chanceMousseMurale = 0f;
        h.moussesCrete = new List<HabillageEtage.Piece>(); h.chanceMousseCrete = 0f;
        h.herbesFissures = new List<HabillageEtage.Piece>(); h.densiteFissures = 0f;
        h.porteDouble = porte;
        h.demiLargeurBattants = L;
        h.hauteurJambages = 2.5f;
        // Lumière chaude et dorée des lampes à gaz, ambiance brune (plus de nuit bleutée).
        h.couleurFlamme = new Color(1f, 0.74f, 0.42f);
        h.intensiteTorche = 2.6f;
        h.porteeTorche = 8.5f;
        h.intensiteAmbianceSalle = 0.6f;
        h.couleurAmbianceSalle = new Color(1f, 0.8f, 0.58f);
        h.ambiance = new Color(0.21f, 0.19f, 0.18f);
        h.ambianceHorizon = new Color(0.14f, 0.12f, 0.11f);
        h.ambianceSol = new Color(0.06f, 0.05f, 0.045f);
        h.couleurLune = new Color(0.95f, 0.85f, 0.7f);
        h.intensiteLune = 0.25f;
        h.lumieresParPixel = 4;
        EditorUtility.SetDirty(h);
        return h;
    }

    // ---------- 4. Salle test ----------

    public static void Scene(HabillageEtage h)
    {
        // Salle test déjà ouverte : on la refait à sa place (seulement si elle n'a pas de modifications non enregistrées).
        var ouverte = SceneManager.GetSceneByPath(CheminScene);
        bool remplacer = ouverte.IsValid() && ouverte.isLoaded;
        if (remplacer && ouverte.isDirty)
        {
            Debug.LogWarning("Étage 3 : Test_Etage3 est ouverte avec des modifications non enregistrées : salle test non refaite.");
            return;
        }
        if (remplacer && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(ouverte, true);
        var avant = SceneManager.GetActiveScene();
        bool seule = remplacer && avant.path == CheminScene;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, seule ? NewSceneMode.Single : NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            const float W = 12f, P = 10f, e = 0.15f, porte = 3f;
            var salle = new GameObject("Salle test (etage 3)").transform;

            var sol = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sol.name = "Sol";
            sol.transform.SetParent(salle, false);
            sol.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            sol.transform.localScale = new Vector3(W, 0.2f, P);
            h.HabillerSol(sol.transform);

            float xn = W / 2 + e, zn = P / 2 + e, demi = porte / 2;
            // Mur du fond (nord, haut) avec une porte fermée au milieu et son linteau.
            float lg = xn + e - demi;
            h.Mur(salle, "Mur N (gauche)", new Vector3(-(demi + lg / 2), 0f, zn), lg, GenerateurEtage.MurHaut, false, false, Vector3.back);
            h.Mur(salle, "Mur N (droite)", new Vector3(demi + lg / 2, 0f, zn), lg, GenerateurEtage.MurHaut, false, false, Vector3.back);
            PoserPorte(h, salle, "Porte N (fermee)", new Vector3(0f, 0f, zn), Vector3.forward, false);
            h.Mur(salle, "Linteau N", new Vector3(0f, GenerateurEtage.HautPorte, zn), porte, GenerateurEtage.MurHaut - GenerateurEtage.HautPorte, false, false, Vector3.back, false);
            // Mur est (haut) avec une porte ouverte.
            float le = P / 2 - demi;
            h.Mur(salle, "Mur E (sud)", new Vector3(xn, 0f, -(demi + le / 2)), le, GenerateurEtage.MurHaut, true, false, Vector3.left);
            h.Mur(salle, "Mur E (nord)", new Vector3(xn, 0f, demi + le / 2), le, GenerateurEtage.MurHaut, true, false, Vector3.left);
            PoserPorte(h, salle, "Porte E (ouverte)", new Vector3(xn, 0f, 0f), Vector3.right, true);
            h.Mur(salle, "Linteau E", new Vector3(xn, GenerateurEtage.HautPorte, 0f), porte, GenerateurEtage.MurHaut - GenerateurEtage.HautPorte, true, false, Vector3.left, false);
            // Murs côté caméra : bas (coupés à 1 m).
            h.Mur(salle, "Mur S (bas)", new Vector3(0f, 0f, -zn), 2 * (xn + e), GenerateurEtage.MurBas, false, true, Vector3.forward);
            h.Mur(salle, "Mur O (bas)", new Vector3(-xn, 0f, 0f), P, GenerateurEtage.MurBas, true, true, Vector3.right);

            h.Eclairer(salle, salle, new[] { new RectInt(-(int)(W / 2), -(int)(P / 2), (int)W, (int)P) });

            // Ambiance de l'étage (comme EclairageEtage en jeu).
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = h.ambiance;
            RenderSettings.ambientEquatorColor = h.ambianceHorizon;
            RenderSettings.ambientGroundColor = h.ambianceSol;
            RenderSettings.skybox = null;
            var lune = new GameObject("Lumiere directionnelle").AddComponent<Light>();
            lune.type = LightType.Directional;
            lune.color = h.couleurLune;
            lune.intensity = h.intensiteLune;
            lune.shadows = LightShadows.Soft;
            lune.transform.rotation = Quaternion.Euler(50f, 30f, 0f);

            // Caméra du jeu : yaw 45°, pitch 40°, vers +x +z ; rendu deferred comme Demo_Etage1.
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.025f);
            cam.fieldOfView = 35f;
            cam.renderingPath = RenderingPath.DeferredShading;
            var rot = Quaternion.Euler(40f, 45f, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = new Vector3(0f, 0.5f, 0f) - rot * Vector3.forward * 24f;

            EditorSceneManager.SaveScene(scene, CheminScene);
        }
        finally
        {
            // Seule scène ouverte : elle reste ouverte (refaite) ; sinon on revient à la scène d'avant.
            if (!seule)
            {
                if (avant.IsValid()) SceneManager.SetActiveScene(avant);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    // Porte double au point donné (+z local = vers l'extérieur), fermée ou ouverte (battants tournés vers l'extérieur).
    static void PoserPorte(HabillageEtage h, Transform parent, string nom, Vector3 pos, Vector3 dehors, bool ouverte)
    {
        var go = new GameObject(nom).transform;
        go.SetParent(parent, false);
        go.localPosition = pos;
        go.localRotation = Quaternion.LookRotation(dehors);
        h.PorteDouble(go, 3f, false, out var g, out var d);
        if (!ouverte) return;
        if (g != null) g.localRotation = Quaternion.Euler(0f, -90f, 0f);
        if (d != null) d.localRotation = Quaternion.Euler(0f, 90f, 0f);
    }
}
