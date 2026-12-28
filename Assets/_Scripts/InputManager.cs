using UnityEngine;

public class InputManager : Singleton<InputManager>
{
    [SerializeField] private MouseAxeInput mouseAxeInput;
    [SerializeField] private KinectAxeInput kinectAxeInput;

    [SerializeField] private InputType inputType;
    
    public enum InputType
    {
        Mouse,
        Kinect
    }

    public AxeInput GetAxeInput()
    {
        if (inputType == InputType.Mouse)
            return mouseAxeInput;
        else if (inputType == InputType.Kinect)
            return kinectAxeInput;
        else
        {
            Debug.LogError("Invalid input type selected.");
            return null;
        }
    }
}
