using UnityEngine;
using UnityEngine.UI;
using Joint = KinectWrapper.NuiSkeletonPositionIndex;

public class HandPointer : MonoBehaviour
{
    public string ReclickableTag = "Reclickable";
    [SerializeField] private RectTransform cursor;
    [SerializeField] private Image fillCircle;
    [SerializeField] private float dwellTime = 1.2f;
    [SerializeField] private float smoothing = 10f;

    [Header("Hand detection area")]
    [SerializeField] private float centerX = 0.15f;
    [SerializeField] private float halfWidth = 0.25f, halfHeight = 0.2f;

    private GazeButton target;
    private float dwell;
    private bool pressed;
    private bool usingMouse = true;
    private Vector2 position;

    private void OnEnable()
    {
        position = new Vector2(Screen.width, Screen.height) / 2f;
        SetTarget(null);
    }

    private void Update()
    {
        UpdatePosition();
        cursor.position = position;

        GazeButton hovered = GazeButton.Active.Find(button => button.Contains(position));
        if (hovered != target) 
            SetTarget(hovered);

        if (target != null && !pressed) 
            UpdatePress();
        fillCircle.fillAmount = pressed ? 0f : dwell / dwellTime;
    }

    private void UpdatePosition()
    {
        bool handRaised = TryGetHand(out Vector2 hand);
        bool mouseMoved = Input.GetAxis("Mouse X") != 0f || Input.GetAxis("Mouse Y") != 0f;

        if (mouseMoved) usingMouse = true;
        else if (handRaised) usingMouse = false;

        if (usingMouse)
            position = Input.mousePosition;
        else if (handRaised)
            position = Vector2.Lerp(position, hand, 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
    }

    private void UpdatePress()
    {
        dwell = usingMouse ? 0f : dwell + Time.unscaledDeltaTime;
        if (dwell < dwellTime && !(usingMouse && Input.GetMouseButtonDown(0))) 
            return;

        if (usingMouse || target.CompareTag(ReclickableTag))
            pressed = false;
        else
            pressed = true;
        dwell = 0f;
        target.OnPointerClick();
    }

    private void SetTarget(GazeButton button)
    {
        if (target != null) target.OnPointerExit();
        target = button;
        if (target != null) target.OnPointerEnter();
        dwell = 0f;
        pressed = false;
    }

    private bool TryGetHand(out Vector2 screenPoint)
    {
        screenPoint = position;
        KinectManager kinect = KinectManager.Instance;
        if (kinect == null || !kinect.IsUserDetected()) return false;

        uint user = kinect.GetPlayer1ID();
        Vector3 Get(Joint joint) => kinect.GetJointPosition(user, (int)joint);

        bool right = Get(Joint.HandRight).y > Get(Joint.HandLeft).y;
        Vector3 offset = right
            ? Get(Joint.HandRight) - Get(Joint.ShoulderRight)
            : Get(Joint.HandLeft) - Get(Joint.ShoulderLeft);
        if (offset.y < -halfHeight - 0.1f) return false;

        float center = right ? centerX : -centerX;
        screenPoint = new Vector2(
            Mathf.InverseLerp(center - halfWidth, center + halfWidth, offset.x) * Screen.width,
            Mathf.InverseLerp(-halfHeight, halfHeight, offset.y) * Screen.height);
        return true;
    }
}
