using UnityEngine;

[DefaultExecutionOrder(200)] // after axe and player
public class GameMenu : Singleton<GameMenu>
{
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private AxeSwing axeSwing;
    [SerializeField] private PlayerPositioner positioner;
    [SerializeField] private ArmGesture gesture;

    public bool IsOpen { get; private set; }

    private void Start() => Open();

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsOpen) 
                Close();
            else 
                Open();
        }
    }

    private void OnEnable()
    {
        gesture.onPause += OnPause;
    }

    private void OnDisable()
    {
        gesture.onPause -= OnPause;
    }

    private void OnPause()
    {
        if (!IsOpen)
            Open();
    }

    public void Open() => SetOpen(true);

    public void Close()
    {
        SetOpen(false);
        positioner.Place();
    }

    public void Exit()
    {
        Application.Quit();
    }

    private void SetOpen(bool open)
    {
        IsOpen = open;
        menuRoot.SetActive(open);
        axeSwing.enabled = !open;
        positioner.enabled = !open;
        Time.timeScale = open ? 0f : 1f;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
