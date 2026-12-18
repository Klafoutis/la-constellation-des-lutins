using UnityEngine;

// Tunique de la lutine selon la joueuse : les deux sœurs ont le même modèle, seul l'atlas change
// (Lutin1.mat tunique rouge, Lutin2.mat tunique bleue). Appelé par LutinsManager à l'apparition.
// Chaque matériau du joueur 1 trouvé sur le modèle est remplacé par celui du même rang pour l'autre joueuse ;
// les autres matériaux (lame astrale) ne changent pas.
public class TenueLutine : MonoBehaviour
{
    [Tooltip("Matériau du modèle par joueuse : [0] joueur 1 (celui du prefab), [1] joueur 2")]
    [SerializeField] Material[] tenues;

    public void Appliquer(int joueur)
    {
        if (tenues == null || tenues.Length == 0 || tenues[0] == null) return;
        var tenue = tenues[Mathf.Clamp(joueur - 1, 0, tenues.Length - 1)];
        if (tenue == null || tenue == tenues[0]) return;

        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool change = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] == tenues[0]) { mats[i] = tenue; change = true; }
            if (change) r.sharedMaterials = mats;
        }
    }
}
