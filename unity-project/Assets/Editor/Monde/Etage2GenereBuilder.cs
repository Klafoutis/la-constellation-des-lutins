using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Étage 2 généré au hasard à chaque partie, comme l'étage 1 : l'ancien étage 2 de démo (salles fixes faites par
// Etage2Builder) est vidé, l'objet « Etage 2 » ne garde que son point de départ et reçoit un GenerateurEtage avec la
// banque de l'étage 2 (BanqueSallesEtage2Builder). L'étage suivant reste l'étage 3.
// Placement : l'étage 1 occupe x de -2000 à 0 ; l'étage 2 est mis à x = -3000 (x de -4000 à -2000), loin de tout.
// Menu : Monde > Étage 2 > Brancher l'étage 2 généré dans la scène ouverte (DemoBuilder l'appelle aussi).
public static class Etage2GenereBuilder
{
    [MenuItem("Monde/Étage 2/Brancher l'étage 2 généré dans la scène ouverte")]
    public static void Menu()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Arrêter le mode Play d'abord."); return; }
        if (Brancher()) EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    public static bool Brancher()
    {
        Etage etage1 = null, etage2 = null, etage3 = null;
        foreach (var e in Object.FindObjectsByType<Etage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (e.Numero == 1) etage1 = e;
            else if (e.Numero == 2) etage2 = e;
            else if (e.Numero == 3) etage3 = e;
        }
        if (etage2 == null) { Debug.LogError("Étage 2 : pas d'objet Etage numéro 2 dans la scène."); return false; }

        var banque = BanqueSallesEtage2Builder.Construire(false);

        for (int i = etage2.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(etage2.transform.GetChild(i).gameObject);
        var point = new GameObject("PointDepart").transform;
        point.SetParent(etage2.transform, false);
        point.localPosition = new Vector3(0f, 0.1f, -11.5f); // replacé par le générateur selon le cap
        Champ(etage2, "pointDeDepart", point);

        var g = etage2.GetComponent<GenerateurEtage>();
        if (g == null) g = etage2.gameObject.AddComponent<GenerateurEtage>();
        Champ(g, "banque", banque);
        Champ(g, "etageSuivant", etage3);
        var g1 = etage1 != null ? etage1.GetComponent<GenerateurEtage>() : null;
        if (g1 != null) Champ(g, "coffre", new SerializedObject(g1).FindProperty("coffre").objectReferenceValue);
        etage2.transform.position = new Vector3(-3000f, 0f, 0f);
        var so = new SerializedObject(g);
        so.FindProperty("limites").rectIntValue = new RectInt(-1000, -1000, 2000, 2000);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(etage2.gameObject.scene);
        Debug.Log("Étage 2 : généré à chaque partie (banque " + banque.name + ").");
        return true;
    }

    static void Champ(Object o, string nom, Object valeur)
    {
        var so = new SerializedObject(o);
        so.FindProperty(nom).objectReferenceValue = valeur;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
