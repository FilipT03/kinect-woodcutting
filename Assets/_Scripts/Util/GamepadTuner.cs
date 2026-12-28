using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]   // load saved values before other scripts use them
public class GamepadTuner : MonoBehaviour
{
    [SerializeField] private MonoBehaviour[] targets;
    [SerializeField] private PlayerPositioner positioner;

    private class Entry
    {
        public MonoBehaviour owner;
        public FieldInfo field;
        public TunableAttribute info;
        public float original;

        public string Name => $"{owner.GetType().Name}.{field.Name}";
        public float Value
        {
            get => (float)field.GetValue(owner);
            set => field.SetValue(owner, value);
        }
    }

    private readonly List<Entry> entries = new();
    private int selected;
    private float nextStep;
    private bool visible = true;

    private void Awake()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (MonoBehaviour target in targets)
            foreach (FieldInfo field in target.GetType().GetFields(flags))
            {
                TunableAttribute info = field.GetCustomAttribute<TunableAttribute>();
                if (info == null || field.FieldType != typeof(float)) continue;

                Entry entry = new() { owner = target, field = field, info = info };
                entry.original = entry.Value;
                entry.Value = PlayerPrefs.GetFloat(entry.Name, entry.original);
                entries.Add(entry);
            }
    }

    private void Update()
    {
        Gamepad pad = Gamepad.current;
        if (pad == null) return;

        if (pad.buttonWest.wasPressedThisFrame) visible = !visible;
        if (pad.buttonSouth.wasPressedThisFrame) positioner.Place();
        if (pad.buttonNorth.wasPressedThisFrame) positioner.SwitchSide();
        if (!visible || entries.Count == 0) return;     // hidden = locked

        if (pad.dpad.down.wasPressedThisFrame) selected = (selected + 1) % entries.Count;
        if (pad.dpad.up.wasPressedThisFrame) selected = (selected - 1 + entries.Count) % entries.Count;

        Entry entry = entries[selected];
        if (pad.buttonEast.wasPressedThisFrame) SetValue(entry, entry.original);
        if (pad.startButton.wasPressedThisFrame) PrintValues();

        int direction = (pad.dpad.right.isPressed ? 1 : 0) - (pad.dpad.left.isPressed ? 1 : 0);
        if (direction == 0)
            nextStep = 0f;
        else if (Time.unscaledTime >= nextStep)
        {
            // One step on press, then repeat while held
            nextStep = Time.unscaledTime + (nextStep == 0f ? 0.4f : 0.08f);
            float step = entry.info.Step;
            float amount = pad.rightShoulder.isPressed ? step * 10f : step;
            float value = Mathf.Round((entry.Value + direction * amount) / step) * step;
            SetValue(entry, Mathf.Max(entry.info.Min, value));
        }
    }

    private void SetValue(Entry entry, float value)
    {
        entry.Value = value;
        PlayerPrefs.SetFloat(entry.Name, value);
        PlayerPrefs.Save();
        if (entry.owner == positioner) positioner.Place();
    }

    private void PrintValues()
    {
        StringBuilder text = new("Tuned values:\n");
        foreach (Entry entry in entries)
            text.AppendLine($"{entry.Name} = {entry.Value:0.###}  (Inspector: {entry.original:0.###})");
        Debug.Log(text);
    }

    private void OnGUI()
    {
        if (!visible || entries.Count == 0) return;
        int size = Screen.height / 25;
        GUIStyle style = new(GUI.skin.label) { fontSize = size, wordWrap = false };
        float line = size * 1.4f;

        GUI.Box(new Rect(10, 10, Screen.width * 0.55f, line * 5.5f), "");
        for (int offset = -2; offset <= 2; offset++)
        {
            int i = selected + offset;
            if (i < 0 || i >= entries.Count) continue;
            style.normal.textColor = offset == 0 ? Color.yellow : Color.white;
            GUI.Label(new Rect(25, 15 + (offset + 2) * line, Screen.width * 0.53f, line),
                      $"{entries[i].Name}: {entries[i].Value:0.###}", style);
        }
    }
}