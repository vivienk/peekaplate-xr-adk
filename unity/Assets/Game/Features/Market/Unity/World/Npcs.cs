using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>A market cat: sleeps until the player is within 2 tiles, sits awake and blinks, purrs when greeted.</summary>
    public sealed class CatNpc : MonoBehaviour
    {
        /// <summary>The sprite sheet (a find's id is never a sheet name).</summary>
        public string Sheet;
        public string Id;
        public SpriteRenderer Sr;
        Sprite[] frames;
        MarketClock clock;
        System.Func<Vector2> player;
        MarketAudio sound;
        float t, awayFor, happyFor, blinkIn;
        bool awake;
        public float Pitch = 1f;

        public void Init(Sprite[] f, MarketClock c, System.Func<Vector2> playerPos, MarketAudio a)
        {
            frames = f;
            clock = c;
            player = playerPos;
            sound = a;
            ResetState();
        }

        public void ResetState()
        {
            awake = false;
            happyFor = 0;
            awayFor = 99;
            Sr.sprite = frames[0];
        }

        public void Greet() => happyFor = 2f;

        void Update()
        {
            var dt = clock.Dt;
            t += dt;
            var near = (player() - (Vector2)transform.position).sqrMagnitude <= 4f;
            if (near)
            {
                if (!awake)
                {
                    awake = true;
                    blinkIn = 1.8f;
                    sound.Play("sfx-cat-mrrp", 0.8f);
                }
                awayFor = 0;
            }
            else
            {
                awayFor += dt;
                if (awake && awayFor >= 3f) awake = false;
            }
            if (happyFor > 0)
            {
                happyFor -= dt;
                Sr.sprite = frames[4 + (int)(t / 0.16f) % 2];
                return;
            }
            if (!awake)
            {
                Sr.sprite = frames[(int)(t / 0.7f) % 2];
                return;
            }
            blinkIn -= dt;
            if (blinkIn <= -0.15f) blinkIn = Random.Range(2f, 4f);
            Sr.sprite = frames[blinkIn < 0 ? 3 : 2];
        }
    }

    /// <summary>A seated or standing street person: idle loop, talk frames while their line types.</summary>
    public sealed class StreetPerson : MonoBehaviour
    {
        public SpriteRenderer Sr;
        public bool Talking;
        Sprite[] frames;
        MarketClock clock;
        float idleTime, t;

        public void Init(Sprite[] f, MarketClock c, float idleFrameTime)
        {
            frames = f;
            clock = c;
            idleTime = idleFrameTime;
        }

        void Update()
        {
            t += clock.Dt;
            Sr.sprite = Talking ? frames[2 + (int)(t / 0.18f) % 2] : frames[(int)(t / idleTime) % 2];
        }
    }

    /// <summary>A hologram ad: loops 0→1→0→3 at 120 ms with an occasional glitch; plays the scan glitch on demand.</summary>
    public sealed class HoloAd : MonoBehaviour
    {
        public SpriteRenderer Sr, Bloom;
        Sprite[] frames;
        MarketClock clock;
        float t, glitchIn, scanT = -1;
        static readonly int[] Loop = { 0, 1, 0, 3 };
        static readonly int[] Scan = { 4, 2, 4 };

        public void Init(Sprite[] f, MarketClock c)
        {
            frames = f;
            clock = c;
            glitchIn = Random.Range(3f, 6f);
        }

        public void PlayScan() => scanT = 0;

        public bool Scanning => scanT >= 0;

        void Update()
        {
            var dt = clock.Dt;
            int frame;
            if (scanT >= 0)
            {
                scanT += Time.unscaledDeltaTime;
                var i = (int)(scanT / 0.08f);
                if (i >= 3) { scanT = -1; frame = 0; }
                else frame = Scan[i];
            }
            else if (clock.ReducedMotion) frame = 0;
            else
            {
                t += dt;
                glitchIn -= dt;
                if (glitchIn < 0)
                {
                    frame = 2;
                    if (glitchIn < -0.08f) glitchIn = Random.Range(3f, 6f);
                }
                else frame = Loop[(int)(t / 0.12f) % 4];
            }
            Sr.sprite = frames[frame];
            if (Bloom != null) Bloom.sprite = frames[frame];
        }
    }

    /// <summary>A secret puddle: its charm fades in while the player stands in it and can be recorded once.</summary>
    public sealed class SecretPuddle : MonoBehaviour
    {
        public string Id;
        public string CharmName;
        public Rect Ellipse;
        public SpriteRenderer Charm, CharmGlow;
        Sprite[] frames;
        MarketClock clock;
        MarketAudio sound;
        System.Func<Vector2> player;
        float alpha, t, rippleIn;
        bool inside;
        System.Action<Vector2> ripple;

        public bool PlayerInside => inside;

        public void Init(Sprite[] charmFrames, MarketClock c, MarketAudio a, System.Func<Vector2> playerPos, System.Action<Vector2> spawnRipple)
        {
            frames = charmFrames;
            clock = c;
            sound = a;
            player = playerPos;
            ripple = spawnRipple;
            rippleIn = Random.Range(0f, 3f);
            ResetState();
        }

        public void ResetState()
        {
            inside = false;
            alpha = 0;
            Apply();
        }

        void Update()
        {
            var p = player();
            var d = p - Ellipse.center;
            var rx = Ellipse.width * 0.5f;
            var ry = Ellipse.height * 0.5f;
            var now = rx > 0 && ry > 0 && d.x * d.x / (rx * rx) + d.y * d.y / (ry * ry) <= 1f;
            if (now && !inside) sound.Play("sfx-puddle-reveal");
            inside = now;
            var dt = Time.unscaledDeltaTime;
            alpha = Mathf.MoveTowards(alpha, inside ? 1f : 0f, dt / (inside ? 0.3f : 0.3f));
            t += clock.Dt;
            rippleIn -= clock.Dt;
            if (rippleIn <= 0)
            {
                rippleIn = 3f;
                ripple?.Invoke(Ellipse.center);
            }
            Apply();
        }

        void Apply()
        {
            var f = frames[clock != null && clock.ReducedMotion ? 0 : (int)(t / 0.25f) % 2];
            Charm.sprite = f;
            CharmGlow.sprite = f;
            Charm.color = new Color(1, 1, 1, alpha * 0.9f);
            CharmGlow.color = new Color(1, 1, 1, alpha * 0.5f);
            Charm.enabled = CharmGlow.enabled = alpha > 0.001f;
        }
    }

    /// <summary>An umbrella walker: ping-pongs along its path at 28 px/s, pausing 1–3 s at the ends; waits for the player, then turns back.</summary>
    public sealed class Walker : MonoBehaviour
    {
        public SpriteRenderer Sr;
        Sprite[] frames;
        MarketClock clock;
        List<Vector2> path;
        System.Func<Rect> playerBox;
        int target, dir = 1;
        float pause, wait, animT;
        Vector2 facing;
        int frame;
        const float Speed = 28f / 16f;
        public static readonly Vector2 FootSize = new Vector2(12f / 16f, 6f / 16f);

        public void Init(Sprite[] f, MarketClock c, List<Vector2> p, System.Func<Rect> player)
        {
            frames = f;
            clock = c;
            path = p;
            playerBox = player;
            ResetState();
        }

        public void ResetState()
        {
            transform.position = path[0];
            target = 1;
            dir = 1;
            pause = Random.Range(0f, 1.5f);
            wait = 0;
            Face(path[1] - path[0]);
            frame = 0;
        }

        public Rect FootBox => CollisionWorld.BoxAt(transform.position, FootSize);

        void Face(Vector2 d)
        {
            if (d.sqrMagnitude > 0.0001f) facing = d;
        }

        public void Present(CameraRig rig)
        {
            Sr.transform.rotation = rig.Billboard;
            Sr.sprite = frames[rig.FacingRow(facing) * 4 + frame];
        }

        void Update()
        {
            var dt = clock.Dt;
            if (dt <= 0) return;
            if (pause > 0)
            {
                pause -= dt;
                frame = 0;
                return;
            }
            Vector2 pos = transform.position;
            var goal = path[target];
            var to = goal - pos;
            var step = Speed * dt;
            Face(to);
            // Wait when the player stands just ahead.
            var ahead = CollisionWorld.BoxAt(pos + to.normalized * (10f / 16f), FootSize);
            // Standing on its waypoint (just turned back) it has no "ahead" and moves on to the next one.
            if (to.sqrMagnitude > 1e-6f && ahead.Overlaps(playerBox()))
            {
                wait += dt;
                frame = 0;
                if (wait >= 2f)
                {
                    wait = 0;
                    dir = -dir;
                    target = Mathf.Clamp(target + dir, 0, path.Count - 1);
                    if (target == (dir > 0 ? 0 : path.Count - 1)) target = dir > 0 ? 1 : path.Count - 2;
                }
                return;
            }
            wait = 0;
            if (to.magnitude <= step)
            {
                transform.position = goal;
                var next = target + dir;
                if (next < 0 || next >= path.Count)
                {
                    dir = -dir;
                    next = target + dir;
                    pause = Random.Range(1f, 3f);
                }
                target = next;
                Face(path[target] - goal);
            }
            else transform.position = pos + to.normalized * step;
            animT += dt;
            frame = (int)(animT / 0.16f) % 4;
        }
    }
}
