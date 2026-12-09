using UnityEngine;

// Projectile lancé en cloche par les gobelins de l'étage 2 (pavé arraché du sol, fiole de poison).
// Il passe au-dessus des murs bas et retombe là où était le lutin. Son ombre au sol montre l'endroit
// de la chute pendant tout le vol : petite et pâle au départ, elle grossit et fonce jusqu'à couvrir la
// zone de dégâts à l'impact. On a le temps de s'écarter ou d'esquiver. (Grenade : disque coloré.)
// À l'arrivée, tous les lutins dans le rayon d'impact sont touchés (sauf pendant l'esquive).
// Grenade électrique (étage 3) : elle reste au sol, clignote pendant sa mèche, puis explose.
// Fiole : en plus, les lutins touchés sont empoisonnés (PoisonLutin), sauf si un point d'armure a bloqué le coup.
public class ProjectileEnCloche : MonoBehaviour
{
    public enum Effet { Eclat, Pierre, Poison }
    [Tooltip("Effet à l'impact : éclat simple (grenade), pavé (poussière, gravats), fiole (éclaboussure de poison)")]
    [SerializeField] Effet effet = Effet.Eclat;
    [SerializeField] float rayonImpact = 1f;
    [Tooltip("Hauteur du sommet de la cloche, au-dessus de la ligne départ → arrivée")]
    [SerializeField] float hauteur = 2.5f;
    [Tooltip("Rotation pendant le vol (degrés/s)")]
    [SerializeField] float tournoiement = 300f;
    [SerializeField] Color couleurMarqueur = new Color(0.75f, 0.2f, 0.12f);
    [Tooltip("Couleur de l'éclat à l'impact (poussière du pavé, nuage de poison…)")]
    [SerializeField] Color couleurImpact = new Color(0.55f, 0.5f, 0.45f);
    [Tooltip("Tremblement de la caméra à l'impact (0 = aucun)")]
    [SerializeField] float tremblement = 0f;

    [Tooltip("Temps au sol avant l'explosion (s) : 0 = explose en touchant le sol (pavé, fiole), > 0 = grenade")]
    [SerializeField] float meche = 0f;

    [Header("Poison (fioles)")]
    [Tooltip("Dégâts de poison par seconde (0 = pas de poison)")]
    [SerializeField] float poisonParSeconde = 0f;
    [SerializeField] float dureePoison = 4f;
    [Tooltip("Faux : le poison laisse au moins 1 PV au lutin")]
    [SerializeField] bool poisonPeutTuer = false;

    Vector3 depart, arrivee;
    float duree, t, degats, facteur = 1f;
    Transform marqueur;
    bool lance, auSol;
    float tMeche;
    Renderer renduMarqueur;
    Material matOmbre;
    static Texture2D texOmbre;
    bool Ombre => effet != Effet.Eclat;

    public float RayonImpact => rayonImpact;

    // arrivee : point au sol visé. facteurDifficulte multiplie aussi le poison.
    public void Lancer(Vector3 pointArrivee, float dureeVol, float degatsImpact, float facteurDifficulte)
    {
        depart = transform.position;
        arrivee = pointArrivee;
        duree = Mathf.Max(0.1f, dureeVol);
        degats = degatsImpact;
        facteur = facteurDifficulte;
        t = 0f;
        lance = true;
        marqueur = CreerMarqueur();
    }

    void Update()
    {
        if (!lance || Time.deltaTime <= 0f) return;
        if (auSol)
        {
            // Grenade posée : le disque clignote de plus en plus vite jusqu'à l'explosion.
            tMeche += Time.deltaTime;
            float vitesseClignote = Mathf.Lerp(4f, 14f, tMeche / meche);
            if (renduMarqueur != null) renduMarqueur.enabled = Mathf.Repeat(tMeche * vitesseClignote, 1f) < 0.6f;
            if (tMeche >= meche) Impact();
            return;
        }
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / duree);
        transform.position = Vector3.Lerp(depart, arrivee, k) + Vector3.up * (hauteur * 4f * k * (1f - k));
        transform.Rotate(tournoiement * Time.deltaTime, tournoiement * 0.6f * Time.deltaTime, 0f, Space.Self);

