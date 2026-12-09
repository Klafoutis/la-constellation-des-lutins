using System.Collections.Generic;
using UnityEngine;

// Banque de salles d'un étage : GenerateurEtage en tire « nombreATirer » au hasard (sans remise, ordre
// aléatoire) à chaque partie, puis ajoute la salle du marchand (accrochée à la dernière) et celle du boss.
// Étage 1 : Assets/Data/Salles/BanqueSalles_Etage1.asset, rempli par le menu
// « Monde > Construire la banque de salles de l'étage 1 ».
[CreateAssetMenu(menuName = "Monde/Banque de salles", fileName = "BanqueSalles")]
public class BanqueSalles : ScriptableObject
{
    public int etage = 1;
    [Tooltip("Salles de combat de l'étage (prefabs avec ModeleSalle)")]
    public List<ModeleSalle> salles = new List<ModeleSalle>();
    [Min(1)] public int nombreATirer = 10;
    [Tooltip("Salle annexe sans combat, accrochée à la dernière salle")]
    public ModeleSalle salleMarchand;
    [Tooltip("Salle du boss : étoile au mur du fond (+z local), escalier vers l'étage suivant")]
    public ModeleSalle salleBoss;
    [Tooltip("Décor du hall d'entrée (départ de l'étage) : grande porte, colonnes, braseros… La sortie est vers +z local.")]
    public GameObject decorDepart;
    [Tooltip("Côté du hall d'entrée carré, en mètres (pair) : 16 à l'étage 1. Le décor de départ doit tenir dedans.")]
    [Min(6)] public int tailleHall = 16;
    [Tooltip("Trou dans le sol du hall (escalier d'arrivée), dans le repère du décor de départ (x, z), bords sur des demi-mètres alignés aux cases. Vide : pas de trou.")]
    public Rect trouHall;

    [Header("Fausses portes")]
    [Range(0f, 1f)] public float chanceFaussePorte = 0.33f;
    [Tooltip("Part des fausses portes visiblement condamnées (planches, chaîne) ; les autres ressemblent aux vraies")]
    [Range(0f, 1f)] public float chanceCondamnee = 0.5f;

    [Header("Habillage (modèles 3D des sols et murs ; vide = cubes provisoires)")]
    public HabillageEtage habillage;

    [Header("Matériaux (provisoires) des murs, sols de couloir et portes")]
    public Material sol;
    public Material murHaut;
    public Material murBas;
    public Material porteBois;
    public Material grille;
    public Material planches;
    public Material chaine;
    public Material noir;
    [Tooltip("Masse de mur entre les salles et zones non découvertes du brouillard (pierre sombre)")]
    public Material masse;
}
