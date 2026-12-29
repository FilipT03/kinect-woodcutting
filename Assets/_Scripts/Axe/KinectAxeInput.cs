using UnityEngine;
using Joint = KinectWrapper.NuiSkeletonPositionIndex;

// after KinectManager
[DefaultExecutionOrder(10)] 
public class KinectAxeInput : AxeInput
{
    private const int MaxSwapFrames = 10;

    private static readonly Joint[] armJoints = 
        { Joint.ShoulderRight, Joint.ElbowRight, Joint.WristRight, Joint.HandRight };

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform trunk;

    [Header("Noise filter")]
    [SerializeField, Tunable(0.1f, 0.1f)] private float minCutoff = 1.5f;
    [SerializeField, Tunable(0.5f)] private float beta = 3f;
    [SerializeField, Tunable(0.05f)] private float inferredTrust = 0.3f;

    [Header("Handle")]
    [SerializeField] private float headDistance = 0.8f;
    [SerializeField] private float closeHands = 0.12f, apartHands = 0.3f;

    [Header("Blade")]
    [Tooltip("How fast should the blade follow the swing direction.")]
    [SerializeField, Tunable(0.05f)] private float bladeTurn = 0.25f;
    [SerializeField] private float swingStartSpeed = 1f;

    [Header("Player position")]
    [SerializeField, Tunable(0.05f)] private float leash = 0.2f;
    [SerializeField] private float settleTime = 2f;

    private KinectManager kinect;
    private uint userId;
    private float lastFrameTime, settleUntil;
    private Vector3 origin; // player position in sensor space

    private readonly OneEuroFilter topFilter = new(), bottomFilter = new();
    private bool hasHands; // false until the first frame after a reset
    private Vector3 rawTop, rawBottom;
    private int swapFrames;

    private Vector3 handleDirection = Vector3.up, bladeDirection = Vector3.left;
    private Vector3 lastHead, swingStart, swingVelocity;
    private bool swinging;

    private Joint TopJoint => rightHanded ? Joint.HandRight : Joint.HandLeft;
    private Joint BottomJoint => rightHanded ? Joint.HandLeft : Joint.HandRight;
    private Vector3 SwingSide => rightHanded ? -player.right : player.right;

    private void Update()
    {
        kinect = KinectManager.Instance;
        if (kinect == null || !kinect.IsUserDetected()) 
        { 
            userId = 0; 
            return; 
        }

        float dt = kinect.LastSkeletonTime - lastFrameTime;
        if (dt <= 0f) 
            return; // no new sensor frame
        lastFrameTime = kinect.LastSkeletonTime;

        if (IsSettling()) 
        { 
            Calibrate(); 
            return; 
        }
        FollowPlayer();

        if (!IsTracked(TopJoint) || !IsTracked(BottomJoint))  // hands not tracked (should be infered even if not visible)
            return;
        UpdateArmLength();

        ReadHands(dt, out Vector3 top, out Vector3 bottom);
        UpdateHandle(top, bottom);

        Vector3 head = bottom + handleDirection * headDistance;
        if (hasHands) 
            UpdateBlade(head, (head - lastHead) / dt);
        lastHead = head;
        hasHands = true;

        CurrentPose = new Pose(bottom, Quaternion.LookRotation(bladeDirection, handleDirection));
        PoseTime = lastFrameTime;
    }

    public void SetTrunk(Trunk trunk)
    {
        this.trunk = trunk.transform;
    }

    private bool IsSettling()
    {
        if (userId != kinect.GetPlayer1ID())
        {
            userId = kinect.GetPlayer1ID();
            settleUntil = Time.time + settleTime;
        }
        return Time.time < settleUntil;
    }

    private void FollowPlayer()
    {
        Vector3 drift = kinect.GetUserPosition(userId) - origin;
        drift.y = 0f;
        if (drift.magnitude > leash)
            origin += drift.normalized * (drift.magnitude - leash);
    }

    public void Calibrate()
    {
        origin = kinect.GetUserPosition(userId);
        topFilter.Reset();
        bottomFilter.Reset();
        hasHands = false;
        swapFrames = 0;
        swinging = false;
        swingVelocity = Vector3.zero;
        bladeDirection = SwingSide;
        ResetCount++;
    }

    public override void Recenter() 
    {
        if (userId != 0) 
            Calibrate();
    }


