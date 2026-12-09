using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Rigidbody))]
public class BasketballReset : MonoBehaviour
{
    public float fallDistance = 2f;
    public float maxDistance = 12f;
    private Rigidbody body;
    private XRGrabInteractable grab;
    private Vector3 startPosition;
    private Quaternion startRotation;
    void Awake()
    {
        body = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
        startPosition = transform.position;
        startRotation = transform.rotation;
    }
    void Update()
    {
        if (grab && grab.isSelected) return;
        if (transform.position.y < startPosition.y - fallDistance ||
            Vector3.Distance(transform.position, startPosition) > maxDistance) ResetBall();
    }
    public void ResetBall()
    {
        if (grab && grab.isSelected) return;
        body.position = startPosition;
        body.rotation = startRotation;
        if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
    }
}
