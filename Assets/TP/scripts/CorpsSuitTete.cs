
using UnityEngine;
using UnityEngine.InputSystem;

public class CorpsSuitTete : MonoBehaviour
{
    [Header("Référence du casque VR")]
    [SerializeField] private Transform tete;

    private Vector3 decalageLocal;
    private float decalageRotation;
    private bool calibre = false;

    void Start()
    {
        if (tete == null)
        {
            Debug.LogError("La caméra VR n'est pas assignée.", this);
            return;
        }

        Calibrer();
    }

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.cKey.wasPressedThisFrame)
        {
            Calibrer();
        }

        if (!calibre || tete == null)
            return;

        Quaternion rotationTete =
            Quaternion.Euler(0f, tete.eulerAngles.y, 0f);

        Vector3 positionHorizontale = new Vector3(
            tete.position.x,
            transform.position.y,
            tete.position.z
        );

        transform.position =
            positionHorizontale + rotationTete * decalageLocal;

        transform.rotation = rotationTete *
            Quaternion.Euler(0f, decalageRotation, 0f);
    }

    void Calibrer()
    {
        Quaternion rotationTete =
            Quaternion.Euler(0f, tete.eulerAngles.y, 0f);

        Vector3 difference = transform.position - tete.position;
        difference.y = 0f;

        decalageLocal =
            Quaternion.Inverse(rotationTete) * difference;

        decalageRotation =
            Mathf.DeltaAngle(tete.eulerAngles.y, transform.eulerAngles.y);

        calibre = true;

        Debug.Log("Calibration du corps terminée.");
    }
}
