// Compile-time declarations only. Never ship the DLL built from this: the game supplies the real ThunderRoad.dll.
using System.Collections.Generic;
using UnityEngine;

namespace ThunderRoad
{
    public enum Side { Right = 0, Left = 1 }
    public enum EventTime { OnStart = 0, OnEnd = 1 }
    public class ThunderBehaviour : MonoBehaviour { }
    public abstract class ThunderEntity : ThunderBehaviour { }
    public class CatalogData { public string id; }
    public class EntityData : CatalogData { }
    public class CreatureData : EntityData { public string brainId; }
    public class LevelData : CatalogData { public enum Mode { } }
    public class Interactable : ThunderBehaviour { }
    public class Holder : Interactable { }
    public class PhysicBody { public Rigidbody rigidBody; }
    public class RagdollPart : ThunderBehaviour { public PhysicBody physicBody; }
    public class RagdollHand : RagdollPart { }
    public class Ragdoll : ThunderBehaviour
    {
        public enum State { Inert = 0, Destabilized = 1, Frozen = 2, Standing = 3, Kinematic = 4, NoPhysic = 5, Disabled = 6 }
        public bool isGrabbed, isTkGrabbed;
        public List<RagdollPart> parts;
        public void SetState(State newState) { }
    }
    public struct DamageStruct { public RagdollPart hitRagdollPart; }
    public class CollisionInstance { public Vector3 impactVelocity; public Vector3 contactPoint; public DamageStruct damageStruct; }
    public class Locomotion : ThunderBehaviour { public PhysicBody physicBody; }
    public class BrainData : CatalogData { public bool isActive; }
    public class Brain : ThunderBehaviour
    {
        public BrainData instance;
        public void Load(string brainId) { }
        public void Stop() { }
    }
    public class Item : ThunderEntity
    {
        public static List<Item> allActive;
        public PhysicBody physicBody;
        public List<RagdollHand> handlers;
        public Holder holder;
        public bool isTelekinesisGrabbed;
    }
    public class Creature : ThunderEntity
    {
        public static List<Creature> allActive;
        public Ragdoll ragdoll;
        public Brain brain;
        public Locomotion locomotion;
        public RagdollHand handLeft;
        public RagdollHand handRight;
        public CreatureData data;
        public bool isPlayer, isKilled, loaded;
        public delegate void DamageEvent(CollisionInstance collisionInstance, EventTime eventTime);
        public event DamageEvent OnDamageEvent;
    }
    public class Player : ThunderBehaviour { public static Player local; public Creature creature; }
    public class PlayerControl : ThunderBehaviour
    {
        public class Hand { public bool alternateUsePressed; public void HapticShort(float intensity, bool oneFrameCooldown = false) { } }
        public static Hand GetHand(Side side) => null;
    }
    public class EventManager : MonoBehaviour
    {
        public delegate void LevelLoadEvent(LevelData levelData, LevelData.Mode mode, EventTime eventTime);
        public static event LevelLoadEvent onLevelUnload;
    }
    public abstract class ThunderScript
    {
        public virtual void ScriptEnable() { }
        public virtual void ScriptDisable() { }
        public virtual void ScriptFixedUpdate() { }
        public virtual void ScriptUpdate() { }
    }
}
