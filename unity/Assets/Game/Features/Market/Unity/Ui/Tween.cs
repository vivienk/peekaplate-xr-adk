using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>Runs small UI and world animations on unscaled time. One runner lives on each animated object.</summary>
    public sealed class Tween : MonoBehaviour
    {
        sealed class Job
        {
            public string Channel;
            public float Start, Duration;
            public Action<float> Step;
            public Action Done;
        }

        readonly List<Job> jobs = new List<Job>();

        public static void Run(Component owner, string channel, float duration, Action<float> step, Action done = null)
        {
            if (owner == null) return;
            var runner = Ui.GetOrAdd<Tween>(owner);
            runner.Add(channel, duration, step, done);
        }

        public static void Stop(Component owner, string channel)
        {
            var runner = owner != null ? owner.GetComponent<Tween>() : null;
            if (runner != null) runner.jobs.RemoveAll(j => j.Channel == channel);
        }

        void Add(string channel, float duration, Action<float> step, Action done)
        {
            jobs.RemoveAll(j => j.Channel == channel);
            if (duration <= 0f)
            {
                step(1f);
                done?.Invoke();
                return;
            }
            jobs.Add(new Job { Channel = channel, Start = Time.unscaledTime, Duration = duration, Step = step, Done = done });
            step(0f);
        }

        void Update()
        {
            for (var i = jobs.Count - 1; i >= 0; i--)
            {
                if (i >= jobs.Count) continue;
                var j = jobs[i];
                var t = Mathf.Clamp01((Time.unscaledTime - j.Start) / j.Duration);
                j.Step(t);
                if (t >= 1f)
                {
                    jobs.Remove(j);
                    j.Done?.Invoke();
                }
            }
        }

        public static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        public static float EaseInOut(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
}
