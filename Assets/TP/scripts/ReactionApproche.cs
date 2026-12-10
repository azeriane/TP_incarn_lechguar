
using UnityEngine;
using UnityEngine.Animations.Rigging;
using TMPro;

public class ReactionApproche : MonoBehaviour
{
    [Header("Distances et comportement")]
    [SerializeField] float distanceEntree = 2.0f;
    [SerializeField] float distanceSortie = 2.6f;
    [SerializeField] float delaiReaction = 0.4f;
    [SerializeField] float vitesseRotation = 180f;

    [Header("Animation")]
    [SerializeField] Animator animator;
    [SerializeField] string parametreParle = "Parle";

    [Header("Regard et dialogue")]
    [SerializeField] Rig rigRegard;
    [SerializeField] GameObject bulle;
    [SerializeField] TMP_Text texteBulle;
    [SerializeField, TextArea]
    string phrase = "Bonjour ! Je vérifie la nouvelle implantation des rayonnages.";

    [SerializeField] AudioSource voix;

    Transform visiteur;
    Quaternion orientationPoste;
    float entreeZone = -1f;
    bool engage;

    void OnEnable()
    {
        orientationPoste = transform.rotation;
        entreeZone = -1f;
    }

    void OnDisable()
    {
        if (engage)
            Basculer(false);

        if (rigRegard != null)
            rigRegard.weight = 0f;
    }

    void Start()
    {
        if (Camera.main == null)
        {
            Debug.LogError("ReactionApproche : aucune caméra avec le tag MainCamera.");
            enabled = false;
            return;
        }

        visiteur = Camera.main.transform;

        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null)
        {
            Debug.LogError("ReactionApproche : Animator introuvable.");
            enabled = false;
            return;
        }

        if (bulle != null)
            bulle.SetActive(false);

        if (rigRegard != null)
            rigRegard.weight = 0f;
    }

    void Update()
    {
        if (visiteur == null) return;

        Vector3 versVisiteur = visiteur.position - transform.position;
        versVisiteur.y = 0f;

        float d = versVisiteur.magnitude;

        // Hystérésis : seuil d'entrée et seuil de sortie différents.
        if (d < distanceEntree && entreeZone < 0f)
            entreeZone = Time.time;

        if (d > distanceSortie)
            entreeZone = -1f;

        bool doitEngager =
            entreeZone >= 0f &&
            Time.time - entreeZone >= delaiReaction;

        if (doitEngager != engage)
            Basculer(doitEngager);

        // Rotation du corps vers le visiteur.
        Quaternion vise =
            engage && d > 0.1f
            ? Quaternion.LookRotation(versVisiteur)
            : orientationPoste;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            vise,
            vitesseRotation * Time.deltaTime
        );

        // Activation progressive du regard.
        if (rigRegard != null)
        {
            rigRegard.weight = Mathf.MoveTowards(
                rigRegard.weight,
                engage ? 1f : 0f,
                2f * Time.deltaTime
            );
        }

        // La bulle fait face au visiteur.
        if (bulle != null && bulle.activeSelf)
        {
            bulle.transform.rotation = Quaternion.LookRotation(
                bulle.transform.position - visiteur.position
            );
        }
    }

    void Basculer(bool versEngage)
    {
        engage = versEngage;

        animator.SetBool(parametreParle, engage);

        if (bulle != null)
            bulle.SetActive(engage);

        if (engage)
        {
            if (texteBulle != null)
                texteBulle.text = phrase;

            if (voix != null)
                voix.Play();
        }
        else
        {
            if (voix != null)
                voix.Stop();
        }
    }
}
