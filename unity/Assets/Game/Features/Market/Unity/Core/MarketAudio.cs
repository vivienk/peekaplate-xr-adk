using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>
    /// Music per district (1.5 s crossfade), the shared rain bed, district ambience layers, positional kitchen loops
    /// and one-shot effects, mixed by the audio spec's suggested volumes.
    /// </summary>
    public sealed class MarketAudio : MonoBehaviour
    {
        static readonly Dictionary<string, float> Db = new Dictionary<string, float>
        {
            ["mus-market"] = -12, ["mus-steps"] = -12, ["mus-pier"] = -12, ["amb-rain"] = -8, ["amb-rain-awning"] = -9,
            ["amb-steps-crowd"] = -12, ["amb-pier"] = -11, ["sfx-step-wet"] = -16, ["sfx-ui-move"] = -12,
            ["sfx-ui-select"] = -8, ["sfx-ui-back"] = -9, ["sfx-menu-open"] = -8, ["sfx-menu-close"] = -9, ["sfx-fav-on"] = -8,
            ["sfx-fav-off"] = -10, ["sfx-stamp"] = -5, ["sfx-find"] = -6, ["sfx-finale"] = -4, ["sfx-cat-purr"] = -6,
            ["sfx-cat-mrrp"] = -8, ["sfx-talk-blip"] = -14, ["sfx-holo-glitch"] = -9, ["sfx-vending"] = -6,
            ["sfx-puddle-reveal"] = -7, ["sfx-sizzle-loop"] = -14, ["sfx-simmer-loop"] = -12, ["sfx-bump"] = -10,
            ["sfx-grill-loop"] = -10, ["sfx-teapot-loop"] = -15, ["sfx-fryer-loop"] = -15,
            ["sfx-portal-open"] = -8, ["sfx-portal-close"] = -9, ["sfx-orbit-tick"] = -18, ["sfx-order-add"] = -9,
            ["sfx-order-remove"] = -10, ["sfx-order-place"] = -6, ["sfx-order-ready"] = -6, ["sfx-district-travel"] = -9,
            ["sfx-unlock"] = -5, ["sfx-code-key"] = -14, ["sfx-code-ok"] = -8, ["sfx-code-bad"] = -10, ["sfx-wish-tag"] = -7,
            ["sfx-bottle"] = -6, ["sfx-gull"] = -14, ["sfx-grand-finale"] = -4,
        };

        sealed class Kitchen
        {
            public AudioSource Source;
            public Vector2 Pos;
            public float Db;
            public float Gain;
        }

        MarketArt art;
        PlayerOptions options;
        AudioSource rain, awning;
        readonly AudioSource[] music = new AudioSource[3];
        readonly AudioSource[] ambience = new AudioSource[3];
        readonly float[] districtMix = new float[3];
        readonly float[] musicTime = new float[3];
        readonly List<Kitchen> kitchens = new List<Kitchen>();
        readonly Dictionary<string, AudioSource> voices = new Dictionary<string, AudioSource>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        bool started;
        float awningMix, startFade;
        float finaleDuckUntil, orderDuckUntil, portalDuck;
        int district;
        float nextGull = 30f;
        int lastStep = -1;

        public bool Started => started;
        public float PauseDuckDb { get; set; }
        public float SitMusicDuckDb { get; set; }
        public float SitRainBoostDb { get; set; }
        /// <summary>True while the AR Portal is open: music −6 dB, district ambience −3 dB.</summary>
        public bool PortalOpen { get; set; }

        public void Init(MarketArt art, PlayerOptions options)
        {
            this.art = art;
            this.options = options;
            rain = Source("Rain", "amb-rain", true);
            awning = Source("Awning", "amb-rain-awning", true);
            for (var i = 0; i < 3; i++)
            {
                music[i] = Source("Music" + i, MarketDistricts.Music[i], true);
                if (MarketDistricts.Ambience[i] != null) ambience[i] = Source("Ambience" + i, MarketDistricts.Ambience[i], true);
            }
            districtMix[0] = 1f;
            for (var i = 0; i < 10; i++) pool.Add(Source("Fx" + i, null, false));
        }

        AudioSource Source(string name, string clip, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0;
            if (clip != null) s.clip = art.Clip(clip);
            s.volume = 0;
            return s;
        }

        static float Lin(float db) => Mathf.Pow(10f, db / 20f);

        /// <summary>Starts the beds after the first input; rain and music fade in over 2 s.</summary>
        public void StartBeds()
        {
            if (started) return;
            started = true;
            startFade = 0;
            rain.Play();
            awning.Play();
            PlayDistrictBeds(district);
            foreach (var k in kitchens) k.Source.Play();
        }

        public void StopBeds()
        {
            started = false;
            rain.Stop();
            awning.Stop();
            foreach (var s in music) s.Stop();
            foreach (var s in ambience) if (s != null) s.Stop();
            foreach (var k in kitchens) k.Source.Stop();
        }

        void PlayDistrictBeds(int i)
        {
            if (!music[i].isPlaying)
            {
                music[i].time = musicTime[i] % Mathf.Max(0.01f, music[i].clip != null ? music[i].clip.length : 1f);
                music[i].Play();
            }
            if (ambience[i] != null && !ambience[i].isPlaying) ambience[i].Play();
        }

        /// <summary>Switches the music and ambience layer to a district (crossfade 1.5 s; the rain bed never restarts).</summary>
        public void SetDistrict(int index, bool crossfade)
        {
            district = index;
            if (!crossfade) for (var i = 0; i < 3; i++) districtMix[i] = i == index ? 1f : 0f;
            if (started) PlayDistrictBeds(index);
            nextGull = Random.Range(25f, 60f);
        }

        /// <summary>Replaces the positional kitchen loops with the current district's (each starts at a random offset).</summary>
        public void SetKitchens(IEnumerable<(string clip, Vector2 pos, float db)> loops)
        {
            foreach (var k in kitchens) Destroy(k.Source.gameObject);
            kitchens.Clear();
            foreach (var (clip, pos, db) in loops)
            {
                var s = Source("Kitchen " + clip, clip, true);
                var k = new Kitchen { Source = s, Pos = pos, Db = db };
                kitchens.Add(k);
                if (spatial) Place(s, true, new Vector3(pos.x, pos.y, -1.1f));
                if (started && s.clip != null)
                {
                    s.time = Random.Range(0f, s.clip.length * 0.9f);
                    s.Play();
                }
            }
        }

        public void FinaleDuck(float seconds) => finaleDuckUntil = Time.unscaledTime + seconds;

        public void OrderDuck(float seconds) => orderDuckUntil = Mathf.Max(orderDuckUntil, Time.unscaledTime + seconds);

        bool spatial;

        /// <summary>
        /// VR: kitchen loops, gulls and the sounds of things you use come from where they are around your head (the
        /// listener follows the headset), fading over the same 2 to 8 tiles as the flat mix.
        /// </summary>
        public void SetSpatial(bool on)
        {
            spatial = on;
            foreach (var k in kitchens) Place(k.Source, on, new Vector3(k.Pos.x, k.Pos.y, -1.1f));
        }

        static void Place(AudioSource s, bool on, Vector3 at)
        {
            s.spatialBlend = on ? 1f : 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = 8f;
            s.dopplerLevel = 0f;
            s.spread = 40f;
            s.transform.position = at;
        }

        /// <summary>A one-shot from a place in the street (heard there in VR, centred in the window).</summary>
        public AudioSource PlayAt(string id, Vector3 at, float gain = 1f)
        {
            var s = Play(id, gain);
            if (s != null && spatial) Place(s, true, at);
            return s;
        }

        /// <summary>Kitchen loop levels from the player's distance (full within 2 tiles, silent beyond 8) and the awning mix.</summary>
        public void SetListener(Vector2 feet, float awningAmount)
        {
            foreach (var k in kitchens) k.Gain = spatial ? 1f : Mathf.Clamp01(1f - (Vector2.Distance(feet, k.Pos) - 2f) / 6f);
            awningMix = Mathf.MoveTowards(awningMix, awningAmount, Time.unscaledDeltaTime);
        }

        void Update()
        {
            if (!started) return;
            var dt = Time.unscaledDeltaTime;
            startFade = Mathf.Min(1f, startFade + dt / 2f);
            for (var i = 0; i < 3; i++)
            {
                districtMix[i] = Mathf.MoveTowards(districtMix[i], i == district ? 1f : 0f, dt / 1.5f);
                if (music[i].isPlaying) musicTime[i] = music[i].time;
                if (districtMix[i] <= 0f && i != district)
                {
                    if (music[i].isPlaying) music[i].Stop();
                    if (ambience[i] != null && ambience[i].isPlaying) ambience[i].Stop();
                }
            }
            portalDuck = Mathf.MoveTowards(portalDuck, PortalOpen ? 1f : 0f, dt / (PortalOpen ? 0.3f : 0.5f));
            var sfx = options.Sound ? 1f : 0f;
            // The largest duck wins (portal, order bell, finale jingle); pause and bench add on top as in the slice.
            var eventDuck = Mathf.Min(-6f * portalDuck, Time.unscaledTime < orderDuckUntil || Time.unscaledTime < finaleDuckUntil ? -6f : 0f);
            var duck = PauseDuckDb + SitMusicDuckDb + eventDuck;
            for (var i = 0; i < 3; i++)
            {
                // Equal-power crossfade.
                var m = Mathf.Sin(districtMix[i] * Mathf.PI * 0.5f);
                music[i].volume = options.Music ? Lin(Db[MarketDistricts.Music[i]] + duck) * startFade * m : 0f;
                if (ambience[i] != null)
                    ambience[i].volume = Lin(Db[MarketDistricts.Ambience[i]] - 3f * portalDuck) * startFade * m * sfx;
            }
            var rainDb = Db["amb-rain"] + SitRainBoostDb - 6f * awningMix;
            rain.volume = Lin(rainDb) * startFade * sfx;
            awning.volume = Lin(Db["amb-rain-awning"] + SitRainBoostDb) * awningMix * startFade * sfx;
            foreach (var k in kitchens) k.Source.volume = Lin(k.Db) * k.Gain * startFade * sfx;

            if (district == 2 && PauseDuckDb == 0)
            {
                nextGull -= dt;
                if (nextGull <= 0)
                {
                    nextGull = Random.Range(25f, 60f);
                    var s = Play("sfx-gull", 1f, 0.06f);
                    if (s != null && spatial)
                    {
                        // Gulls wheel somewhere overhead, around the listener.
                        var ears = AudioListenerPosition();
                        var a = Random.Range(0f, Mathf.PI * 2f);
                        Place(s, true, ears + new Vector3(Mathf.Cos(a) * 5f, Mathf.Sin(a) * 5f, -4f));
                        s.maxDistance = 14f;
                    }
                    else if (s != null) s.panStereo = Random.Range(-0.6f, 0.6f);
                }
            }
        }

        static Vector3 AudioListenerPosition()
        {
            var l = FindAnyObjectByType<AudioListener>();
            return l != null ? l.transform.position : Vector3.zero;
        }

        public void SetPaused(bool paused)
        {
            AudioListener.pause = paused;
        }

        /// <summary>Plays a UI sound (restarts its own voice).</summary>
        public void Ui(string id) => Play(id, 1f, 0f, true);

        /// <summary>Plays a one-shot. Variants: pass the family id (e.g. <c>sfx-step-wet</c>) to pick a file.</summary>
        public AudioSource Play(string id, float gain = 1f, float pitchJitter = 0f, bool restart = false, string variant = null)
        {
            if (!started || !options.Sound) return null;
            var clip = art.Clip(variant ?? id);
            if (clip == null) return null;
            AudioSource s;
            if (restart && voices.TryGetValue(id, out var v) && v != null)
            {
                s = v;
                s.Stop();
            }
            else s = Free();
            if (s == null) return null;
            s.clip = clip;
            s.volume = Lin(Db.TryGetValue(id, out var db) ? db : -10f) * gain;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.panStereo = 0;
            s.spatialBlend = 0f;
            s.Play();
            voices[id] = s;
            return s;
        }

        public bool IsPlaying(string id) => voices.TryGetValue(id, out var s) && s != null && s.isPlaying;

        public void Step()
        {
            int n;
            do n = Random.Range(1, 4); while (n == lastStep);
            lastStep = n;
            Play("sfx-step-wet", 1f, 0.05f, true, "sfx-step-wet-" + n);
        }

        AudioSource Free()
        {
            foreach (var s in pool) if (!s.isPlaying) return s;
            return pool[0];
        }
    }
}
