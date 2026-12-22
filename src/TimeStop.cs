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

        public override void ScriptEnable()
        {
            base.ScriptEnable();
            EventManager.onLevelUnload += OnLevelUnload;
            Debug.Log("[ZaWarudo] loaded");
        }

        public override void ScriptDisable()
        {
            EventManager.onLevelUnload -= OnLevelUnload;
            Resume();
            base.ScriptDisable();
        }

        private void OnLevelUnload(LevelData levelData, LevelData.Mode mode, EventTime eventTime)
        {
            stopped = false;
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
            if (combo && !comboHeld)
            {
                if (stopped) Resume();
                else { stopped = true; Debug.Log("[ZaWarudo] time stopped"); }
                right.HapticShort(1f);
                left.HapticShort(1f);
            }
            comboHeld = combo;
        }

        // Runs every physics step, so new spawns and newly thrown objects freeze too.
        public override void ScriptFixedUpdate()
        {
            base.ScriptFixedUpdate();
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

            if (!creatures.TryGetValue(c, out var f))
            {
                f = new Frozen();
                creatures.Add(c, f);
                if (!c.isKilled && c.brain != null && c.brain.instance != null && c.brain.instance.isActive)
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
            if (c.ragdoll.isGrabbed || c.ragdoll.isTkGrabbed) { Thaw(f); return; }

            if (c.locomotion != null && c.locomotion.physicBody != null) Hold(f, c.locomotion.physicBody.rigidBody);
            foreach (var part in c.ragdoll.parts)
                if (part != null && part.physicBody != null) Hold(f, part.physicBody.rigidBody);
        }

        private void FreezeItem(Item item)
        {
            if (item == null || item.physicBody == null) return;

            var player = Player.local.creature;
            bool playerHolds = item.handlers != null &&
                (item.handlers.Contains(player.handLeft) || item.handlers.Contains(player.handRight));

            // Leave held, holstered and telekinesis-grabbed items alone.
            if (playerHolds || item.holder != null || item.isTelekinesisGrabbed)
            {
                if (items.TryGetValue(item, out var held)) { Thaw(held); items.Remove(item); }
                return;
            }

            if (!items.TryGetValue(item, out var f)) { f = new Frozen(); items.Add(item, f); }
            Hold(f, item.physicBody.rigidBody);
        }

        private static void Hold(Frozen f, Rigidbody body)
        {
            if (body == null) return;
            if (!f.bodies.ContainsKey(body))
                f.bodies[body] = new BodyState { kinematic = body.isKinematic, velocity = body.velocity, angular = body.angularVelocity };
            body.isKinematic = true;
        }

        private static void Thaw(Frozen f)
        {
            foreach (var pair in f.bodies)
            {
                var body = pair.Key;
                if (body == null) continue;
                body.isKinematic = pair.Value.kinematic;
                if (body.isKinematic) continue;
                body.velocity = pair.Value.velocity;
                body.angularVelocity = pair.Value.angular;
            }
            f.bodies.Clear();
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
                    foreach (var a in pair.Value.animators) if (a.Key != null) a.Key.speed = a.Value;
                    Thaw(pair.Value);
                    if (c.isKilled)
                    {
                        // Killed during the stop: let the body fall.
                        foreach (var part in c.ragdoll.parts)
                            if (part != null && part.physicBody != null && part.physicBody.rigidBody != null)
                                part.physicBody.rigidBody.isKinematic = false;
                    }
                    else if (pair.Value.brainStopped && c.brain != null && c.data != null) c.brain.Load(c.data.brainId);
                }
                catch (Exception e) { Debug.LogException(e); }
            }

            foreach (var f in items.Values)
                try { Thaw(f); } catch (Exception e) { Debug.LogException(e); }

            creatures.Clear();
            items.Clear();
            Debug.Log("[ZaWarudo] time resumed");
        }
    }
}
