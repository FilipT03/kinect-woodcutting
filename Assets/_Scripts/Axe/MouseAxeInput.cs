using UnityEngine;

public class MouseAxeInput : AxeInput
{
    [SerializeField] private Transform pivot;
    [SerializeField] private float armLength = 0.4f;
    [SerializeField] private float swingSensitivity = 4f, aimSensitivity = 0.02f, tiltStep = 5f;
    [SerializeField] private float readyAngle = 80f;
    [SerializeField] private float axeWeight = 0.08f;
    [SerializeField] private float maxSwingSpeed = 700f; // degrees/s

    private float currentAngle, targetAngle, angleVelocity;
    // relative to horizontal plane
    private float tilt = 45f;

    private void Awake()
    {
        currentAngle = readyAngle;
        targetAngle = readyAngle;
    }

    private void Update()
    {
        if (Input.GetMouseButton(0)) 
            Swing();
        else 
            Aim();

        currentAngle = Mathf.SmoothDamp(currentAngle, targetAngle, ref angleVelocity, axeWeight, maxSwingSpeed);
        UpdatePose();
    }

    private void Swing()
    {
        float change = Input.GetAxis("Mouse X") * swingSensitivity * (rightHanded ? 1f : -1f);
        targetAngle = Mathf.Clamp(targetAngle + change, -40f, 130f);
    }

    private void Aim()
    {
        targetAngle = readyAngle;
        tilt = Mathf.Clamp(tilt + Input.mouseScrollDelta.y * tiltStep, -30f, 60f);

        Vector3 position = pivot.localPosition;
        position.y = Mathf.Clamp(position.y + Input.GetAxis("Mouse Y") * aimSensitivity, 0.3f, 1.8f);
        pivot.localPosition = position;
    }

    private void UpdatePose()
    {
        float mirror = rightHanded ? 1f : -1f;
        Quaternion swing = pivot.rotation
                         * Quaternion.AngleAxis(tilt * mirror, Vector3.forward)
                         * Quaternion.AngleAxis(currentAngle * mirror, Vector3.up);
        Vector3 handleDirection = swing * Vector3.forward;
        Vector3 bladeDirection = swing * Vector3.left * mirror;

        CurrentPose = new Pose(pivot.position + handleDirection * armLength,
                               Quaternion.LookRotation(bladeDirection, handleDirection));
        PoseTime = Time.time;
    }
}