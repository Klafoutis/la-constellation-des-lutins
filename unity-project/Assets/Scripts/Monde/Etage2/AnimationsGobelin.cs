using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Étage 2 — fait jouer les animations du modèle vivant d'un gobelin (FBX Blender + Animator).
// Paramètres de l'Animator (ceux qui manquent sont ignorés) :
//   Vitesse (float, 0 = immobile, 1 = pas normal), Annonce (bool), Touche (trigger), Mort (trigger).
// Les coups (Attaque, Combo) sont envoyés par le script de l'ennemi lui-même (ex. GobelinEpee), ou par ce composant
// quand l'attaque part si « declencherAttaque » est coché (ex. gobelin aux fioles : lancer, la fiole tenue disparaît un temps).
// Mort : il s'effondre (clip « Mort »), puis disparaît dans un nuage de fumée (FumeeMort) ; le modèle est réduit à rien
// (on ne coupe pas ses rendus : le brouillard des salles les rallumerait).
[RequireComponent(typeof(Ennemi))]
public class AnimationsGobelin : MonoBehaviour
{
    [SerializeField] Animator animator;
    [Tooltip("Vitesse (m/s) pour laquelle l'animation de marche joue à vitesse normale")]
    [SerializeField] float vitesseMarche = 2.5f;
    [Tooltip("Temps entre la mort et le nuage de fumée (le temps de s'effondrer)")]
    [SerializeField] float delaiFumee = 1.5f;
    [Tooltip("Matériau des particules du nuage de disparition (FumeeMort)")]
    [SerializeField] Material materiauFumee;
    [Tooltip("Envoie le trigger Attaque quand l'attaque part (ennemis sans combo)")]
    [SerializeField] bool declencherAttaque;
    [Tooltip("Objet tenu qui part avec l'attaque (fiole) : caché puis rendu après un délai")]
    [SerializeField] GameObject objetLance;
    [SerializeField] float delaiReapparition = 1.0f;

    static readonly int VitesseId = Animator.StringToHash("Vitesse");
    static readonly int AnnonceId = Animator.StringToHash("Annonce");
    static readonly int ToucheId = Animator.StringToHash("Touche");
    static readonly int MortId = Animator.StringToHash("Mort");
    static readonly int AttaqueId = Animator.StringToHash("Attaque");
    static readonly int ModeId = Animator.StringToHash("Mode");

    Ennemi ennemi;
    readonly HashSet<int> parametres = new HashSet<int>();
    Vector3 dernierePosition;
    float vitesseLissee;

    void Awake()
    {
        ennemi = GetComponent<Ennemi>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) foreach (var p in animator.parameters) parametres.Add(p.nameHash);
        // Coup reçu, attaque, mort : on joue l'état directement (fondu court) plutôt que par un trigger, qui peut
        // rester en attente pendant une transition et partir trop tard, ou sortir l'animation de mort.
        ennemi.Touche += _ => Jouer("Touche", 0.05f);
        ennemi.AttaqueLancee += _ =>
        {
            if (parametres.Contains(AnnonceId)) animator.SetBool(AnnonceId, false);   // sinon l'annonce reprendrait la main
            if (declencherAttaque)
                Jouer(parametres.Contains(ModeId) && animator.GetInteger(ModeId) == 1 ? "AttaqueBalayage" : "Attaque", 0.04f);
            if (objetLance != null) StartCoroutine(Relancer());
        };
        ennemi.Mort += _ => { Mourir(); StartCoroutine(Disparaitre()); };
        dernierePosition = transform.position;
    }

    void Update()
    {
        if (animator == null || ennemi.EstMort || Time.deltaTime <= 0f) return;
        Vector3 d = transform.position - dernierePosition;
        d.y = 0f;
        dernierePosition = transform.position;
        vitesseLissee = Mathf.Lerp(vitesseLissee, d.magnitude / Time.deltaTime, 1f - Mathf.Exp(-12f * Time.deltaTime));
        if (parametres.Contains(VitesseId)) animator.SetFloat(VitesseId, vitesseLissee / Mathf.Max(0.1f, vitesseMarche));
        if (parametres.Contains(AnnonceId)) animator.SetBool(AnnonceId, ennemi.EnAnnonce);
    }

    void Jouer(string etat, float fondu)
    {
        if (animator == null || ennemi.EstMort && etat != "Mort") return;
        int h = Animator.StringToHash(etat);
        if (animator.HasState(0, h)) animator.CrossFadeInFixedTime(h, fondu, 0);
    }

    void Mourir()
    {
        if (animator == null) return;
        if (parametres.Contains(AnnonceId)) animator.SetBool(AnnonceId, false);
        if (parametres.Contains(VitesseId)) animator.SetFloat(VitesseId, 0f);
        OublierTriggers();
        Jouer("Mort", 0.08f);
    }

    // Mort : plus aucun trigger (attaque du combo, coup reçu…) ne doit faire sortir de l'état Mort.
    void OublierTriggers()
    {
        foreach (int id in new[] { AttaqueId, ToucheId, MortId })
            if (parametres.Contains(id)) animator.ResetTrigger(id);
    }

    void LateUpdate()
    {
        if (animator != null && ennemi.EstMort) OublierTriggers();
    }

    IEnumerator Relancer()
    {
        objetLance.SetActive(false);
        yield return new WaitForSeconds(delaiReapparition);
        if (!ennemi.EstMort) objetLance.SetActive(true);
    }

    IEnumerator Disparaitre()
    {
        yield return new WaitForSeconds(delaiFumee);
        Vector3 centre = transform.position + Vector3.up * 0.3f + transform.forward * 0.3f;
        FumeeMort.Creer(centre, materiauFumee);
        yield return new WaitForSeconds(0.12f);
        if (animator != null) animator.transform.localScale = Vector3.zero;
    }
}
