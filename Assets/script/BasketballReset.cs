using UnityEngine;

public class BasketballReset : MonoBehaviour
{
    private Vector3 startPosition;
    private Quaternion startRotation;

    void Start()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    void Update()
    {
        if (transform.position.y < -2f ||
            transform.position.z < -5f ||
            transform.position.z > 5f ||
            Mathf.Abs(transform.position.x) > 5f)
        {
            ResetBall();
        }
    }

    void ResetBall()
    {
        Rigidbody rb = GetComponent<Rigidbody>();

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        transform.position = startPosition;
        transform.rotation = startRotation;
    }
}