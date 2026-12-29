using System;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using Joint = KinectWrapper.NuiSkeletonPositionIndex;

public class ArmGesture : MonoBehaviour
{
    private enum Pose { None, Left, Right, Pause, Confirm }
    [SerializeField] private float directionHoldTime = 0.4f, pauseHoldTime = 1f, confirmHoldTime = 1f;
    // 1 = right, -1 = left, 0 = none
    public int Direction { get; private set; }
    private Pose currentPose;
    private float poseStart;
    private bool pauseRequested = false, confirmRequested = false;

    public Action onPause, onConfirm;

    private void Update()
    {
        Pose pose = ReadPose();
        if (pose != currentPose) // new pose
        { 
            currentPose = pose;
            poseStart = Time.time;
            pauseRequested = false;
            confirmRequested = false;
        }

        float held = Time.time - poseStart;
        if (currentPose == Pose.Pause && held >= pauseHoldTime && !pauseRequested)
        {
            pauseRequested = true;
            onPause?.Invoke();
        }
        Direction = 0;
        if (held >= directionHoldTime)
        {
            if (currentPose == Pose.Left) Direction = -1;
            if (currentPose == Pose.Right) Direction = 1;
        }
        if (currentPose == Pose.Confirm && held >= confirmHoldTime)
        {
            confirmRequested = true;
            onConfirm?.Invoke();
        }
    }

    private static Pose ReadPose()
    {
        KinectManager kinect = KinectManager.Instance;
        if (kinect == null || !kinect.IsUserDetected()) 
            return 0;

        uint user = kinect.GetPlayer1ID();
        Vector3 Get(Joint joint) => kinect.GetJointPosition(user, (int)joint);

        // shoulder to hand vectors
        Vector3 rightArm = Get(Joint.HandRight) - Get(Joint.ShoulderRight);
        Vector3 leftArm = Get(Joint.HandLeft) - Get(Joint.ShoulderLeft);
        float hips = Get(Joint.HipCenter).y + 0.1f;
        bool rightHandDown = Get(Joint.HandRight).y < hips;
        bool leftHandDown = Get(Joint.HandLeft).y < hips;

        // arms straight
        bool leftArmStraight = Mathf.Abs(leftArm.x) > 0.4f && Mathf.Abs(leftArm.y) < 0.2f;
        bool rightArmStraight = Mathf.Abs(rightArm.x) > 0.4f && Mathf.Abs(rightArm.y) < 0.2f;
        if (leftHandDown && rightArmStraight) return Pose.Right;
        if (rightHandDown && leftArmStraight) return Pose.Left;

        if (leftArmStraight && rightArmStraight) return Pose.Confirm;

        // arm diagonal down
        if (rightHandDown && leftArm.x < -0.25f && leftArm.y < -0.25f && leftArm.y > -0.45f) return Pose.Pause;
        if (leftHandDown && rightArm.x > 0.25f && rightArm.y < -0.25f && rightArm.y > -0.45f) return Pose.Pause;

        return Pose.None;
    }
}