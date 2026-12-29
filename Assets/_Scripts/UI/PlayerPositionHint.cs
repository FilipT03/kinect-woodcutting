using TMPro;
using UnityEngine;

public class PlayerPositionHint : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private float minDistance = 2f, maxDistance = 3.5f, maxSide = 0.6f;

    public bool HintsEnabled { get; set; } = true;

    private void Update()
    {
        text.text = KinectManager.IsKinectInitialized() && HintsEnabled ? GetHint(KinectManager.Instance) : "";
    }

    private string GetHint(KinectManager kinect)
    {
        if (!kinect.IsUserDetected()) return "Step in front of the sensor";

        Vector3 position = kinect.GetUserPosition(kinect.GetPlayer1ID());
        if (position.z < minDistance) return "Step back";
        if (position.z > maxDistance) return "Come closer";
        if (position.x > maxSide) return "Move to the left";
        if (position.x < -maxSide) return "Move to the right";
        return "";
    }
}
