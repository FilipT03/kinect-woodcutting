using System.Collections.Generic;
using UnityEngine;

public class SettingsManager : Singleton<SettingsManager>
{
    [Header("Settings")]
    [SerializeField] private GazeNumberField neededSpeed;
    [SerializeField] private GazeButton rightHanded;
    [SerializeField] private GazeButton showHints;

    [Header("Audio")]
    [SerializeField] private GazeNumberField masterVolume;
    [SerializeField] private GazeNumberField musicVolume;
    [SerializeField] private GazeNumberField effectsVolume;
    [SerializeField] private GazeButton musicMuted;
    [SerializeField] private GazeButton effectsMuted;

    Dictionary<string, GazeNumberField> numberFields;
    Dictionary<string, GazeButton> buttons;

    private const string RightHandedKey = "turningStep";
    private const string ShowHintsKey = "turningSpeed";
    private const string NeededSpeedKey = "gazeHoldTime";

    private const string MasterVolumeKey = "masterVolume";
    private const string MusicVolumeKey = "musicVolume";
    private const string EffectsVolumeKey = "effectsVolume";
    private const string MusicMutedKey = "musicMuted";
    private const string EffectsMutedKey = "effectsMuted";

    private void Start()
    {
        numberFields = new()
        {
            [NeededSpeedKey] = neededSpeed,
            [MasterVolumeKey] = masterVolume,
            [MusicVolumeKey] = musicVolume,
            [EffectsVolumeKey] = effectsVolume,
        };
        buttons = new()
        {
            [RightHandedKey] = rightHanded,
            [ShowHintsKey] = showHints,
            [MusicMutedKey] = musicMuted,
            [EffectsMutedKey] = effectsMuted,
        };

        foreach (var pair in numberFields)
            ApplyFromPrefs(pair.Key, pair.Value);
        foreach (var pair in buttons)
            ApplyFromPrefs(pair.Key, pair.Value);
    }

    public void NeededSpeed(float value) => SetValue(NeededSpeedKey, value);
    public void RightHanded(bool value) => SetValue(RightHandedKey, value);
    public void ShowHints(bool value) => SetValue(ShowHintsKey, value);

    public void MasterVolume(float value) => SetValue(MasterVolumeKey, value);
    public void MusicVolume(float value) => SetValue(MusicVolumeKey, value);
    public void EffectsVolume(float value) => SetValue(EffectsVolumeKey, value);
    public void MusicMuted(bool value) => SetValue(MusicMutedKey, value);
    public void EffectsMuted(bool value) => SetValue(EffectsMutedKey, value);


    private void SetValue(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    private void SetValue(string key, bool value)
    {
        PlayerPrefs.SetFloat(key, value ? 1f : 0f);
        PlayerPrefs.Save();
    }

    private void ApplyFromPrefs(string key, GazeNumberField numberField)
        => numberField.SetValue(PlayerPrefs.GetFloat(key, numberField.GetValue()));
    
    private void ApplyFromPrefs(string key, GazeButton button)
        => button.SetState(PlayerPrefs.GetFloat(key, button.GetState() ? 1f : 0f) > 0.5f);


}
