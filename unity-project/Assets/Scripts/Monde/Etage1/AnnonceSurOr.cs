using UnityEngine;

// Annonce d'attaque au sol (cône, ligne, cercle, chute de flamme) : dans la salle du trésor, le lit de pièces d'or
// recouvre le sol et cachait les annonces (Roman, 14/12). Chaque image, après leur placement, elles remontent
// juste au-dessus de l'or (point le plus haut de l'or sous elles) ; ailleurs elles restent au sol.
public class AnnonceSurOr : MonoBehaviour
{
    float hauteurBase;
    Renderer rendu;

    void Awake()
    {
        hauteurBase = transform.localPosition.y;
        rendu = GetComponent<Renderer>();
    }

    void LateUpdate()
    {
        if (!SalleTresor.IlYADeLOr) return;
        var lp = transform.localPosition;
        lp.y = hauteurBase;
        transform.localPosition = lp;
        if (rendu == null) return;
        var b = rendu.bounds;
        float haut = float.NegativeInfinity;
        for (int i = -1; i <= 1; i++)
            for (int k = -1; k <= 1; k++)
                haut = Mathf.Max(haut, SalleTresor.HauteurOr(b.center + new Vector3(b.extents.x * 0.8f * i, 0f, b.extents.z * 0.8f * k)));
        float sol = transform.position.y;
        if (haut + 0.04f > sol) transform.position += Vector3.up * (haut + 0.04f - sol);
    }
}
