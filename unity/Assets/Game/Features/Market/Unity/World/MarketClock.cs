using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>World time for ambient life: stops while the Pause overlay is open. Reduced motion is read here too.</summary>
    public sealed class MarketClock
    {
        public bool Paused;
        public bool ReducedMotion;
        public float Time { get; private set; }
        public float Dt { get; private set; }

        public void Advance(float unscaledDt)
        {
            Dt = Paused ? 0f : Mathf.Min(unscaledDt, 0.1f);
            Time += Dt;
        }
    }

    /// <summary>Plays a frame list on a SpriteRenderer with per-frame or uniform timing, driven by the market clock.</summary>
    public sealed class SpriteAnim : MonoBehaviour
    {
        public SpriteRenderer Target;
        public Sprite[] Frames;
        public float FrameTime = 0.2f;
        public bool Loop = true;
        /// <summary>Flicker mode: hold frame 0 for a random time, then play the rest once.</summary>
        public Vector2 HoldRange;
        public float[] FlickerTimes;
        public System.Action<int> OnFrame;
        MarketClock clock;
        float t, hold;
        int index;
        bool flickering;

        public SpriteAnim Init(MarketClock c, SpriteRenderer r, Sprite[] frames, float frameTime, bool loop = true)
        {
            clock = c;
            Target = r;
            Frames = frames;
            FrameTime = frameTime;
            Loop = loop;
            index = 0;
            t = 0;
            if (Frames != null && Frames.Length > 0) Target.sprite = Frames[0];
            return this;
        }

        public SpriteAnim Flicker(Vector2 holdRange, params float[] times)
        {
            HoldRange = holdRange;
            FlickerTimes = times;
            hold = Random.Range(holdRange.x, holdRange.y);
            return this;
        }

        public int Index => index;

        public void SetFrames(Sprite[] frames, float frameTime)
        {
            if (Frames == frames) return;
            Frames = frames;
            FrameTime = frameTime;
            index = 0;
            t = 0;
            if (frames != null && frames.Length > 0) Target.sprite = frames[0];
            OnFrame?.Invoke(0);
        }

        public void Restart()
        {
            index = 0;
            t = 0;
            if (Frames != null && Frames.Length > 0) Target.sprite = Frames[0];
        }

        void Update()
        {
            if (clock == null || Frames == null || Frames.Length == 0) return;
            if (FlickerTimes != null)
            {
                if (clock.ReducedMotion) { Show(0); return; }
                t += clock.Dt;
                if (!flickering)
                {
                    if (t < hold) return;
                    flickering = true;
                    t = 0;
                    index = 1;
                    Show(Frames.Length > 1 ? 1 : 0);
                    return;
                }
                var k = index - 1;
                if (t < FlickerTimes[k]) return;
                t = 0;
                index++;
                if (index - 1 >= FlickerTimes.Length)
                {
                    flickering = false;
                    index = 0;
                    hold = Random.Range(HoldRange.x, HoldRange.y);
                    Show(0);
                    return;
                }
                // Alternate dim and bright frames through the flicker sequence.
                Show(index % 2 == 1 ? Mathf.Min(1, Frames.Length - 1) : 0);
                return;
            }
            if (Frames.Length < 2) return;
            t += clock.Dt;
            while (t >= FrameTime)
            {
                t -= FrameTime;
                if (index + 1 >= Frames.Length)
                {
                    if (!Loop) { enabled = false; return; }
                    index = 0;
                }
                else index++;
                Target.sprite = Frames[index];
                OnFrame?.Invoke(index);
            }
        }

        void Show(int i)
        {
            if (Target.sprite != Frames[i]) Target.sprite = Frames[i];
            OnFrame?.Invoke(i);
        }

        public bool IsDim => FlickerTimes != null && flickering && index % 2 == 1;
    }
}
