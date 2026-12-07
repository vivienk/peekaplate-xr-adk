using System.Collections;
using Game.Market.Unity;
using Nimble.Playtest;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Game.Playtest
{
    public sealed class MarketViewPlaytests
    {
        const string Scene = "Assets/Game/Scenes/Market.unity";

        static Vector2 ScreenPoint(float x, float y) => new Vector2(Screen.width * x, Screen.height * y);

        [UnityTest]
        public IEnumerator MouseAndKeyboardControlTheStreetView()
        {
            using var p = new PlaytestSession<MarketReadout>(nameof(MouseAndKeyboardControlTheStreetView), new MarketPlaytestAdapter());
            yield return p.Start(Scene);
            yield return p.WaitUntil("title is ready", s => s.state == "Title");
            MarketPreview.Go(0, 22f, 25f);
            var d = Object.FindAnyObjectByType<MarketDirector>();
            var camera = d.Rig;
            var start = d.PlayerPosition;

            yield return p.Set("<Mouse>/position", ScreenPoint(0.42f, 0.50f));
            yield return p.Set("<Mouse>/rightButton", 1f);
            yield return p.Set("<Mouse>/position", ScreenPoint(0.59f, 0.62f));
            yield return p.Set("<Mouse>/rightButton", 0f);
            yield return p.WaitUntil("right-drag turned and lowered the view", _ => camera.Yaw > 30f && camera.Pitch < 34f);
            p.Check("looking did not run a street tap", s => !s.hasDestination && Vector2.Distance(d.PlayerPosition, start) < 0.05f);

            yield return p.Press("<Keyboard>/w", 0.42f);
            p.Check("walking up follows the turned view", _ => d.PlayerPosition.x > start.x + 0.3f && d.PlayerPosition.y > start.y + 0.3f);
            yield return p.Set("<Mouse>/scroll", new Vector2(0f, 120f));
            yield return p.WaitUntil("wheel moved the view closer", _ => camera.Distance < 20.4f);
            var turnAt = camera.Yaw;
            yield return p.Press("<Keyboard>/l", 0.3f);
            yield return p.WaitUntil("keyboard also turns the view", _ => camera.Yaw > turnAt + 17f);
            yield return p.Press("<Keyboard>/i", 0.45f);
            yield return p.WaitUntil("keyboard can bring the view down to the stalls", _ => camera.Pitch < 13f);
            var sky = camera.ScreenRay(ScreenPoint(0.5f, 0.99f));
            p.Check("tapping above the horizon has no ground point", state => !camera.TryStreetPoint(sky, out _, out _));

            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("pause is open", s => s.overlay == "PauseOverlay");
            yield return p.WaitFrames(2);
            var viewAtPause = camera.Cam.transform.rotation;
            yield return p.Press("<Keyboard>/j", 0.35f);
            p.Check("pause holds the street camera", _ => Quaternion.Angle(viewAtPause, camera.Cam.transform.rotation) < 0.5f);
            yield return p.Press("<Keyboard>/escape");
            yield return p.WaitUntil("street is active again", s => s.overlayCount == 0);
            yield return p.Wait(0.25f);
            yield return p.Press("<Keyboard>/r");
            yield return p.WaitUntil("reset returns to the overview", _ =>
                Mathf.Abs(Mathf.DeltaAngle(camera.Yaw, 0f)) < 1f && camera.Pitch > 41f && camera.Distance > 20.6f);
        }

        [UnityTest]
        public IEnumerator TouchSeparatesWalkingOrbitAndPinch()
        {
            using var p = new PlaytestSession<MarketReadout>(nameof(TouchSeparatesWalkingOrbitAndPinch), new MarketPlaytestAdapter(),
                new PlaytestOptions { Pointer = PlaytestPointer.Touch });
            yield return p.Start(Scene);
            yield return p.WaitUntil("title is ready", s => s.state == "Title");
            MarketPreview.Go(0, 22f, 25f);
            var d = Object.FindAnyObjectByType<MarketDirector>();
            var camera = d.Rig;
            var start = d.PlayerPosition;
            yield return p.Drag(ScreenPoint(0.55f, 0.45f), ScreenPoint(0.73f, 0.58f));
            yield return p.WaitUntil("drag on the right turned and tilted the camera",
                s => s.touchMode && camera.Yaw > 30f && camera.Pitch < 35f);
            p.Check("right drag has no path or displacement",
                s => !s.hasDestination && Vector2.Distance(d.PlayerPosition, start) < 0.05f);

            var touchscreen = Touchscreen.current;
            Send(touchscreen, 30, TouchPhase.Began, 0.55f, 0.46f);
            yield return p.WaitFrames(1);
            Send(touchscreen, 31, TouchPhase.Began, 0.67f, 0.46f);
            yield return p.WaitFrames(1);
            Send(touchscreen, 30, TouchPhase.Moved, 0.48f, 0.46f);
            Send(touchscreen, 31, TouchPhase.Moved, 0.76f, 0.46f);
            yield return p.WaitFrames(2);
            Send(touchscreen, 30, TouchPhase.Ended, 0.48f, 0.46f);
            Send(touchscreen, 31, TouchPhase.Ended, 0.76f, 0.46f);
            yield return p.WaitUntil("pinching zoomed the view", _ => camera.Distance < 17f);
            p.Check("the pinch released without setting a path", s => !s.hasDestination);

            var turned = camera.Yaw;
            yield return p.Drag(ScreenPoint(0.24f, 0.31f), ScreenPoint(0.24f, 0.42f), 0.65f);
            p.Check("the left joystick moves in the direction the camera faces",
                _ => d.PlayerPosition.x > start.x + 0.25f && Mathf.Abs(Mathf.DeltaAngle(camera.Yaw, turned)) < 1f);
        }

        [UnityTest]
        public IEnumerator TheStreetStaysVisibleBesideShopsAndAtTheSouthCurb()
        {
            using var p = new PlaytestSession<MarketReadout>(nameof(TheStreetStaysVisibleBesideShopsAndAtTheSouthCurb),
                new MarketPlaytestAdapter());
            yield return p.Start(Scene);
            yield return p.WaitUntil("title is ready", s => s.state == "Title");
            MarketPreview.Go(2, 10.1f, 8.5f);
            var d = Object.FindAnyObjectByType<MarketDirector>();
            var camera = d.Rig;
            var truck = d.World.transform.Find("r6-tide").GetComponent<MeshRenderer>();

            MarketPreview.View(170f, 9f, 12f);
            p.Check("the close truck clears the reverse view without shortening the orbit",
                _ => truck.forceRenderingOff && Vector2.Distance(d.PlayerPosition, camera.Cam.transform.position) > 9f);
            MarketPreview.View(0f, 20f, 16f);
            p.Check("the full truck is visible again from the serving side", _ => !truck.forceRenderingOff);

            MarketPreview.Go(1, 25f, 24.79f);
            MarketPreview.View(0f, 42f, 21f);
            yield return p.Press("<Keyboard>/s", 0.45f);
            var feet = d.PlayerPosition;
            var chest = new Vector3(feet.x, feet.y, -0.8f);
            var ray = camera.ScreenRay(camera.WorldToScreen(chest));
            p.Check("the curb stops walking and the foreground roof clears the player's view", _ =>
                feet.y >= 2.998f && float.IsPositiveInfinity(camera.FirstBlockOnRay(d.World, ray, Vector3.Distance(ray.origin, chest))));
        }

        static void Send(Touchscreen touchscreen, int finger, TouchPhase phase, float x, float y)
        {
            InputSystem.QueueStateEvent(touchscreen, new TouchState
            {
                touchId = finger, phase = phase, position = ScreenPoint(x, y), pressure = 1f,
            });
        }
    }
}
