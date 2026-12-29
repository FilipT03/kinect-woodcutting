using UnityEngine;
using UnityEngine.UIElements;

public class GameManager : MonoBehaviour
{
    [Tooltip("Single plain mesh used for checking hits with the tree fibers.")]
    [SerializeField] private GameObject axeHitArea;
    [SerializeField] private AxeSwing axeSwing;
    [SerializeField] private KinectAxeInput kinectInput;
    [SerializeField] private PlayerPositioner positioner;

    private void SelectTree(Trunk tree)
    {
        tree.SetAxe(axeHitArea);
        axeSwing.SetTrunk(tree);
        kinectInput.SetTrunk(tree.transform);
        positioner.SetTrunk(tree);
        positioner.Place();
    }
}
