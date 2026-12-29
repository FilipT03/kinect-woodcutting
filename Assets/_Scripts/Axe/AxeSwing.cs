using TemplateScripts;
using UnityEngine;
using UnityEngine.Serialization;

public class AxeSwing : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Trunk trunk;
    [SerializeField] private AxeInput mouseInput, kinectInput;
    [SerializeField] private Transform[] edgePoints;

    [Header("Audio")]
    [SerializeField] private AudioClip choppingSound;
    [SerializeField] private float choppingVolume = 1f;

    [Header("Hit criteria")]
    [SerializeField, Tunable(0.1f)] private float minSpeed = 2f;
    [SerializeField, Tunable(0.05f)] private float minTravel = 0.4f;
    [SerializeField, Tunable(0.1f)] private float neededSpeed = 6f;
    [SerializeField, Tunable(1f)] private float speedDecay = 10f;
    public float NeededSpeed { get => neededSpeed;  set => neededSpeed = value; }

    [Header("Depth")]
    [SerializeField] private float baseDepth = 0.05f;
    [SerializeField] private float bladeDepth = 0.1f;
    [Tooltip("Exponent used for scaling the hit strength.")]
    [SerializeField] private float speedCurve = 0.5f;
    [Tooltip("Sharpness 1 cuts hardness 1 to maxDepth. Twice the depth needs sharpness 2 or hardness 0.5.")]
    [SerializeField] private float axeSharpness = 1f;

    [Header("Release")]
    [SerializeField, Tunable(0.01f)] private float stuckPull = 0.15f, blockedPull = 0.03f;
    [SerializeField] private float returnTime = 0.12f;

    private AxeInput input;
    private int lastResetCount;

    private Vector3[] edgeVertices;
    private Vector3 headLocal;

    private Pose previousPose;
    private float previousTime;
    private bool hasPrevious;

    private float travel, smoothSpeed, peakSpeed;

    private bool isHeld;
    private Pose held;
    private Vector3 heldDirection;
    private float pullNeeded;
    private float returnProgress = 1f;
    private float lastStrength;

    public float ArmLength => input != null ? input.ArmLength : 0.6f;

    private void Awake()
    {
        edgeVertices = new Vector3[edgePoints.Length];
        for (int i = 0; i < edgeVertices.Length; i++)
        {
            edgeVertices[i] = transform.InverseTransformPoint(edgePoints[i].position);
            headLocal += edgeVertices[i];
        }
        headLocal /= edgeVertices.Length;
    }

    private void Start()
    {
        input = KinectManager.IsKinectInitialized() ? kinectInput : mouseInput;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            input = (input == mouseInput) ? kinectInput : mouseInput;
            ResetSwing();
        }
    }

    // After input pose changes
    private void LateUpdate()
    {
        if (input.ResetCount != lastResetCount)
        {
            lastResetCount = input.ResetCount;
            ClearSwing();
        }

        float deltaTime = input.PoseTime - previousTime;
        if (deltaTime <= 0f) // no new measurement
            return;

        Pose current = input.CurrentPose;
        if (hasPrevious) 
            UpdateAxe(current, deltaTime);
        previousPose = current;
        previousTime = input.PoseTime;
        hasPrevious = true;
    }

    public void SetTrunk(Trunk trunk)
    {
        this.trunk = trunk;
    }

    private void UpdateAxe(Pose current, float deltaTime)
    {
        float forwardMoveDistance = MeasureSwing(current, deltaTime);

        if (isHeld)
        {
            if (!IsPulledOut(current)) 
                return;
            Release();
        }
        else if (TryHit(current, forwardMoveDistance)) 
            return;

        MoveTowardsHands(current, deltaTime);
    }

    private float MeasureSwing(Pose current, float deltaTime)
    {
        Vector3 move = ApplyPose(current, headLocal) - ApplyPose(previousPose, headLocal);
        float forwardMoveDistance = Vector3.Dot(move, BladeDirection(current));

        travel = Mathf.Max(0f, travel + forwardMoveDistance);

        float speed = Mathf.Max(0f, forwardMoveDistance) / deltaTime; // distance per second
        smoothSpeed = Mathf.Lerp(smoothSpeed, speed, 0.5f); // jitter protection
        peakSpeed = Mathf.Max(smoothSpeed, peakSpeed - speedDecay * deltaTime);
        return forwardMoveDistance;
    }

    private bool TryHit(Pose current, float forwardMove)
    {
        if (forwardMove <= 0f) 
            return false;
        if (IsInsideWood(previousPose)) 
            return false;

        bool crossedFibers = trunk.FindFirstContact(previousPose, current, edgeVertices, out float contactTime);
        if (!crossedFibers)
        {
            if (!IsInsideWood(current)) 
                return false;
            // it's inside wood, but didn't cross any fibers
            contactTime = 0f;
        }

        bool cuts = crossedFibers && peakSpeed > minSpeed && travel > minTravel;
        HoldAxe(current, contactTime, cuts ? CalculateDepth() : 0f);
        pullNeeded = cuts ? stuckPull : blockedPull;

        if (cuts)
        {
            if (trunk.interactable)
                AudioManager.Instance.PlaySound(choppingSound, choppingVolume * lastStrength, 0.8f, 1.2f);
            trunk.Cut(heldDirection);
        }
        return true;
    }

    private float CalculateDepth()
    {
        float strength = Mathf.InverseLerp(minSpeed, neededSpeed, peakSpeed);
        strength = Mathf.Pow(strength, speedCurve);
        lastStrength = strength;
        float depth = baseDepth * strength * axeSharpness / trunk.hardness;
        return Mathf.Min(depth, bladeDepth);
    }

    private void HoldAxe(Pose current, float contactTime, float depth)
    {
        isHeld = true;
        heldDirection = BladeDirection(current);
        held = new Pose(
            Vector3.Lerp(previousPose.position, current.position, contactTime) + heldDirection * depth,
            Quaternion.Slerp(previousPose.rotation, current.rotation, contactTime));
        transform.SetPositionAndRotation(held.position, held.rotation);
    }

    private bool IsPulledOut(Pose current)
    {
        Vector3 handsToAxe = ApplyPose(held, headLocal) - ApplyPose(current, headLocal);
        float pull = Vector3.Dot(handsToAxe, heldDirection);
        return pull >= pullNeeded && !IsInsideWood(current);
    }

    private void Release()
    {
        isHeld = false;
        returnProgress = 0f;
        travel = smoothSpeed = peakSpeed = 0f;
    }

    // When the axe is pulled it would snap, so we lerp it back
    private void MoveTowardsHands(Pose current, float deltaTime)
    {
        returnProgress = Mathf.MoveTowards(returnProgress, 1f, deltaTime / returnTime);
        transform.SetPositionAndRotation(
            Vector3.Lerp(held.position, current.position, returnProgress),
            Quaternion.Slerp(held.rotation, current.rotation, returnProgress));
    }

    public void ResetSwing()
    {
        if (input == null) 
            return;
        input.Recenter();
        ClearSwing();
        previousTime = input.PoseTime;
    }

    private void ClearSwing()
    {
        isHeld = hasPrevious = false;
        travel = smoothSpeed = peakSpeed = 0f;
        returnProgress = 1f;
    }

    private bool IsInsideWood(Pose pose)
    {
        foreach (Vector3 point in edgeVertices)
            if (trunk.IsInsideWood(ApplyPose(pose, point))) 
                return true;
        return false;
    }

    private static Vector3 BladeDirection(Pose pose) => pose.rotation * Vector3.forward;
    public static Vector3 ApplyPose(Pose pose, Vector3 local) => pose.position + pose.rotation * local;
}