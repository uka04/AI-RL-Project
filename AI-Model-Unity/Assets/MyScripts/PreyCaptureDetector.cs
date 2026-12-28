using UnityEngine;

public class PreyCaptureDetector : MonoBehaviour
{
    private PredatorPreyEnvironment environment;

    void Awake()
    {
        environment =
            GetComponentInParent<PredatorPreyEnvironment>();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.layer ==
            LayerMask.NameToLayer("Predator"))
        {
            environment.RequestCapture();
        }
    }
}