    private void ReadHands(float dt, out Vector3 top, out Vector3 bottom)
    {
        top = JointPosition(TopJoint);
        bottom = JointPosition(BottomJoint);
        FixSwap(ref top, ref bottom);
        rawTop = top;
        rawBottom = bottom;

        top = topFilter.Filter(top, dt, minCutoff, beta, Trust(TopJoint));
        bottom = bottomFilter.Filter(bottom, dt, minCutoff, beta, Trust(BottomJoint));
    }

    private void FixSwap(ref Vector3 top, ref Vector3 bottom)
    {
        // Distance when looking as labeled
        float asLabeled = Vector3.Distance(top, rawTop) + Vector3.Distance(bottom, rawBottom);
        // Distance when looking as swapped
        float switched = Vector3.Distance(top, rawBottom) + Vector3.Distance(bottom, rawTop);
        bool swapped = hasHands
                    && Vector3.Distance(top, bottom) > closeHands
                    && asLabeled > switched; // switched is more accurate

        swapFrames = swapped ? swapFrames + 1 : 0;
        if (swapped && swapFrames <= MaxSwapFrames) 
            (top, bottom) = (bottom, top);
    }

    private float Trust(Joint joint)
    {
        if (!kinect.IsJointInferred((int)joint)) 
            return 1f;
        float swingAmount = Mathf.InverseLerp(2f, 6f, swingVelocity.magnitude);
        return Mathf.Lerp(inferredTrust, 1f, swingAmount); // more trust for faster swings
    }


    private void UpdateHandle(Vector3 top, Vector3 bottom)
    {
        Vector3 betweenHands = top - bottom;
        Vector3 alongArms = (top + bottom) / 2f - JointPosition(Joint.ShoulderCenter);

        float handsWeight = Mathf.InverseLerp(closeHands, apartHands, betweenHands.magnitude);
        handleDirection = Vector3.Slerp(alongArms.normalized, betweenHands.normalized, handsWeight).normalized;
    }

    private void UpdateBlade(Vector3 head, Vector3 velocity)
    {
        UpdateSwingState(head, velocity);

        Vector3 facing = AimDirection(head);
        if (swinging)
        {
            Vector3 path = head - swingStart;
            float pathWeight = Mathf.InverseLerp(0.15f, 0.5f, path.magnitude);
            facing = Vector3.Slerp(facing, path.normalized, pathWeight);
        }

        Vector3 target = Vector3.ProjectOnPlane(facing, handleDirection);
        if (target.sqrMagnitude > 0.01f)
            bladeDirection = Vector3.Slerp(bladeDirection, target.normalized, bladeTurn);

        Vector3 blade = Vector3.ProjectOnPlane(bladeDirection, handleDirection);
        if (blade.sqrMagnitude > 0.0001f) 
            bladeDirection = blade.normalized;
    }

    private void UpdateSwingState(Vector3 head, Vector3 velocity)
    {
        swingVelocity = Vector3.Lerp(swingVelocity, velocity, 0.5f);
        float forwardSpeed = Vector3.Dot(swingVelocity, SwingSide);

        if (!swinging && forwardSpeed > swingStartSpeed) 
            swinging = true;
        else if (swinging && forwardSpeed < -0.5f) 
            swinging = false;

        if (!swinging)
            swingStart = head;
    }

    private Vector3 AimDirection(Vector3 head)
    {
        float hipHeight = JointPosition(Joint.HipCenter).y;
        Vector3 aim = new Vector3(trunk.position.x, hipHeight, trunk.position.z) - head;
        bool pastTrunk = Vector3.Dot(aim, SwingSide) < 0.1f;
        return pastTrunk ? SwingSide : aim.normalized;
    }


    private void UpdateArmLength()
    {
        float length = 0f;
        for (int i = 0; i < armJoints.Length; i++)
        {
            if (!IsTracked(armJoints[i])) 
                return;
            if (i > 0) 
                length += Vector3.Distance(JointPosition(armJoints[i - 1]), JointPosition(armJoints[i]));
        }
        ArmLength = Mathf.Lerp(ArmLength, Mathf.Clamp(length, 0.4f, 0.9f), 0.05f);
    }

    private bool IsTracked(Joint joint) => kinect.IsJointTracked(userId, (int)joint);

    private Vector3 JointPosition(Joint joint)
    {
        Vector3 p = kinect.GetJointPosition(userId, (int)joint);
        return player.TransformPoint(new Vector3(p.x - origin.x, p.y, origin.z - p.z));
    }
}