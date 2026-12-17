using UnityEngine;

// Petits mouvements de décor des ateliers de l'étage 3 (posé par ModelesEtage3Builder sur les pièces mobiles) :
// engrenages qui tournent, balancier d'horloge, panache de vapeur qui monte d'une cheminée ou d'une soupape.
// Rien ne bouge hors de l'écran (le rendu du parent n'est pas visible) : coût nul dans les salles non découvertes.
public class AnimationAtelier : MonoBehaviour
{
    public enum Genre { Rotation, Balancier, Fumee }

    public Genre genre;
    public Vector3 axe = Vector3.forward;   // axe local (rotation, balancier)
    public float vitesse = 20f;             // degrés par seconde (rotation) ; oscillations par seconde (balancier)
    public float amplitude = 18f;           // degrés (balancier)

    Quaternion depart;
    Renderer rendu;
    ParticleSystem fumee;
    float phase;

    void Start()
    {
        depart = transform.localRotation;
        rendu = GetComponentInChildren<Renderer>();
        if (rendu == null && transform.parent != null) rendu = transform.parent.GetComponentInChildren<Renderer>();
        phase = (transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.28f;
        if (genre == Genre.Fumee)
        {
            fumee = DangersEtage3.Vapeur(transform, Vector3.zero, new Color(0.85f, 0.86f, 0.9f, 0.5f), 0.7f, 0.5f, 2.2f, 0.12f);
            var em = fumee.emission; em.rateOverTime = 3f;
            fumee.Play();
        }
    }

    void Update()
    {
        bool visible = rendu == null || rendu.isVisible;
        if (fumee != null)
        {
            if (visible && !fumee.isPlaying) fumee.Play();
            else if (!visible && fumee.isPlaying) fumee.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            return;
        }
        if (!visible) return;
        if (genre == Genre.Rotation)
            transform.localRotation = depart * Quaternion.AngleAxis(vitesse * Time.time + phase * 30f, axe);
        else
            transform.localRotation = depart * Quaternion.AngleAxis(Mathf.Sin((Time.time * vitesse + phase) * Mathf.PI * 2f) * amplitude, axe);
    }
}
