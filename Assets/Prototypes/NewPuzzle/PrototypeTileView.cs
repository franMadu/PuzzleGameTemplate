using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    [RequireComponent(typeof(RawImage))]
    public sealed class PrototypeTileView : MonoBehaviour, IPointerDownHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private NewPuzzlePrototype owner;
        [SerializeField] private int correctCell;
        private bool dragged;
        private bool canDrag;
        public NewPuzzlePrototype Owner => owner;
        public int CorrectCell => correctCell;
        public int Cell { get; internal set; }
        public RectTransform Rect => (RectTransform)transform;
        public RawImage Image => GetComponent<RawImage>();

        public void OnPointerDown(PointerEventData data) => dragged = false;
        public void OnPointerClick(PointerEventData data)
        {
            if (!dragged && data.button == PointerEventData.InputButton.Left) owner.Move(this);
        }
        public void OnBeginDrag(PointerEventData data)
        {
            dragged = true;
            canDrag = data.button == PointerEventData.InputButton.Left &&
                owner.LocalPointer(data.position, data.pressEventCamera, out var pointer) && owner.BeginDrag(this, pointer);
        }
        public void OnDrag(PointerEventData data)
        {
            if (canDrag && owner.LocalPointer(data.position, data.pressEventCamera, out var pointer)) owner.Drag(this, pointer);
        }
        public void OnEndDrag(PointerEventData data)
        {
            if (!canDrag) return;
            canDrag = false;
            owner.EndDrag(this);
        }
        private void OnDisable() => canDrag = false;
    }
}
