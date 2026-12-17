using UnityEngine;

// Chaîne d'assemblage (étage 3) : un tapis roulant (rectangle au sol, posé sur l'enfant « Mecanique » de la salle,
// un composant par tapis) entraîne tout ce qui est dessus, lutins comme ennemis, dans le sens de la marche.
public class TapisRoulant : MonoBehaviour
{
    [Tooltip("Centre du tapis, dans le repère de la salle (parent)")]
    [SerializeField] Vector3 centre;
    [Tooltip("Demi-taille au sol (x, z) dans le repère de la salle")]
    [SerializeField] Vector2 demiTaille = new Vector2(1f, 4f);
    [Tooltip("Sens et vitesse (m/s) dans le repère de la salle")]
    [SerializeField] Vector3 vitesse = new Vector3(0f, 0f, 2f);

    public void Definir(Vector3 centreLocal, Vector2 demi, Vector3 vitesseLocale)
    {
        centre = centreLocal; demiTaille = demi; vitesse = vitesseLocale;
    }

    Transform salle;

    void Start() => salle = transform.parent != null ? transform.parent : transform;

    bool Dessus(Vector3 p)
    {
        var l = salle.InverseTransformPoint(p) - centre;
        return Mathf.Abs(l.x) <= demiTaille.x && Mathf.Abs(l.z) <= demiTaille.y && l.y < 1f;
    }

    void Update()
    {
        var pas = salle.TransformDirection(vitesse) * Time.deltaTime;
        pas.y = 0f;
        var m = LutinsManager.Instance;
        if (m != null)
            foreach (var p in m.Players)
            {
                if (p == null || p.IsDead || !Dessus(p.transform.position)) continue;
                var cc = p.GetComponent<CharacterController>();
                if (cc != null && cc.enabled) cc.Move(pas);
            }
        foreach (var e in Ennemi.Tous)
        {
            if (e == null || e.EstMort || !Dessus(e.transform.position)) continue;
            var cc = e.GetComponent<CharacterController>();
            if (cc != null && cc.enabled) cc.Move(pas);
        }
    }

    void OnDrawGizmosSelected()
    {
        var s = transform.parent != null ? transform.parent : transform;
        Gizmos.matrix = s.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
        Gizmos.DrawCube(centre + Vector3.up * 0.1f, new Vector3(demiTaille.x * 2f, 0.2f, demiTaille.y * 2f));
    }
}
