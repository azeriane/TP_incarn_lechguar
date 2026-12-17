
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;

// TP2 : cycle de manutention d'un opérateur.
[RequireComponent(typeof(NavMeshAgent))]
public class Manutentionnaire : MonoBehaviour
{
    [Header("Composants")]
    [SerializeField] Animator animator;
    [SerializeField] Transform pointDePortage;
    [SerializeField] Rig rigPortage;
    [SerializeField] ReactionApproche reaction;

    [Header("Activité au poste")]
    [SerializeField] string activiteAuPoste =
        "Je vérifie la nouvelle implantation";

    public string Activite { get; private set; }
    public bool Bloque { get; private set; }

    NavMeshAgent agent;
    Vector3 poste;
    Quaternion orientationPoste;

    Reception.Tache tache;
    Transform cartonEnMain;

    bool saisieFaite;
    bool depotFait;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponent<Animator>();

        poste = transform.position;
        orientationPoste = transform.rotation;

        Activite = activiteAuPoste;
    }

    void Start()
    {
        animator.SetBool("AuPoste", true);
        StartCoroutine(Cycle());
    }

    void Update()
    {
        animator.SetFloat(
            "Vitesse",
            agent.velocity.magnitude,
            0.1f,
            Time.deltaTime
        );
    }

    IEnumerator Cycle()
    {
        while (true)
        {
            tache = Reception.Instance != null
                ? Reception.Instance.DemanderTache()
                : null;

            // Aucune tâche disponible : retour au poste.
            if (tache == null)
            {
                if ((transform.position - poste).sqrMagnitude > 0.25f)
                {
                    Activite = "Je retourne à mon poste";

                    yield return Aller(poste);

                    yield return Tourner(
                        poste + orientationPoste * Vector3.forward
                    );

                    animator.SetBool("AuPoste", true);

                    if (reaction != null)
                        reaction.enabled = true;
                }

                Activite = activiteAuPoste;

                yield return new WaitForSeconds(1f);
                continue;
            }

            // Désactiver la réaction de la séance 1.
            if (reaction != null)
                reaction.enabled = false;

            animator.SetBool("AuPoste", false);

            // 1. Aller chercher le carton.
            Activite = "Je vais chercher un carton au quai";

            yield return Aller(tache.Carton.position);
            yield return Tourner(tache.Carton.position);

            // 2. Ramasser le carton.
            Activite = "Je prends un carton";

            saisieFaite = false;
            animator.SetTrigger("Saisir");

            // Attendre l'Animation Event Saisie.
            yield return new WaitUntil(() => saisieFaite);

            // 3. Porter le carton.
            Activite =
                $"Je porte un carton vers {tache.Emplacement.name}";

            animator.SetBool("Porte", true);

            yield return Aller(tache.Emplacement.position);
            yield return Tourner(tache.Emplacement.position);

            // 4. Déposer le carton.
            Activite = "Je dépose le carton";

            depotFait = false;
            animator.SetTrigger("Deposer");

            // Attendre l'Animation Event Depot.
            yield return new WaitUntil(() => depotFait);

            animator.SetBool("Porte", false);
        }
    }

    // Déplacement vers le point du NavMesh le plus proche.
    IEnumerator Aller(Vector3 but)
    {
        var filtre = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };

        if (!NavMesh.SamplePosition(
            but,
            out NavMeshHit hit,
            1.5f,
            filtre))
        {
            Debug.LogWarning(
                $"{name} : aucun point du NavMesh près de {but}"
            );
            yield break;
        }

        agent.isStopped = false;
        agent.SetDestination(hit.position);

        while (true)
        {
            if (agent.pathPending)
            {
                yield return null;
                continue;
            }

            Bloque =
                agent.pathStatus != NavMeshPathStatus.PathComplete;

            if (Bloque)
            {
                agent.isStopped = true;

                yield return new WaitForSeconds(0.5f);

                agent.isStopped = false;
                agent.SetDestination(hit.position);
                continue;
            }

            if (agent.remainingDistance <= agent.stoppingDistance)
                break;

            yield return null;
        }

        Bloque = false;
    }

    // Orientation du personnage vers sa cible.
    IEnumerator Tourner(Vector3 cible)
    {
        Vector3 dir = cible - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 1e-4f)
            yield break;

        Quaternion vise = Quaternion.LookRotation(dir);

        agent.updateRotation = false;

        while (Quaternion.Angle(transform.rotation, vise) > 3f)
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                vise,
                240f * Time.deltaTime
            );

            yield return null;
        }

        agent.updateRotation = true;
    }

    // Animation Event : les mains touchent le carton.
    public void Saisie()
    {
        cartonEnMain = tache.Carton;

        cartonEnMain.SetParent(pointDePortage, true);

        StartCoroutine(Caler(cartonEnMain));

        if (rigPortage != null)
            rigPortage.weight = 1f;

        saisieFaite = true;
    }

    // Animation Event : le carton touche son emplacement.
    public void Depot()
    {
        cartonEnMain.SetParent(tache.Emplacement, true);

        StartCoroutine(Caler(cartonEnMain));

        cartonEnMain = null;

        if (rigPortage != null)
            rigPortage.weight = 0f;

        depotFait = true;
    }

    // Ajustement progressif de l'objet après son changement de parent.
    IEnumerator Caler(Transform objet, float duree = 0.4f)
    {
        Vector3 p0 = objet.localPosition;
        Quaternion r0 = objet.localRotation;

        for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
        {
            objet.localPosition =
                Vector3.Lerp(p0, Vector3.zero, t);

            objet.localRotation =
                Quaternion.Slerp(r0, Quaternion.identity, t);

            yield return null;
        }

        objet.localPosition = Vector3.zero;
        objet.localRotation = Quaternion.identity;
    }
}
