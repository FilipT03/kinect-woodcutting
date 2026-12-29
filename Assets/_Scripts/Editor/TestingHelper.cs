using System.Collections;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

public class CustomToolbarButtons
{
    [MainToolbarElement("Testing Helper/Pause in 15 seconds", defaultDockPosition = MainToolbarDockPosition.Right)]
    public static MainToolbarElement CreatePauseButton()
    {
        Texture2D icon = EditorGUIUtility.IconContent("PauseButton").image as Texture2D;
        var content = new MainToolbarContent("Pause in 15 seconds", icon, "");

        return new MainToolbarButton(content, () =>
        {
            Task.Delay(15000).ContinueWith(_ =>
            {
                _ = PauseAfterDelay();
            });
        });
    }

    private static async Task PauseAfterDelay()
    {
        await Task.Delay(15000);

        EditorApplication.delayCall += () =>
        {
            EditorApplication.isPaused = true;
        };
    }
}