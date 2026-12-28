using UnityEngine;
using Joint = KinectWrapper.NuiSkeletonPositionIndex;

public class ArmGesture : MonoBehaviour
{
    [SerializeField] private float holdTime = 0.4f;
    // 1 = right, -1 = left, 0 = none
    public int Direction { get; private set; }
    private int pendingPose;
    private float since;

    private void Update()
    {
        int pose = ReadPose();
        if (pose != pendingPose) // new pose
        { 
            pendingPose = pose;
            since = Time.time; 
        }
        Direction = Time.time - since >= holdTime ? pendingPose : 0;
    }

    private static int ReadPose()
    {
        KinectManager kinect = KinectManager.Instance;
        if (kinect == null || !kinect.IsUserDetected()) return 0;
        uint user = kinect.GetPlayer1ID();
        Vector3 Get(Joint joint) => kinect.GetJointPosition(user, (int)joint);

        Vector3 right = Get(Joint.HandRight) - Get(Joint.ShoulderRight);
        Vector3 left = Get(Joint.HandLeft) - Get(Joint.ShoulderLeft);
        float hips = Get(Joint.HipCenter).y + 0.1f;

        if (right.x > 0.4f && Mathf.Abs(right.y) < 0.2f && Get(Joint.HandLeft).y < hips) return 1;
        if (left.x < -0.4f && Mathf.Abs(left.y) < 0.2f && Get(Joint.HandRight).y < hips) return -1;
        return 0;
    }
}