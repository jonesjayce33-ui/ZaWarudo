// ZA WARUDO test build: press the alternate-use button on BOTH hands at once to stop / resume time.
using System;
using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace ZaWarudo
{
    public class TimeStopScript : ThunderScript
    {
        private struct BodyState { public bool kinematic; public Vector3 velocity, angular; }

        private class Frozen
        {
            public readonly Dictionary<Rigidbody, BodyState> bodies = new Dictionary<Rigidbody, BodyState>();
            public readonly Dictionary<Animator, float> animators = new Dictionary<Animator, float>();
            public bool brainStopped;
        }

        private readonly Dictionary<Creature, Frozen> creatures = new Dictionary<Creature, Frozen>();
        private readonly Dictionary<Item, Frozen> items = new Dictionary<Item, Frozen>();
        private bool stopped, comboHeld;
        internal static TimeStopScript Instance;

        // Knockback stored while time is stopped. Raise Strength for bigger launches.
        private const float Strength = 1f, MaxSpeed = 12f;
        private class Push { public Vector3 velocity; public RagdollPart part; }
        private readonly Dictionary<Creature, Push> pushes = new Dictionary<Creature, Push>();
        private readonly Dictionary<Creature, Creature.DamageEvent> hooks = new Dictionary<Creature, Creature.DamageEvent>();
        private readonly List<KeyValuePair<Creature, Push>> pending = new List<KeyValuePair<Creature, Push>>();

        public override void ScriptEnable()
        {
            base.ScriptEnable();
            Instance = this;
            EventManager.onLevelUnload += OnLevelUnload;
            Debug.Log("[ZaWarudo] loaded");
        }

        public override void ScriptDisable()
        {
            EventManager.onLevelUnload -= OnLevelUnload;
            Resume();
            Instance = null;
            base.ScriptDisable();
        }

        private void OnLevelUnload(LevelData levelData, LevelData.Mode mode, EventTime eventTime)
        {
            stopped = false;
            Unhook();
            pushes.Clear();
            pending.Clear();
            creatures.Clear();
            items.Clear();
        }

        public override void ScriptUpdate()
        {
            base.ScriptUpdate();
            var right = PlayerControl.GetHand(Side.Right);
            var left = PlayerControl.GetHand(Side.Left);
            if (right == null || left == null) return;

            bool combo = right.alternateUsePressed && left.alternateUsePressed;
            if (combo && !comboHeld) Toggle();
            comboHeld = combo;
        }

        // Used by both the two-button control and the spell wheel.
        internal void Toggle()
        {
            if (stopped) Resume();
            else { stopped = true; Debug.Log("[ZaWarudo] time stopped"); }
            PlayerControl.GetHand(Side.Right)?.HapticShort(1f);
            PlayerControl.GetHand(Side.Left)?.HapticShort(1f);
        }

        // Runs every physics step, so new spawns and newly thrown objects freeze too.
        public override void ScriptFixedUpdate()
        {
            base.ScriptFixedUpdate();
            // Applied one physics step after resuming, once the enemy is active again.
            if (!stopped && pending.Count > 0)
            {
                foreach (var pair in pending)
                    try { Launch(pair.Key, pair.Value); } catch (Exception e) { Debug.LogException(e); }
                pending.Clear();
            }
            if (!stopped || Player.local == null || Player.local.creature == null) return;

            if (Creature.allActive != null)
                foreach (var c in Creature.allActive.ToArray())
                    try { FreezeCreature(c); } catch (Exception e) { Debug.LogException(e); }

            if (Item.allActive != null)
                foreach (var i in Item.allActive.ToArray())
                    try { FreezeItem(i); } catch (Exception e) { Debug.LogException(e); }
        }

        private void FreezeCreature(Creature c)
        {
            if (c == null || c.isPlayer || c.ragdoll == null || !c.loaded) return;

            // Never hold a corpse: release it where it is and let the game's physics take over.
            if (c.isKilled)
            {
                if (creatures.TryGetValue(c, out var dead))
                {
                    RestoreAnimators(dead);
                    Thaw(dead, false);
                    creatures.Remove(c);
                }
                return;
            }

            if (!creatures.TryGetValue(c, out var f))
            {
                f = new Frozen();
                creatures.Add(c, f);
                Hook(c);
                if (c.brain != null && c.brain.instance != null && c.brain.instance.isActive)
                {
                    c.brain.Stop();
                    f.brainStopped = true;
                }
                foreach (var a in c.GetComponentsInChildren<Animator>())
                {
                    f.animators[a] = a.speed;
                }
            }

            foreach (var a in f.animators.Keys) if (a != null) a.speed = 0f;

            // Let the player drag a frozen enemy.
            if (c.ragdoll.isGrabbed || c.ragdoll.isTkGrabbed) { Thaw(f, false); return; }

            var mover = c.locomotion != null && c.locomotion.physicBody != null ? c.locomotion.physicBody.rigidBody : null;
            if (mover != null && !mover.isKinematic) mover.velocity = Vector3.zero;
            foreach (var part in c.ragdoll.parts)
                if (part != null && part.physicBody != null) Hold(f, part.physicBody.rigidBody);
        }

        private void Hook(Creature c)
        {
            if (hooks.ContainsKey(c)) return;
            Creature.DamageEvent handler = (hit, time) =>
            {
                if (!stopped || time != EventTime.OnEnd || hit == null || Player.local == null) return;
                // Push away from the player, as hard as the blow landed.
                var direction = (hit.contactPoint - Player.local.creature.transform.position).normalized;
                if (!pushes.TryGetValue(c, out var push)) { push = new Push(); pushes.Add(c, push); }
                push.velocity = Vector3.ClampMagnitude(push.velocity + direction * hit.impactVelocity.magnitude * Strength, MaxSpeed);
                if (hit.damageStruct.hitRagdollPart != null) push.part = hit.damageStruct.hitRagdollPart;
            };
            c.OnDamageEvent += handler;
            hooks.Add(c, handler);
        }

        private void Unhook()
        {
            foreach (var pair in hooks) if (pair.Key != null) pair.Key.OnDamageEvent -= pair.Value;
            hooks.Clear();
        }

        private static void Launch(Creature c, Push push)
        {
            if (c == null || c.ragdoll == null || !c.gameObject.activeInHierarchy) return;
            if (!c.isKilled) c.ragdoll.SetState(Ragdoll.State.Destabilized);
            foreach (var part in c.ragdoll.parts)
            {
                if (part == null || part.physicBody == null) continue;
                var body = part.physicBody.rigidBody;
                if (body == null || body.isKinematic) continue;
                // The part that was hit gets the full push, the rest follow at half.
                body.AddForce(push.velocity * (part == push.part ? 1f : 0.5f), ForceMode.VelocityChange);
            }
        }

        private void FreezeItem(Item item)
        {
            if (item == null || item.physicBody == null) return;

            var player = Player.local.creature;
            bool playerHolds = item.handlers != null &&
                (item.handlers.Contains(player.handLeft) || item.handlers.Contains(player.handRight));

            // Leave held (by anyone), holstered and telekinesis-grabbed items alone.
            bool npcHolds = !playerHolds && item.handlers != null && item.handlers.Count > 0;
            if (playerHolds || npcHolds || item.holder != null || item.isTelekinesisGrabbed)
            {
                if (items.TryGetValue(item, out var held)) { Thaw(held, false); items.Remove(item); }
                return;
            }

            var body = item.physicBody.rigidBody;
            if (body == null) return;
            if (!items.TryGetValue(item, out var f))
            {
                if (body.isKinematic) return; // already fixed in place by the game
                f = new Frozen();
                items.Add(item, f);
            }
            Hold(f, body);
        }

        private static void Hold(Frozen f, Rigidbody body)
        {
            if (body == null) return;
            if (!f.bodies.ContainsKey(body))
                f.bodies[body] = new BodyState { kinematic = body.isKinematic, velocity = body.velocity, angular = body.angularVelocity };
            body.isKinematic = true;
        }

        private static void Thaw(Frozen f, bool keepMomentum)
        {
            foreach (var pair in f.bodies)
            {
                var body = pair.Key;
                if (body == null) continue;
                body.isKinematic = pair.Value.kinematic;
                if (body.isKinematic) continue;
                body.velocity = keepMomentum ? pair.Value.velocity : Vector3.zero;
                body.angularVelocity = keepMomentum ? pair.Value.angular : Vector3.zero;
                body.WakeUp(); // a sleeping body would hang in mid-air
            }
            f.bodies.Clear();
        }

        private static void RestoreAnimators(Frozen f)
        {
            foreach (var a in f.animators) if (a.Key != null) a.Key.speed = a.Value;
        }

        private void Resume()
        {
            stopped = false;

            foreach (var pair in creatures)
            {
                var c = pair.Key;
                if (c == null) continue;
                try
                {
                    RestoreAnimators(pair.Value);
                    bool alive = !c.isKilled && c.gameObject.activeInHierarchy;
                    Thaw(pair.Value, false);
                    if (alive && pair.Value.brainStopped && c.brain != null && c.data != null) c.brain.Load(c.data.brainId);
                }
                catch (Exception e) { Debug.LogException(e); }
            }

            foreach (var f in items.Values)
                try { Thaw(f, true); } catch (Exception e) { Debug.LogException(e); }

            pending.AddRange(pushes);
            pushes.Clear();
            Unhook();
            creatures.Clear();
            items.Clear();
            Debug.Log("[ZaWarudo] time resumed");
        }
    }
}
