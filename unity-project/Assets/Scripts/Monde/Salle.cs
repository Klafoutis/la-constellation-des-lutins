using System;
using System.Collections.Generic;
using UnityEngine;

// Une salle d'un étage (T36). Les salles forment un plan avec des embranchements (choix entre
// deux portes, culs-de-sac) et on peut revenir en arrière dans l'étage autant qu'on veut.
//
// - Toutes les portes sont ouvertes, sauf celles d'une salle en combat.
// - Quand un lutin vivant entre dans une salle pas encore faite, le combat démarre :
//   RoomEntered(étage, salle), toutes ses portes se ferment, ses ennemis se réveillent,
//   et le partenaire vivant resté dehors est amené à côté du premier lutin.
// - Quand tous ses ennemis sont morts : RoomCleared(étage, salle) et ses portes se rouvrent.
//   Dev A s'en sert pour la résurrection en duo, Dev C pour le score.
// - Une salle terminée le reste : on la retraverse librement, les ennemis ne reviennent pas.
// - Numéro de salle (score « étage-salle ») = rang de la salle parmi les salles terminées de
//   l'étage : la 4e salle faite est la salle 4, quel que soit le chemin pris.
// - Une salle sans ennemi (couloir, cul-de-sac avec un objet) est terminée dès qu'on y entre.
//   Si elle ne doit pas compter dans le score, décocher « Compte dans le score ».
public class Salle : MonoBehaviour
{
    public enum Etat { EnAttente, EnCombat, Terminee }

    [Tooltip("Zone de la salle, en coordonnées locales : un lutin dedans démarre la salle")]
    [SerializeField] Vector3 zoneCentre = new Vector3(0f, 1.5f, 0f);
    [SerializeField] Vector3 zoneTaille = new Vector3(11f, 3f, 11f);
    [Tooltip("Toutes les portes de la salle (fermées pendant son combat)")]
    [SerializeField] Porte[] portes = new Porte[0];
    [Tooltip("Décocher pour un couloir : la salle ne déclenche pas RoomEntered / RoomCleared")]
    [SerializeField] bool compteDansLeScore = true;
    [Tooltip("Coffre (prefab) qui apparaît quand la salle est terminée ; vide = pas de coffre")]
    [SerializeField] Coffre coffreEnFin;
    [Tooltip("Position du coffre, en coordonnées locales de la salle")]
    [SerializeField] Vector3 positionCoffre = Vector3.zero;
    [Tooltip("Chance que le coffre apparaisse quand la salle est terminée (0,3 = 30 %)")]
    [SerializeField, Range(0f, 1f)] float chanceCoffre = 0.5f;

    Bounds[] zonesEnPlus; // salle en L (GenerateurEtage) : deuxième rectangle
    readonly List<Ennemi> ennemis = new List<Ennemi>();
    int ennemisVivants;
    // Objectifs à détruire en plus des ennemis (braseros invocateurs) : la salle ne se termine pas avant.
    int objectifsRestants;
    Etage etage;

    public int NumeroEtage => etage != null ? etage.Numero : 1;
    public int NumeroSalle { get; private set; }  // 0 tant que la salle n'a pas été commencée
    public Etat EtatSalle { get; private set; } = Etat.EnAttente;
    public bool CombatEnCours => EtatSalle == Etat.EnCombat;

    public event Action<Salle> Demarree;
    public event Action<Salle> Terminee;

