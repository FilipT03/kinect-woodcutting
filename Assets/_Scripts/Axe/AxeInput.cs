using UnityEngine;

public abstract class AxeInput : MonoBehaviour
{
    public Pose CurrentPose { get; protected set; }
    public float PoseTime { get; protected set; }
    public float ArmLength { get; protected set; } = 0.6f;
    public int ResetCount { get; protected set; }

    [SerializeField] protected bool rightHanded = true;
    public void SetRightHanded(bool value) => rightHanded = value;

    public virtual void Recenter() { }
}