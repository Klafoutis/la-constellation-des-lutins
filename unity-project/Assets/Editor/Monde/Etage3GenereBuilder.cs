using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Étage 3 généré au hasard à chaque partie, comme les étages 1 et 2 : l'ancien étage 3 de démo (salles fixes) est
// vidé, l'objet « Etage 3 » ne garde que son point de départ et reçoit un GenerateurEtage avec la banque de l'étage 3
// (BanqueSallesEtage3Builder). L'étage suivant reste l'étage 4.
// Placement : l'étage 2 est à x = -3000 (x de -4000 à -2000) ; l'étage 3 est mis à x = -5000 (x de -6000 à -4000).
// Menu : Monde > Étage 3 > Brancher l'étage 3 généré dans la scène ouverte (DemoBuilder l'appelle aussi).
public static class Etage3GenereBuilder
{
    [MenuItem("Monde/Étage 3/Brancher l'étage 3 généré dans la scène ouverte")]
    public static void Menu()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Arrêter le mode Play d'abord."); return; }
        if (Brancher()) EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    public static bool Brancher()
    {
        Etage etage1 = null, etage3 = null, etage4 = null;
        foreach (var e in Object.FindObjectsByType<Etage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (e.Numero == 1) etage1 = e;
            else if (e.Numero == 3) etage3 = e;
            else if (e.Numero == 4) etage4 = e;
        }
        if (etage3 == null) { Debug.LogError("Étage 3 : pas d'objet Etage numéro 3 dans la scène."); return false; }

        var banque = BanqueSallesEtage3Builder.Construire(false);

        for (int i = etage3.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(etage3.transform.GetChild(i).gameObject);
        var point = new GameObject("PointDepart").transform;
        point.SetParent(etage3.transform, false);
        point.localPosition = new Vector3(0f, 0.1f, -11.5f); // replacé par le générateur selon le cap
        Champ(etage3, "pointDeDepart", point);

        var g = etage3.GetComponent<GenerateurEtage>();
        if (g == null) g = etage3.gameObject.AddComponent<GenerateurEtage>();
        Champ(g, "banque", banque);
        Champ(g, "etageSuivant", etage4);
        var g1 = etage1 != null ? etage1.GetComponent<GenerateurEtage>() : null;
        if (g1 != null) Champ(g, "coffre", new SerializedObject(g1).FindProperty("coffre").objectReferenceValue);
        etage3.transform.position = new Vector3(-5000f, 0f, 0f);
        var so = new SerializedObject(g);
        so.FindProperty("limites").rectIntValue = new RectInt(-1000, -1000, 2000, 2000);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(etage3.gameObject.scene);
        Debug.Log("Étage 3 : généré à chaque partie (banque " + banque.name + ").");
        return true;
    }

    static void Champ(Object o, string nom, Object valeur)
    {
        var so = new SerializedObject(o);
        so.FindProperty(nom).objectReferenceValue = valeur;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
