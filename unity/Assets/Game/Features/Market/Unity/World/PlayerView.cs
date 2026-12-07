using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>The raincoat kid: 8-way walking with slide collision, click-to-walk paths, animation, footsteps, bump, sitting and a wet reflection.</summary>
    public sealed class PlayerView : MonoBehaviour
    {
        public const float Speed = 72f / 16f;
        public static readonly Vector2 FootSize = new Vector2(10f / 16f, 6f / 16f);

        MarketArt art;
        MarketAudio sound;
        CollisionWorld world;
        SpriteRenderer body, reflection;
        Transform visual;
        Sprite[] frames;
        Vector2 velocity;
        int facing; // 0 down, 1 up, 2 left, 3 right
        float animT, interactFor, stuckFor, freeFor = 1f, pathStuck;
        int lastWalkFrame = -1;
        bool bumpArmed = true;
        List<Vector2> path;
        int pathIndex;
        Vector2 lastPathPos;
        public System.Action ArrivedAtDestination;
        public bool Sitting { get; private set; }
        public bool HasDestination => path != null;
        public Vector2 Feet => transform.position;
        public Rect FootBox => CollisionWorld.BoxAt(Feet, FootSize);
        public Vector2 Facing => facing == 0 ? Vector2.down : facing == 1 ? Vector2.up : facing == 2 ? Vector2.left : Vector2.right;
        public bool Moving => velocity.sqrMagnitude > 0.01f;

        public void Init(MarketArt a, MarketAudio au, CollisionWorld w)
        {
            art = a;
            sound = au;
            world = w;
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            visual.rotation = WorldLook.Billboard;
            body = visual.gameObject.AddComponent<SpriteRenderer>();
            body.sortingOrder = Order.World;
            body.spriteSortPoint = SpriteSortPoint.Pivot;
            body.sharedMaterial = WorldLook.Player;
            // The raincoat mirrored in the wet street: a flipped copy lying flat, hanging toward the camera from the feet.
            var r = new GameObject("Reflection");
            r.transform.SetParent(visual, false);
            r.transform.rotation = Quaternion.identity;
            r.transform.localPosition = new Vector3(0, 0.01f, 0);
            reflection = r.AddComponent<SpriteRenderer>();
            reflection.flipY = true;
            reflection.sortingOrder = Order.PlayerReflection;
            reflection.sharedMaterial = WorldLook.Soft;
            reflection.color = new Color(0.8f, 0.8f, 0.9f, 0.3f);
            var shadow = new GameObject("Shadow");
            shadow.transform.SetParent(transform, false);
            shadow.transform.rotation = Quaternion.identity;
            shadow.transform.localPosition = new Vector3(0, 0, -0.012f);
            shadow.transform.localScale = new Vector3(0.7f, 0.35f, 1f);
            shadow.layer = WorldLook.FlatLayer;
            var ssr = shadow.AddComponent<SpriteRenderer>();
            ssr.sprite = a.Single("world/fx/glow-radial", 0.5f, 0.5f);
            ssr.sharedMaterial = WorldLook.Soft;
            ssr.color = new Color(0.02f, 0.01f, 0.06f, 0.55f);
        }

        public void SetOutfit(string coat, string hat)
        {
            frames = art.Frames("characters/player-" + coat + "-" + hat, 16, 24);
            Apply(CurrentFrame());
        }

        public void Teleport(Vector2 p)
        {
            transform.position = p;
            velocity = Vector2.zero;
            path = null;
            Sitting = false;
            body.sortingOrder = Order.World;
            facing = 1;
            Apply(CurrentFrame());
        }

        public void FaceDown() { facing = 0; Apply(CurrentFrame()); }

        /// <summary>Faces a direction (rows: 0 down, 1 up, 2 left, 3 right).</summary>
        public void Face(Vector2 dir)
        {
            facing = dir.x < 0 ? 2 : dir.x > 0 ? 3 : dir.y > 0 ? 1 : 0;
            Apply(CurrentFrame());
        }

        public void SetDestination(List<Vector2> p)
        {
            path = p;
            pathIndex = p != null && p.Count > 1 ? 1 : 0;
            pathStuck = 0;
            lastPathPos = Feet;
        }

        public void ClearDestination() => path = null;

        public void PlayInteract() => interactFor = 0.25f;

        public void Sit(Vector2 seat)
        {
            Sitting = true;
            body.sortingOrder = Order.World + 1; // seated players draw in front of the bench they sit on
            path = null;
            velocity = Vector2.zero;
            var from = Feet;
            Tween.Run(this, "sit", 0.15f, t => transform.position = Vector2.Lerp(from, seat, t));
            facing = 0;
        }

        public void Stand(Vector2 at)
        {
            Sitting = false;
            body.sortingOrder = Order.World;
            Tween.Stop(this, "sit");
            transform.position = at;
        }

        /// <summary>Moves by a step the player took in their room (VR), sliding along walls like walking.</summary>
        public void Nudge(Vector2 step)
        {
            if (Sitting || step.sqrMagnitude < 1e-8f) return;
            transform.position = world.MoveAndSlide(Feet, FootSize, step);
        }

        /// <summary>Hides the raincoat kid (in VR the player is the camera).</summary>
        public void SetHidden(bool hidden) => visual.gameObject.SetActive(!hidden);

        /// <summary>Moves with the given input (−1..1 per axis, already clamped). Returns true while walking.</summary>
        public void Tick(Vector2 input, float dt, bool allowMove)
        {
            if (Sitting || !allowMove)
            {
                velocity = Vector2.zero;
                Animate(dt);
                return;
            }
            var wish = input;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            if (wish.sqrMagnitude < 0.0001f && path != null) wish = FollowPath(dt);
            var target = wish * Speed;
            var rate = target.sqrMagnitude > velocity.sqrMagnitude ? Speed / 0.08f : Speed / 0.06f;
            velocity = Vector2.MoveTowards(velocity, target, rate * dt);
            if (wish.sqrMagnitude > 0.0001f)
            {
                var ax = Mathf.Abs(wish.x);
                var ay = Mathf.Abs(wish.y);
                if (ax > ay + 0.001f) facing = wish.x > 0 ? 3 : 2;
                else if (ay > ax + 0.001f) facing = wish.y > 0 ? 1 : 0;
            }
            var before = Feet;
            var after = world.MoveAndSlide(before, FootSize, velocity * dt);
            if (wish.sqrMagnitude > 0.25f && (after - before).magnitude < velocity.magnitude * dt * 0.3f)
                after = SlipAround(before, after, wish, dt);
            transform.position = after;
            var moved = (after - before).magnitude;
            var expected = velocity.magnitude * dt;
            // Bump: pushing into a wall for 0.25 s with no progress.
            if (wish.sqrMagnitude > 0.25f && expected > 0.0001f && moved < expected * 0.2f)
            {
                stuckFor += dt;
                freeFor = 0;
                if (stuckFor >= 0.25f && bumpArmed && path == null)
                {
                    sound.Play("sfx-bump", 1f, 0f, true);
                    bumpArmed = false;
                }
            }
            else
            {
                stuckFor = 0;
                if (moved > 0.0001f)
                {
                    freeFor += dt;
                    if (freeFor >= 0.5f) bumpArmed = true;
                }
            }
            if (moved < 0.0001f && wish.sqrMagnitude > 0.0001f) velocity = Vector2.zero;
            Animate(dt);
        }

        /// <summary>
        /// Walking straight into a small thing (a lamp post, a plant, a cat), the player eases sideways toward its
        /// nearer free edge instead of stopping dead, as long as the way past is within three quarters of a tile.
        /// </summary>
        Vector2 SlipAround(Vector2 before, Vector2 after, Vector2 wish, float dt)
        {
            var d = Mathf.Abs(wish.x) >= Mathf.Abs(wish.y) ? new Vector2(Mathf.Sign(wish.x), 0) : new Vector2(0, Mathf.Sign(wish.y));
            if (Mathf.Abs(Vector2.Dot(wish.normalized, d)) < 0.85f) return after;
            var perp = new Vector2(-d.y, d.x);
            for (var k = 0.0625f; k <= 0.75f; k += 0.0625f)
                foreach (var side in new[] { 1f, -1f })
                {
                    var probe = before + perp * (side * k);
                    if (world.Overlaps(CollisionWorld.BoxAt(probe, FootSize)) || world.Overlaps(CollisionWorld.BoxAt(probe + d * 0.2f, FootSize))) continue;
                    var slide = world.MoveAndSlide(before, FootSize, perp * (side * Mathf.Min(k, Speed * dt)));
                    return (slide - before).sqrMagnitude > 1e-6f ? slide : after;
                }
            return after;
        }

        Vector2 FollowPath(float dt)
        {
            if (pathIndex >= path.Count)
            {
                path = null;
                ArrivedAtDestination?.Invoke();
                return Vector2.zero;
            }
            var goal = path[pathIndex];
            var to = goal - Feet;
            if (to.magnitude < 0.08f)
            {
                pathIndex++;
                if (pathIndex >= path.Count)
                {
                    path = null;
                    ArrivedAtDestination?.Invoke();
                    return Vector2.zero;
                }
                goal = path[pathIndex];
                to = goal - Feet;
            }
            // Drop the destination when no progress is made for 0.6 s.
            if ((Feet - lastPathPos).sqrMagnitude > 0.0004f) { lastPathPos = Feet; pathStuck = 0; }
            else
            {
                pathStuck += dt;
                if (pathStuck > 0.6f) { path = null; return Vector2.zero; }
            }
            // Slow on the final approach so the player stops on the point.
            var dir = to.normalized;
            if (pathIndex == path.Count - 1 && to.magnitude < Speed * 0.08f) return dir * Mathf.Max(0.2f, to.magnitude / (Speed * 0.08f));
            return dir;
        }

        int CurrentFrame(int row)
        {
            if (Sitting) return 7;
            if (interactFor > 0) return row * 8 + 6;
            if (Moving)
            {
                var speedK = Mathf.Clamp(velocity.magnitude / Speed, 0.4f, 1f);
                var f = (int)(animT / (0.125f / speedK)) % 4;
                return row * 8 + 2 + f;
            }
            return row * 8 + (int)(animT / 0.5f) % 2;
        }

        int CurrentFrame() => CurrentFrame(facing);

        public void Present(CameraRig rig)
        {
            visual.rotation = rig.Billboard;
            if (frames != null) body.sprite = frames[CurrentFrame(rig.FacingRow(Facing))];
        }

        void Animate(float dt)
        {
            animT += dt;
            if (interactFor > 0) interactFor -= dt;
            var idx = CurrentFrame();
            if (Moving)
            {
                var walkFrame = (idx % 8) - 2;
                if (walkFrame != lastWalkFrame && (walkFrame == 1 || walkFrame == 3)) sound.Step();
                lastWalkFrame = walkFrame;
            }
            else lastWalkFrame = -1;
            Apply(idx);
        }

        void Apply(int idx)
        {
            if (frames == null) return;
            body.sprite = frames[idx];
            reflection.sprite = frames[idx];
            // Pixel-snap the drawn sprite; the logical position stays smooth.
            var p = (Vector2)transform.position;
            visual.position = new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0);
            reflection.enabled = false; // the wet-street mirror shows the raincoat now
        }

        void LateUpdate()
        {
            var p = (Vector2)transform.position;
            visual.position = new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0);
        }
    }
}
