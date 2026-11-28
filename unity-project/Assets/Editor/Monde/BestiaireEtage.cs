using UnityEngine;

// Ennemis propres à un étage (étage 2 : gobelins, étage 3 : lutins steampunk), pour SalleTestBuilder.
// types[i] : prefab du type i ; places[i] : positions possibles de ce type dans une salle (coordonnées locales).
public class BestiaireEtage
{
    public GameObject[] types;
    public Vector3[][] places;
}
