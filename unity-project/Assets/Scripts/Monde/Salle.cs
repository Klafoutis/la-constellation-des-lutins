using System;
using System.Collections.Generic;
using UnityEngine;

// Une salle d'un étage (T36).
// - Quand un lutin vivant entre dans la zone de la salle, elle démarre : RoomEntered(étage, salle),
//   les portes se ferment, les ennemis se réveillent, et le partenaire vivant resté dehors est amené
//   au point d'entrée (décision : en duo, la salle démarre avec les deux lutins).
// - Quand tous ses ennemis sont morts : RoomCleared(étage, salle) et la porte de sortie s'ouvre.
//   Dev A s'en sert pour la résurrection en duo, Dev C pour le score.
// - Une salle sans ennemi (salle du marchand, couloir) est terminée dès qu'on y entre.
public class Salle : MonoBehaviour
{
    public enum Etat { EnAttente, EnCombat, Terminee }

    [Tooltip("Zone de la salle, en coordonnées locales : un lutin dedans démarre la salle")]
    [SerializeField] Vector3 zoneCentre = new Vector3(0f, 1.5f, 0f);
    [SerializeField] Vector3 zoneTaille = new Vector3(11f, 3f, 11f);
    [Tooltip("Où arrive le partenaire amené dans la salle")]
    [SerializeField] Transform pointEntree;
    [Tooltip("Porte par laquelle on entre (fermée pendant le combat). Peut être vide pour la première salle.")]
    [SerializeField] Porte porteEntree;
    [Tooltip("Porte vers la salle suivante (s'ouvre quand la salle est terminée)")]
    [SerializeField] Porte porteSortie;

    readonly List<Ennemi> ennemis = new List<Ennemi>();
    int ennemisVivants;

    public int NumeroEtage { get; private set; } = 1;
    public int NumeroSalle { get; private set; } = 1;
    public Etat EtatSalle { get; private set; } = Etat.EnAttente;
    public bool CombatEnCours => EtatSalle == Etat.EnCombat;

    // Pour l'interface et le loot (« Terminer le combat en cours »).
    public event Action<Salle> Demarree;
    public event Action<Salle> Terminee;

    // Appelé par Etage pour numéroter la salle.
    public void Configurer(int etage, int salle)
    {
        NumeroEtage = etage;
        NumeroSalle = salle;
    }

    void Awake()
    {
        GetComponentsInChildren(true, ennemis);
        foreach (var e in ennemis)
        {
            e.Salle = this;
            e.Mort += OnEnnemiMort;
        }
        ennemisVivants = ennemis.Count;
    }

    void Start()
    {
        // Tant que la salle n'a pas démarré, sa porte de sortie est fermée.
        if (porteSortie != null) porteSortie.Fermer();
    }

    void Update()
    {
        if (EtatSalle != Etat.EnAttente) return;
        var lutins = LutinsManager.Instance;
        if (lutins == null) return;

        foreach (var p in lutins.Players)
        {
            if (p != null && !p.IsDead && Contient(p.transform.position))
            {
                Demarrer(p);
                return;
            }
        }
    }

    public bool Contient(Vector3 positionMonde)
    {
        var local = transform.InverseTransformPoint(positionMonde);
        var b = new Bounds(zoneCentre, zoneTaille);
        return b.Contains(local);
    }

    void Demarrer(PlayerStats premier)
    {
        EtatSalle = Etat.EnCombat;
        GameEvents.RaiseRoomEntered(NumeroEtage, NumeroSalle);

        // Le partenaire vivant resté dehors est amené dans la salle.
        foreach (var p in LutinsManager.Instance.Players)
        {
            if (p == null || p == premier || p.IsDead || Contient(p.transform.position)) continue;
            var controller = p.GetComponent<LutinController>();
            Vector3 cible = pointEntree != null ? pointEntree.position : premier.transform.position;
            if (controller != null) controller.Teleport(cible);
        }

        if (porteEntree != null) porteEntree.Fermer();
        Demarree?.Invoke(this);

        if (ennemisVivants <= 0)
        {
            Terminer();
            return;
        }
        foreach (var e in ennemis) if (e != null && !e.EstMort) e.Reveiller();
    }

    void OnEnnemiMort(Ennemi e)
    {
        ennemisVivants = Mathf.Max(0, ennemisVivants - 1);
        if (ennemisVivants == 0 && EtatSalle == Etat.EnCombat) Terminer();
    }

    void Terminer()
    {
        EtatSalle = Etat.Terminee;
        if (porteSortie != null) porteSortie.Ouvrir();
        GameEvents.RaiseRoomCleared(NumeroEtage, NumeroSalle);
        Terminee?.Invoke(this);
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = EtatSalle == Etat.EnCombat ? Color.red : new Color(0.3f, 0.8f, 1f);
        Gizmos.DrawWireCube(zoneCentre, zoneTaille);
    }
}
