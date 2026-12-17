using UnityEngine;

// Réveil gnome géant du dortoir (étage 3) : lancé par DortoirLutins, il tremble de plus en plus fort jusqu'à la
// sonnerie, son marteau (enfant « Marteau ») bat entre les deux cloches.
public class ReveilGnome : MonoBehaviour
{
    Transform marteau, corps;
    Quaternion repos;
    Vector3 posCorps;
    float debut, fin;
    bool actif;

    void Awake()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "Marteau") marteau = t;
        if (marteau != null) repos = marteau.localRotation;
        corps = transform.childCount > 0 ? transform.GetChild(0) : null;
        if (corps != null) posCorps = corps.localPosition;
    }

    public void Lancer(float duree) { debut = Time.time; fin = Time.time + duree; actif = true; }

    // Après la sonnerie : il sonne encore un peu, puis s'arrête.
    public void Arreter() { fin = Time.time + 1.5f; }

    void Update()
    {
        if (!actif) return;
        if (Time.time > fin) { Repos(); return; }
        float t = Mathf.InverseLerp(debut, fin, Time.time);
        float force = Mathf.Lerp(0.15f, 1f, t * t);
        if (marteau != null) marteau.localRotation = repos * Quaternion.Euler(0f, Mathf.Sin(Time.time * 40f) * 35f * force, 0f);
        if (corps != null) corps.localPosition = posCorps + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * 0.02f * force;
    }

    void Repos()
    {
        actif = false;
        if (marteau != null) marteau.localRotation = repos;
        if (corps != null) corps.localPosition = posCorps;
    }
}
