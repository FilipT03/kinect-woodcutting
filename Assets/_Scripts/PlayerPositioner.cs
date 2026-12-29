using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[DefaultExecutionOrder(50)]
public class PlayerPositioner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Trunk trunk;
    [SerializeField] private AxeSwing axeSwing;
    [SerializeField] private Transform axeBlade;
    [SerializeField] private GameObject axeVisual;

    [Header("Stance")]
    [Tooltip("Side of the trunk that is cut at the start.")]
    [SerializeField] private Vector3 startSide = Vector3.right;
    [SerializeField] private bool rightHanded = true;
    [SerializeField, Tunable(0.05f)] private float armExtension = 0.0f;
    [SerializeField, Tunable(0.02f, -0.5f)] private float sideOffset = 0.1f;
    [SerializeField, Tunable(5f, -90f)] private float bodyTurn = 25f;

    [Header("Movement")]
    [SerializeField] private ArmGesture gesture;
    [SerializeField] private bool useGesture = false;
    [SerializeField] private float orbitSpeed = 45f;
    [SerializeField] private float stepSpeed = 0.5f;

    [Header("Cameras")]
    [SerializeField] private Transform mainCamera;
    [SerializeField] private float cutHeight = 0.9f;
    [SerializeField, Tunable(0.1f)] private float cameraSide = 0.8f, cameraBack = 1.3f, cameraUp = 0.6f;
    [SerializeField] private Transform detailCamerasPivot;
    [SerializeField] private float detailSmoothTime = 0.5f;
    [SerializeField] private float detailDeadZone = 0.04f;
    [SerializeField] private float detailStartRadius = 0.1f;
    
    private Vector3 cutSide;
    private float detailTarget, detailVelocity;

    private float stanceAngle;
    private bool orbiting;
    private Vector3 cutForward;
    private Quaternion detailStartRotation;
    private Vector3[] startCameraPositions;
    private Camera[] detailCameras;

    private void Awake()
    {
        detailStartRotation = detailCamerasPivot.rotation;
        detailCameras = detailCamerasPivot.GetComponentsInChildren<Camera>();
        startCameraPositions = new Vector3[detailCameras.Length];
        for (int i = 0; i < detailCameras.Length; i++)
            startCameraPositions[i] = detailCameras[i].transform.localPosition;
    }

    private void Start()
    {
        Place();
        detailTarget = transform.position.y + cutHeight;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab)) SwitchSide();
        if (Input.GetKeyDown(KeyCode.C)) Place();         // recalibrate

        // Step in or out to widen the cut
        transform.position += cutForward * (Input.GetAxis("Vertical") * stepSpeed * Time.deltaTime);
        UpdateOrbit();
    }

    private void LateUpdate()
    {
        Vector3 toPlayer = Vector3.ProjectOnPlane(transform.position - trunk.transform.position, Vector3.up);
        if (trunk.TryGetCutHeight(toPlayer.normalized, out float height)
                    && Mathf.Abs(height - detailTarget) > detailDeadZone)
            detailTarget = height;

        Vector3 position = detailCamerasPivot.position;
        position.y = Mathf.SmoothDamp(position.y, detailTarget, ref detailVelocity, detailSmoothTime);
        detailCamerasPivot.position = position;
    }

    public void SetTrunk(Trunk trunk)
    {
        this.trunk = trunk;
    }

    public void SetRightHanded(bool value) 
    { 
        rightHanded = value; 
        Place(); 
    }

    public void Place()
    {
        ApplyStance();
        axeSwing.ResetSwing();
    }

    public void SwitchSide()
    {
        stanceAngle += 180f;
        Place();
    }

    private void UpdateOrbit()
    {
        int direction = ReadOrbitDirection();
        SetOrbiting(direction != 0);
        if (!orbiting) 
            return;

        stanceAngle -= direction * orbitSpeed * Time.deltaTime;
        ApplyStance();
    }

    // -1 left, 1 right, 0 none
    private int ReadOrbitDirection()
    {
        if (Input.GetKey(KeyCode.Q)) return -1;
        if (Input.GetKey(KeyCode.E)) return 1;
        return useGesture ? gesture.Direction : 0;
    }

    private void SetOrbiting(bool value)
    {
        if (orbiting == value) return;
        orbiting = value;
        // disable swinging while orbiting
        axeSwing.enabled = !orbiting;
        axeVisual.SetActive(!orbiting);
        if (!orbiting) Place();
    }

    private void ApplyStance()
    {
        Quaternion orbit = Quaternion.AngleAxis(stanceAngle, Vector3.up);

        Vector3 cuttingSide = orbit * Vector3.ProjectOnPlane(startSide, Vector3.up).normalized;
        cutSide = cuttingSide;
        cutForward = Vector3.Cross(cuttingSide, Vector3.up) * (rightHanded ? 1f : -1f);

        Vector3 cutPoint = trunk.transform.position + cuttingSide * trunk.Radius;
        cutPoint.y = transform.position.y;

        PlacePlayer(cutPoint, cuttingSide);
        PlaceMainCamera(cutPoint + Vector3.up * cutHeight, cuttingSide);
        detailCamerasPivot.rotation = orbit * detailStartRotation; 
        float scale = Mathf.Max(1f, trunk.Radius / detailStartRadius);
        for (int i = 0; i < detailCameras.Length; i++)
            detailCameras[i].transform.localPosition = startCameraPositions[i] * scale;
    }

    private void PlacePlayer(Vector3 cutPoint, Vector3 side)
    {
        float handleLength = axeSwing.transform.InverseTransformPoint(axeBlade.position).y;
        float reach = axeSwing.ArmLength * armExtension + handleLength;
        Quaternion turn = Quaternion.AngleAxis(rightHanded ? -bodyTurn : bodyTurn, Vector3.up);

        transform.SetPositionAndRotation(
            cutPoint - cutForward * reach + side * sideOffset,
            turn * Quaternion.LookRotation(cutForward));
    }

    private void PlaceMainCamera(Vector3 lookAt, Vector3 side)
    {
        mainCamera.position = lookAt + side * cameraSide
                            - cutForward * cameraBack + Vector3.up * cameraUp;
        mainCamera.LookAt(lookAt);
    }
}