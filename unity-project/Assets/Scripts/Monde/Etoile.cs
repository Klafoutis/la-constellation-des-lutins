using System;
using UnityEngine;

// Étoile posée au mur de la salle du boss (T32).
// Elle se récupère avec le bouton d'attaque, seulement quand la salle du boss est terminée.
// La récupérer déclenche StarCollected(étage) et ouvre l'escalier vers l'étage suivant.
[RequireComponent(typeof(SphereCollider))]
public class Etoile : MonoBehaviour, IInteractable
{
    [Tooltip("Escalier qui s'ouvre quand l'étoile est prise")]
    [SerializeField] SortieEtage sortie;
    [Tooltip("Visuel de l'étoile (scintille, puis disparaît quand elle est prise)")]
    [SerializeField] Transform visuel;
    [SerializeField] float vitesseRotation = 45f;

    Salle salle;
    Etage etage;
    bool prise;

    public bool EstPrise => prise;
    public int NumeroEtage => etage != null ? etage.Numero : 1;
    public event Action<Etoile> Prise;

    void Awake()
    {
        salle = GetComponentInParent<Salle>();
        etage = GetComponentInParent<Etage>();
        GetComponent<SphereCollider>().isTrigger = true;
    }

    public bool CanInteract(PlayerStats player) =>
        !prise && (salle == null || salle.EtatSalle == Salle.Etat.Terminee);

    public void Interact(PlayerStats player)
    {
        prise = true;
        if (visuel != null) visuel.gameObject.SetActive(false);
        GameEvents.RaiseStarCollected(etage != null ? etage.Numero : 1);
        Prise?.Invoke(this);
        if (sortie != null) sortie.Ouvrir();
    }

    void Update()
    {
        if (prise || visuel == null) return;
        visuel.Rotate(0f, 0f, vitesseRotation * Time.deltaTime, Space.Self);
        // Elle brille plus fort quand on peut la prendre.
        float pulse = salle == null || salle.EtatSalle == Salle.Etat.Terminee ? 1f + Mathf.Sin(Time.time * 4f) * 0.12f : 0.8f;
        visuel.localScale = Vector3.one * pulse;
    }
}
