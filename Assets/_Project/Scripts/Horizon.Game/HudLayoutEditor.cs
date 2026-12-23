using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Horizon.Game
{
    /// <summary>
    /// The page the controls are moved on: the HUD itself with a sheet over it that takes the touches, so what is
    /// dragged is the real control and not a picture of it.
    /// </summary>
    public sealed class HudLayoutEditor : MonoBehaviour, IPointerDownHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private HudLayout layout;
        [SerializeField] private TouchControlsHud hud;
        [SerializeField] private RectTransform frame;
        [SerializeField] private Button[] sizeButtons = new Button[0];

        private int chosen = -1;
        private Canvas canvas;

        private void OnEnable()
        {
            canvas = GetComponentInParent<Canvas>();
            hud?.SetArranging(true);
            layout?.Apply();
            Choose(-1);
        }

        private void OnDisable()
        {
            hud?.SetArranging(false);
            PlayerPrefs.Save();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            int found = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < layout.Count; i++)
            {
                RectTransform rect = layout.RectOf(i);
                if (rect == null || !rect.gameObject.activeInHierarchy
                    || !RectTransformUtility.RectangleContainsScreenPoint(
                        rect, eventData.position, eventData.pressEventCamera))
                {
                    continue;
                }

                float away = ((Vector2)rect.position - eventData.position).sqrMagnitude;
                if (away < nearest)
                {
                    nearest = away;
                    found = i;
                }
            }

            Choose(found);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (chosen < 0)
            {
                return;
            }

            layout.Move(chosen, eventData.delta / Mathf.Max(0.01f, canvas != null ? canvas.scaleFactor : 1f));
            Frame();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            PlayerPrefs.Save();
        }

        public void Smaller() => Resize(-0.1f);

        public void Larger() => Resize(0.1f);

        public void ResetLayout()
        {
            layout.ResetAll();
            Choose(-1);
        }

        private void Resize(float by)
        {
            if (chosen >= 0)
            {
                layout.Resize(chosen, by);
                Frame();
            }
        }

        public void Choose(int unit)
        {
            chosen = unit;
            for (int i = 0; i < sizeButtons.Length; i++)
            {
                sizeButtons[i].interactable = unit >= 0;
            }

            Frame();
        }

        private void Frame()
        {
            if (frame == null)
            {
                return;
            }

            frame.gameObject.SetActive(chosen >= 0);
            if (chosen >= 0)
            {
                RectTransform rect = layout.RectOf(chosen);
                frame.position = rect.position;
                frame.sizeDelta = rect.sizeDelta * rect.localScale.x + new Vector2(28f, 28f);
            }
        }

        public void SetParts(HudLayout controls, TouchControlsHud owner, RectTransform marker, Button[] sizes)
        {
            layout = controls;
            hud = owner;
            frame = marker;
            sizeButtons = sizes;
        }
    }
}