        if (marqueur != null)
        {
            if (Ombre)
            {
                // L'ombre grossit et fonce à mesure que le projectile approche du sol.
                float e = k * k;
                float r = rayonImpact * 2f * Mathf.Lerp(0.3f, 1.05f, e);
                marqueur.localScale = new Vector3(r, r, 1f);
                matOmbre.color = new Color(0.06f, 0.03f, 0.08f, Mathf.Lerp(0.2f, 0.8f, e));
            }
            else
            {
                // Le disque grandit à mesure que le projectile approche.
                float r = rayonImpact * 2f * Mathf.Lerp(0.35f, 1f, k);
                marqueur.localScale = new Vector3(r, 0.01f, r);
            }
        }
        if (k >= 1f)
        {
            if (meche > 0f) { auSol = true; tMeche = 0f; transform.position = arrivee + Vector3.up * 0.15f; }
            else Impact();
        }
    }

    void Impact()
    {
        lance = false;
        var m = LutinsManager.Instance;
        if (m != null)
        {
            foreach (var p in m.Players)
            {
                if (p == null || p.IsDead || p.IsInvincible) continue; // esquivé
                Vector3 d = p.transform.position - arrivee;
                if (Mathf.Abs(d.y) > 1.5f) continue;
                d.y = 0f;
                if (d.magnitude > rayonImpact + 0.35f) continue;
                bool bloqueParArmure = p.Armor >= 1f;
                p.TakeDamage(degats, arrivee);
                if (poisonParSeconde > 0f && !bloqueParArmure)
                    PoisonLutin.Appliquer(p, poisonParSeconde * facteur, dureePoison, poisonPeutTuer);
            }
        }
        if (tremblement > 0f) LutinCamera.Shake(tremblement);
        switch (effet)
        {
            case Effet.Pierre: ImpactsGobelins.Pave(arrivee, rayonImpact); break;
            case Effet.Poison: ImpactsGobelins.Fiole(arrivee, rayonImpact); break;
            default: EclatImpact.Creer(arrivee, rayonImpact, couleurImpact); break;
        }
        if (marqueur != null) Destroy(marqueur.gameObject);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (marqueur != null) Destroy(marqueur.gameObject);
        if (matOmbre != null) Destroy(matOmbre);
    }

    Transform CreerMarqueur()
    {
        if (Ombre) return CreerOmbre();
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Chute " + name;
        Destroy(go.GetComponent<Collider>());
        go.transform.position = arrivee + Vector3.up * 0.03f;
        var r = go.GetComponent<Renderer>();
        renduMarqueur = r;
        r.material.color = couleurMarqueur;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    // Ombre ronde et floue posée à plat au point de chute (quad + dégradé radial, sans ombre portée).
    Transform CreerOmbre()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Ombre " + name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetPositionAndRotation(arrivee + Vector3.up * 0.04f, Quaternion.Euler(90f, 0f, 0f));
        var r = go.GetComponent<Renderer>();
        renduMarqueur = r;
        matOmbre = new Material(Shader.Find("Sprites/Default")) { mainTexture = TextureOmbre(), renderQueue = 3001 };
        r.sharedMaterial = matOmbre;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.transform.localScale = Vector3.zero;
        return go.transform;
    }

    // Disque plein au centre, bord adouci (le dernier quart du rayon s'estompe).
    static Texture2D TextureOmbre()
    {
        if (texOmbre != null) return texOmbre;
        const int n = 64;
        texOmbre = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "OmbreProjectile" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, d));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * a * Mathf.Lerp(1f, 0.85f, d)));
            }
        texOmbre.SetPixels32(px);
        texOmbre.Apply();
        return texOmbre;
    }
}
