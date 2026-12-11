using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tindahan.Game
{
    /// <summary>
    /// Slowly "types" a text, one letter at a time. Call Typewriter.Type(label) after setting label.text.
    /// Uses unscaled time, so it also works while the game is frozen behind Lola Sari's note.
    /// </summary>
    public class Typewriter : MonoBehaviour
    {
        private const float LettersPerSecond = 22f;   // lower = slower

        private TMP_Text label;
        private Coroutine routine;
        private bool skipOnPress;

        public bool IsTyping => routine != null;

        /// <param name="skipOnPress">true = a tap or click shows the rest at once.</param>
        public static Typewriter Type(TMP_Text label, bool skipOnPress = false)
        {
            var typer = label.GetComponent<Typewriter>();
            if (typer == null) typer = label.gameObject.AddComponent<Typewriter>();
            typer.label = label;
            typer.skipOnPress = skipOnPress;
            typer.Finish();
            // Tests run without Play mode: the whole text simply stays visible.
            if (Application.isPlaying && typer.isActiveAndEnabled) typer.routine = typer.StartCoroutine(typer.Run());
            return typer;
        }

        /// <summary>Shows the whole text at once.</summary>
        public void Finish()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            if (label != null) label.maxVisibleCharacters = int.MaxValue;
        }

        private IEnumerator Run()
        {
            label.maxVisibleCharacters = 0;
            label.ForceMeshUpdate();                       // so characterCount is up to date
            int total = label.textInfo.characterCount;
            for (float shown = 0f; shown < total; shown += Time.unscaledDeltaTime * LettersPerSecond)
            {
                label.maxVisibleCharacters = (int)shown;
                yield return null;
            }
            routine = null;
            label.maxVisibleCharacters = int.MaxValue;
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;
            if (skipOnPress && IsTyping && pointer != null && pointer.press.wasPressedThisFrame) Finish();
        }

        private void OnDisable() => Finish();
    }
}
