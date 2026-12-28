using System.Collections;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

public class CustomToolbarButtons
{
    // Path defines where it appears in the toolbar's context menu
    [MainToolbarElement("Testing Helper/Pause in 15 seconds", defaultDockPosition = MainToolbarDockPosition.Right)]
    public static MainToolbarElement CreatePauseButton()
    {
        // Optional: Fetch a built-in Unity icon
        Texture2D icon = EditorGUIUtility.IconContent("PauseButton").image as Texture2D;
        // Define text, icon, and tooltip
        var content = new MainToolbarContent("Pause in 15 seconds", icon, "");

        // Return the button with its click action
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
//public class TestingHelper : MonoBehaviour
//{
//    public void Pause()
//    {
//        StartCoroutine(PauseCoroutine());
//    }

//    private IEnumerator PauseCoroutine()
//    {
//        yield return new WaitForSecondsRealtime(10f);
//        EditorApplication.isPaused = true;
//        yield return null;
//    }
//}
