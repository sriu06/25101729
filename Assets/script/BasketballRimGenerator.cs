
using UnityEngine;

public class BasketballRimGenerator : MonoBehaviour
{
    public float radius = 0.45f;
    public float tubeRadius = 0.025f;
    public int segments = 48;

    void Start()
    {
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            float nextAngle = (i + 1) * Mathf.PI * 2f / segments;

            Vector3 start = new Vector3(
                Mathf.Cos(angle) * radius,
                0,
                Mathf.Sin(angle) * radius
            );

            Vector3 end = new Vector3(
                Mathf.Cos(nextAngle) * radius,
                0,
                Mathf.Sin(nextAngle) * radius
            );

            Vector3 direction = end - start;

            GameObject part = GameObject.CreatePrimitive(
                PrimitiveType.Cylinder
            );

            part.name = "RimPart";
            part.transform.SetParent(transform);

            part.transform.localPosition = (start + end) / 2f;
            part.transform.localRotation =
                Quaternion.FromToRotation(Vector3.up, direction);

            part.transform.localScale = new Vector3(
                tubeRadius * 2f,
                direction.magnitude / 2f,
                tubeRadius * 2f
            );
        }
    }
}
