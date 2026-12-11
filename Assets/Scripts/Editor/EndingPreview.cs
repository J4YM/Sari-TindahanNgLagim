using UnityEditor;
using UnityEngine;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// A testing shortcut: plays either ending film (the secret one, or the empty store for a missing heart)
    /// right away, without playing through five nights. Press Play in the Game scene first, then use the menu.
    /// </summary>
    public static class EndingPreview
    {
        [MenuItem("Tindahan/Preview Ending Film (in Play Mode)")]
        private static void PreviewSecret() => Preview(true);

        [MenuItem("Tindahan/Preview Missing-Heart Ending (in Play Mode)")]
        private static void PreviewUnfinished() => Preview(false);

        private static void Preview(bool secretEnding)
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Preview Ending", "Press Play with the Game scene open first, then choose this again.", "OK");
                return;
            }
            var film = Object.FindFirstObjectByType<Tindahan.Game.EndingCinematic>(FindObjectsInactive.Include);
            if (film == null)
            {
                EditorUtility.DisplayDialog("Preview Ending", "No ending film in this scene. Run Tindahan > Build Game Scene first.", "OK");
                return;
            }
            film.Play(secretEnding);
        }
    }
}
