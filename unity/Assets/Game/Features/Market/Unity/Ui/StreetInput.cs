using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Game.Market.Unity
{
    /// <summary>Routes gestures that start on the street, behind the HUD and menus.</summary>
    public sealed class StreetInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler,
        IInitializePotentialDragHandler, IScrollHandler
    {
        const int NoPointer = int.MinValue;
        const float MouseDragStart = 0.006f;
        const float TouchDragStart = 0.018f;

        public Action<Vector2> Tapped;
        public Action<Vector2> Turned;
        public Action<float> Zoomed;
        public Action TouchSeen, MouseSeen;
        public Func<bool> CanWalk, CanLook;
        public TouchControls Touch;

        int joyPointer = NoPointer;
        Gesture primary, secondTouch, mouseLook;

        struct Gesture
        {
            public bool Active, IsTouch, Dragged;
            public int Pointer, Frame;
            public float Time;
            public Vector2 Start, Last;

            public Gesture(PointerEventData e, bool touch)
            {
                Active = true;
                IsTouch = touch;
                Dragged = false;
                Pointer = e.pointerId;
                Frame = UnityEngine.Time.frameCount;
                Time = UnityEngine.Time.unscaledTime;
                Start = Last = e.position;
            }

            public bool Matches(PointerEventData e) => Active && Pointer == e.pointerId;
        }

        static bool IsTouch(PointerEventData e) =>
            e is ExtendedPointerEventData data && data.pointerType == UIPointerType.Touch;

        static float ScreenHeight => Mathf.Max(1f, UiScreen.Height);

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            var touch = IsTouch(e);
            if (touch) TouchSeen?.Invoke(); else MouseSeen?.Invoke();
            if (e.button == PointerEventData.InputButton.Right && !touch)
            {
                if (CanLook()) mouseLook = new Gesture(e, false);
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;
            if (touch && e.position.x < UiScreen.Width * 0.4f && CanWalk())
            {
                if (joyPointer == NoPointer)
                {
                    joyPointer = e.pointerId;
                    Touch.BeginStick(e.position);
                }
                return;
            }
            if (!primary.Active)
            {
                primary = new Gesture(e, touch);
                return;
            }
            if (touch && primary.IsTouch && !secondTouch.Active && CanLook())
            {
                secondTouch = new Gesture(e, true) { Dragged = true };
                primary.Dragged = true;
            }
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right)
            {
                if (mouseLook.Matches(e) && CanLook())
                {
                    Orbit(ref mouseLook, e.position, MouseDragStart);
                    if (mouseLook.Dragged && primary.Active && !primary.IsTouch) primary.Dragged = true;
                }
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;
            if (e.pointerId == joyPointer)
            {
                Touch.DragStick(e.position);
                return;
            }
            if (CanLook() && secondTouch.Active)
            {
                var before = Vector2.Distance(primary.Last, secondTouch.Last);
                if (primary.Matches(e)) primary.Last = e.position;
                else if (secondTouch.Matches(e)) secondTouch.Last = e.position;
                else return;
                var after = Vector2.Distance(primary.Last, secondTouch.Last);
                // Ignore tiny gaps, where the pinch direction is ambiguous.
                var gap = 0.025f * ScreenHeight;
                if (before >= gap && after >= gap) Zoomed?.Invoke(Mathf.Clamp(Mathf.Log(after / before), -0.5f, 0.5f));
                return;
            }
            if (!primary.Matches(e)) return;
            if (primary.IsTouch && CanLook()) Orbit(ref primary, e.position, TouchDragStart);
            else if (primary.Dragged || (e.position - primary.Start).sqrMagnitude > Mathf.Pow(ScreenHeight / 30f, 2))
            {
                // A left drag looks around too: a headset controller's pointer has one trigger and no right button.
                if (CanLook()) Orbit(ref primary, e.position, 0f);
                else primary.Dragged = true;
            }
        }

        void Orbit(ref Gesture gesture, Vector2 position, float threshold)
        {
            var delta = (position - gesture.Last) / ScreenHeight;
            if (!gesture.Dragged && delta.sqrMagnitude < threshold * threshold) return;
            gesture.Last = position;
            gesture.Dragged = true;
            if (delta != Vector2.zero) Turned?.Invoke(delta);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right)
            {
                if (mouseLook.Matches(e)) mouseLook = default;
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;
            if (e.pointerId == joyPointer)
            {
                joyPointer = NoPointer;
                Touch.EndStick();
                return;
            }
            if (secondTouch.Matches(e))
            {
                secondTouch = default;
                return;
            }
            if (!primary.Matches(e)) return;
            var press = primary;
            primary = secondTouch;
            secondTouch = default;
            // A held touch is not a tap; a slow click (a headset trigger) still is.
            var quick = !press.IsTouch || Time.unscaledTime - press.Time <= 0.25f || Time.frameCount - press.Frame <= 2;
            if (!press.Dragged && quick && (e.position - press.Start).sqrMagnitude <= Mathf.Pow(ScreenHeight / 30f, 2))
                Tapped?.Invoke(e.position);
        }

        public void OnScroll(PointerEventData e)
        {
            if (!CanLook() || e.scrollDelta.y == 0f) return;
            MouseSeen?.Invoke();
            Zoomed?.Invoke(Mathf.Sign(e.scrollDelta.y) * 0.11f);
        }

        public void Release()
        {
            if (joyPointer != NoPointer) Touch.EndStick();
            joyPointer = NoPointer;
            primary = secondTouch = mouseLook = default;
        }
    }
}
