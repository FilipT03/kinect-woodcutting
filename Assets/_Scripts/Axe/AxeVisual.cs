using UnityEngine;

[DefaultExecutionOrder(100)] // after AxeSwing
public class AxeVisual : MonoBehaviour
{
    [SerializeField] private Transform axe;
    [SerializeField] private float followSpeed = 25f;

    private void LateUpdate()
    {
        float k = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.SetPositionAndRotation(
            Vector3.Lerp(transform.position, axe.position, k),
            axe.rotation
        );
    }
}