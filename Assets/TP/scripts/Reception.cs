
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// TP2 : arrivée du camion au quai (touche T),
// puis distribution des tâches de manutention.
public class Reception : MonoBehaviour
{
    // Une tâche associe un carton à son emplacement.
    public sealed class Tache
    {
        public Transform Carton;
        public Transform Emplacement;
    }

    [Header("Camion")]
    [SerializeField] Transform camion;
    [SerializeField] Transform pointQuai;
    [SerializeField] float vitesseCamion = 3f;

    [Header("Cartons sur la palette")]
    [SerializeField] List<Transform> cartons;

    [Header("Emplacements de destination")]
    [SerializeField] List<Transform> emplacements;

    public static Reception Instance { get; private set; }
    public bool CamionAQuai { get; private set; }

    readonly Queue<Transform> cartonsLibres = new();
    readonly Queue<Transform> emplacementsLibres = new();

    bool enRoute;

    void Awake()
    {
        Instance = this;

        // Les cartons sont cachés au démarrage.
        foreach (Transform c in cartons)
            c.gameObject.SetActive(false);
    }

    void Update()
    {
        // Appuyer sur T pour faire arriver le camion.
        if (!enRoute &&
            Keyboard.current != null &&
            Keyboard.current.tKey.wasPressedThisFrame)
        {
            StartCoroutine(FaireArriver());
        }
    }

    IEnumerator FaireArriver()
    {
        enRoute = true;

        // Déplacement progressif du camion vers le quai.
        while ((camion.position - pointQuai.position).sqrMagnitude > 1e-4f)
        {
            camion.position = Vector3.MoveTowards(
                camion.position,
                pointQuai.position,
                vitesseCamion * Time.deltaTime
            );

            yield return null;
        }

        // Les cartons apparaissent lorsque le camion arrive.
        foreach (Transform c in cartons)
        {
            c.gameObject.SetActive(true);
            cartonsLibres.Enqueue(c);
        }

        // Enregistrer les emplacements disponibles.
        foreach (Transform e in emplacements)
            emplacementsLibres.Enqueue(e);

        CamionAQuai = true;

        Debug.Log(
            $"[Réception] Camion à quai : {cartonsLibres.Count} cartons à ranger"
        );
    }

    // Appelé par les opérateurs lorsqu'ils sont libres.
    public Tache DemanderTache()
    {
        if (!CamionAQuai ||
            cartonsLibres.Count == 0 ||
            emplacementsLibres.Count == 0)
        {
            return null;
        }

        return new Tache
        {
            Carton = cartonsLibres.Dequeue(),
            Emplacement = emplacementsLibres.Dequeue()
        };
    }
}
