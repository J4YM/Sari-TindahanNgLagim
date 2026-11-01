using Tindahan.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tindahan.Register
{
    /// <summary>
    /// One coin or bill in the player's cash tray (an endless supply).
    /// Drag it onto the SukliTray to add one piece to the change.
    ///
    /// Uses Unity's EventSystem pointer events, which the Input System UI module sends for both
    /// mouse and touch, so there is a single code path for PC and Android.
    /// Make the item at least 48 x 48 dp so fingers can grab it.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class CashTrayItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private DenominationSO denomination;

        public DenominationSO Denomination => denomination;

        private Image image;
        private RectTransform ghost;       // the copy that follows the finger or mouse
        private RectTransform canvasRect;

        private void Awake() => image = GetComponent<Image>();

        public void OnBeginDrag(PointerEventData eventData)
        {
            Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
            canvasRect = (RectTransform)canvas.transform;

            // Make a copy so the tray item stays in place.
            var go = new GameObject("DragGhost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            ghost = (RectTransform)go.transform;
            ghost.SetParent(canvas.transform, false);
            ghost.sizeDelta = ((RectTransform)transform).rect.size;

            Image ghostImage = go.GetComponent<Image>();
            ghostImage.sprite = image.sprite;
            ghostImage.color = image.color;

            // Let pointer events pass through the ghost so the tray under it receives the drop.
            go.GetComponent<CanvasGroup>().blocksRaycasts = false;

            MoveGhost(eventData);
        }

        public void OnDrag(PointerEventData eventData) => MoveGhost(eventData);

        public void OnEndDrag(PointerEventData eventData)
        {
            // The SukliTray's OnDrop runs before this, so we only need to clean up.
            if (ghost != null) Destroy(ghost.gameObject);
        }

        private void MoveGhost(PointerEventData eventData)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, eventData.position, eventData.pressEventCamera, out Vector2 local);
            ghost.localPosition = local;
        }
    }
}