    void Awake()
    {
        etage = GetComponentInParent<Etage>();
        GetComponentsInChildren(true, ennemis);
        foreach (var e in ennemis)
        {
            e.Salle = this;
            e.Mort += OnEnnemiMort;
        }
        ennemisVivants = ennemis.Count;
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

    // Point ramené dans la pièce principale, à au moins « marge » mètres des murs (au sol, hauteur gardée).
    public Vector3 Ramener(Vector3 positionMonde, float marge)
    {
        var l = transform.InverseTransformPoint(positionMonde);
        float dx = Mathf.Max(0f, zoneTaille.x * 0.5f - marge), dz = Mathf.Max(0f, zoneTaille.z * 0.5f - marge);
        l.x = Mathf.Clamp(l.x, zoneCentre.x - dx, zoneCentre.x + dx);
        l.z = Mathf.Clamp(l.z, zoneCentre.z - dz, zoneCentre.z + dz);
        return transform.TransformPoint(l);
    }

    // Distance qu'on peut parcourir depuis un point dans une direction (au sol) avant d'arriver à « marge » d'un mur.
    public float Place(Vector3 positionMonde, Vector3 direction, float marge)
    {
        var l = transform.InverseTransformPoint(positionMonde);
        var d = transform.InverseTransformDirection(direction); d.y = 0f;
        if (d.sqrMagnitude < 1e-6f) return 0f;
        d.Normalize();
        float place = float.MaxValue;
        float dx = Mathf.Max(0f, zoneTaille.x * 0.5f - marge), dz = Mathf.Max(0f, zoneTaille.z * 0.5f - marge);
        if (Mathf.Abs(d.x) > 1e-4f) place = Mathf.Min(place, ((d.x > 0 ? zoneCentre.x + dx : zoneCentre.x - dx) - l.x) / d.x);
        if (Mathf.Abs(d.z) > 1e-4f) place = Mathf.Min(place, ((d.z > 0 ? zoneCentre.z + dz : zoneCentre.z - dz) - l.z) / d.z);
        return Mathf.Max(0f, place);
    }

    public bool Contient(Vector3 positionMonde)
    {
        var local = transform.InverseTransformPoint(positionMonde);
        if (zonesEnPlus != null)
            foreach (var z in zonesEnPlus) if (z.Contains(local)) return true;
        return new Bounds(zoneCentre, zoneTaille).Contains(local);
    }

    // Salle instanciée par GenerateurEtage, appelé juste après l'instanciation : zones (coordonnées locales,
    // la première remplace la zone par défaut, les autres pour une salle en L), portes construites par le
    // générateur et coffre de fin.
    public void Configurer(Bounds[] zones, Porte[] portes, Coffre coffre, Vector3 positionCoffre)
    {
        if (zones != null && zones.Length > 0)
        {
            zoneCentre = zones[0].center;
            zoneTaille = zones[0].size;
            zonesEnPlus = null;
            if (zones.Length > 1)
            {
                zonesEnPlus = new Bounds[zones.Length - 1];
                System.Array.Copy(zones, 1, zonesEnPlus, 0, zonesEnPlus.Length);
            }
        }
        this.portes = portes ?? new Porte[0];
        if (coffre != null) coffreEnFin = coffre;
        this.positionCoffre = positionCoffre;
    }

    void Demarrer(PlayerStats premier)
    {
        EtatSalle = Etat.EnCombat;
        if (compteDansLeScore)
        {
            NumeroSalle = etage != null ? etage.SallesTerminees + 1 : 1;
            GameEvents.RaiseRoomEntered(NumeroEtage, NumeroSalle);
        }

        AmenerLePartenaire(premier);
        Demarree?.Invoke(this);

        if (ennemisVivants <= 0 && objectifsRestants <= 0)
        {
            Terminer();
            return;
        }
        foreach (var porte in portes) if (porte != null) porte.Fermer();
        foreach (var e in ennemis) if (e != null && !e.EstMort) e.Reveiller();
    }

    // En duo, la salle démarre avec les deux lutins : le partenaire vivant resté dehors
    // arrive à côté du premier, un peu vers le centre de la salle.
    void AmenerLePartenaire(PlayerStats premier)
    {
        Vector3 versCentre = transform.position - premier.transform.position;
        versCentre.y = 0f;
        Vector3 cible = premier.transform.position + (versCentre.sqrMagnitude > 0.01f ? versCentre.normalized * 1.2f : Vector3.zero);

        foreach (var p in LutinsManager.Instance.Players)
        {
            if (p == null || p == premier || p.IsDead || Contient(p.transform.position)) continue;
            var controller = p.GetComponent<LutinController>();
            if (controller != null) controller.Teleport(cible);
        }
    }

    void OnEnnemiMort(Ennemi e)
    {
        ennemisVivants = Mathf.Max(0, ennemisVivants - 1);
        if (ennemisVivants == 0 && objectifsRestants <= 0 && EtatSalle == Etat.EnCombat) Terminer();
    }

    // Ennemi apparu pendant le combat (invocation) : compté et réveillé tout de suite.
    public void AjouterEnnemi(Ennemi e)
    {
        if (e == null || ennemis.Contains(e)) return;
        ennemis.Add(e);
        e.Salle = this;
        e.Mort += OnEnnemiMort;
        ennemisVivants++;
        if (EtatSalle == Etat.EnCombat) e.Reveiller();
    }

    public void AjouterObjectif() => objectifsRestants++;

    public void ObjectifAtteint()
    {
        objectifsRestants = Mathf.Max(0, objectifsRestants - 1);
        if (ennemisVivants == 0 && objectifsRestants == 0 && EtatSalle == Etat.EnCombat) Terminer();
    }

    void Terminer()
    {
        EtatSalle = Etat.Terminee;
        foreach (var porte in portes) if (porte != null) porte.Ouvrir();
        if (compteDansLeScore)
        {
            if (etage != null) etage.SalleTerminee(this);
            GameEvents.RaiseRoomCleared(NumeroEtage, NumeroSalle);
        }
        if (coffreEnFin != null && ennemis.Count > 0 && UnityEngine.Random.value < chanceCoffre)
        {
            var c = Instantiate(coffreEnFin, transform.TransformPoint(positionCoffre), transform.rotation, transform);
            c.Apparaitre();
        }
        Terminee?.Invoke(this);
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = EtatSalle == Etat.EnCombat ? Color.red : EtatSalle == Etat.Terminee ? Color.green : new Color(0.3f, 0.8f, 1f);
        Gizmos.DrawWireCube(zoneCentre, zoneTaille);
        if (zonesEnPlus != null) foreach (var z in zonesEnPlus) Gizmos.DrawWireCube(z.center, z.size);
    }
}
