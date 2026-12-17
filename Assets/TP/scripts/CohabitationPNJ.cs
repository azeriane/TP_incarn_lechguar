
using UnityEngine.Animations.Rigging;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;
using TMPro;

public class CohabitationPNJ : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manutentionnaire manutentionnaire;
    [SerializeField] private ReactionApproche reaction;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Transform teteOperateur;
    [SerializeField] private Transform visiteur;
    [SerializeField] private Transform racineXR;
    [SerializeField] private GameObject bulle;
    [SerializeField] private TMP_Text texteBulle;
    [SerializeField] private Rig rigRegard;

    [Header("Perception")]
    [SerializeField] private LayerMask calquesDecor = ~0;
    [SerializeField] private float distanceAnnonce = 4f;
    [SerializeField] private float angleVision = 60f;
    [SerializeField] private float angleRegard = 15f;

    [Header("Passage")]
    [SerializeField] private float distanceDemander = 2f;
    [SerializeField] private float distanceRalentir = 1.2f;
    [SerializeField] private float facteurRalentissement = 0.5f;

    private float vitesseNormale;
    private bool bloqueAvant;
    private bool prochePassage;
    private bool bulleParNous;
    private string dernierMessage;

    private float merciJusqua;
    private float passageJusqua;
    private float prochainRegard;

    private Coroutine regardRoutine;

    void Start()
    {
        if (manutentionnaire == null)
            manutentionnaire = GetComponent<Manutentionnaire>();

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (reaction == null)
            reaction = GetComponent<ReactionApproche>();

        if (visiteur == null && Camera.main != null)
            visiteur = Camera.main.transform;

        if (agent != null)
            vitesseNormale = agent.speed;

        if (manutentionnaire == null || agent == null ||
            visiteur == null || teteOperateur == null)
        {
            Debug.LogError(name + " : références manquantes dans CohabitationPNJ.", this);
            enabled = false;
            return;
        }

        bloqueAvant = manutentionnaire.Bloque;
    }

    void Update()
    {
        float distance = Vector3.Distance(
            transform.position, visiteur.position);

        bool bloque = manutentionnaire.Bloque;

        // Le passage vient de se libérer.
        if (bloqueAvant && !bloque)
            merciJusqua = Time.time + 2f;

        bloqueAvant = bloque;

        // Ralentir lorsque l'opérateur contourne le visiteur.
        bool ralentir =
            !bloque &&
            agent.hasPath &&
            !agent.isStopped &&
            agent.velocity.sqrMagnitude > 0.01f &&
            distance < distanceRalentir;

        if (ralentir && !prochePassage)
            passageJusqua = Time.time + 1.8f;

        prochePassage = ralentir;

        agent.speed = ralentir
            ? vitesseNormale * facteurRalentissement
            : vitesseNormale;

        // Annonce de l'activité si le visiteur regarde l'opérateur.
        bool annonce =
            distance <= distanceAnnonce &&
            distance >= 2.6f &&
            VoitLeVisiteur() &&
            VisiteurRegardeOperateur();

        if (annonce && Time.time >= prochainRegard)
        {
            prochainRegard = Time.time + 2.5f;
            if (regardRoutine == null)
                regardRoutine = StartCoroutine(RegarderBrievement());
        }

        // Priorité des messages.
        string message = null;

        if (bloque && distance < distanceDemander)
        {
            message = "Pouvez-vous vous décaler ? Le passage est bloqué.";
        }
        else if (Time.time < merciJusqua)
        {
            message = "Merci, je peux passer.";
        }
        else if (Time.time < passageJusqua)
        {
            message = "Je passe derrière vous.";
        }
        else if (annonce)
        {
            message = manutentionnaire.Activite;
        }

        if (!string.IsNullOrEmpty(message))
            AfficherMessage(message);
        else
            MasquerMessage(distance);
    }

    bool VoitLeVisiteur()
    {
        Vector3 origine = teteOperateur.position;
        Vector3 direction = visiteur.position - origine;
        float distance = direction.magnitude;

        if (distance > distanceAnnonce || distance < 0.1f)
            return false;

        if (Vector3.Angle(
            transform.forward,
            Vector3.ProjectOnPlane(direction, Vector3.up)) > angleVision)
            return false;

        RaycastHit[] hits = Physics.RaycastAll(
            origine,
            direction.normalized,
            distance,
            calquesDecor,
            QueryTriggerInteraction.Ignore);

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Transform obstacle = hit.transform;

            // Ignorer le corps de l'opérateur et le XR Origin du visiteur.
            if (obstacle == transform || obstacle.IsChildOf(transform))
                continue;

            if (racineXR != null &&
                (obstacle == racineXR || obstacle.IsChildOf(racineXR)))
                continue;

            return false;
        }

        return true;
    }

    bool VisiteurRegardeOperateur()
    {
        Vector3 direction = teteOperateur.position - visiteur.position;

        return Vector3.Angle(visiteur.forward, direction) < angleRegard;
    }

    IEnumerator RegarderBrievement()
    {
        bool reactionActive = reaction != null && reaction.enabled;

        if (reactionActive)
            reaction.enabled = false;

        if (rigRegard != null)
            rigRegard.weight = 1f;

        yield return new WaitForSeconds(0.7f);

        if (rigRegard != null)
            rigRegard.weight = 0f;

        if (reactionActive && reaction != null)
            reaction.enabled = true;

        regardRoutine = null;
    }

    void AfficherMessage(string message)
    {
        if (bulle == null || texteBulle == null)
            return;

        if (dernierMessage != message)
        {
            texteBulle.text = message;
            dernierMessage = message;
        }

        bulle.SetActive(true);
        bulleParNous = true;
    }

    void MasquerMessage(float distance)
    {
        if (!bulleParNous)
            return;

        // Ne pas masquer la bulle lorsque ReactionApproche la contrôle.
        if (reaction != null && reaction.enabled && distance < 2.6f)
            return;

        if (bulle != null)
            bulle.SetActive(false);

        bulleParNous = false;
        dernierMessage = null;
    }

    void OnDisable()
    {
        if (agent != null && vitesseNormale > 0f)
            agent.speed = vitesseNormale;

        if (regardRoutine != null)
            StopCoroutine(regardRoutine);

        if (rigRegard != null)
            rigRegard.weight = 0f;
    }
}
