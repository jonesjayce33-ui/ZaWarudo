// Gives the player the ZA WARUDO wheel spell and toggles time when it is cast.
// Newer game members are looked up by name at run time, so a wrong name only disables
// the wheel spell and leaves the two-button control working.
using System;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace ZaWarudo
{
    public class SpellWheelScript : ThunderScript
    {
        private const string SpellId = "ZaWarudo"; // must match Spell_ZaWarudo.json

        private Creature owner;
        private float grantAt;
        private bool wasCasting, failed;

        public override void ScriptUpdate()
        {
            base.ScriptUpdate();
            if (failed) return;
            var player = Player.local != null ? Player.local.creature : null;
            if (player == null || !player.loaded) { wasCasting = false; return; }

            try
            {
                // Wait for the game to finish loading the character's own skills.
                if (player != owner) { owner = player; grantAt = Time.time + 3f; }
                if (grantAt > 0f && Time.time >= grantAt) { grantAt = 0f; Grant(player); }

                bool casting = IsCasting(player.handLeft) || IsCasting(player.handRight);
                if (casting && !wasCasting && TimeStopScript.Instance != null) TimeStopScript.Instance.Toggle();
                wasCasting = casting;
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogError("[ZaWarudo] spell wheel disabled: " + e);
            }
        }

        private static void Grant(Creature player)
        {
            var has = typeof(Creature).GetMethod("HasSkill", new[] { typeof(string) });
            if (has != null && has.Invoke(player, new object[] { SpellId }) is bool owned && owned) return;

            var add = typeof(Creature).GetMethod("TryAddSkill", new[] { typeof(string) });
            if (add == null) { Debug.LogError("[ZaWarudo] TryAddSkill not found in this game version"); return; }
            Debug.Log("[ZaWarudo] TryAddSkill returned " + add.Invoke(player, new object[] { SpellId }));
        }

        private static bool IsCasting(RagdollHand hand)
        {
            if (hand == null) return false;
            var caster = Read(hand, "caster");
            if (!(Read(caster, "isFiring") is bool firing) || !firing) return false;
            return Read(Read(caster, "spellInstance"), "id") as string == SpellId;
        }

        // Reads a field or property by name.
        private static object Read(object target, string name)
        {
            if (target == null) return null;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, flags);
                if (field != null) return field.GetValue(target);
                var property = type.GetProperty(name, flags);
                if (property != null) return property.GetValue(target);
            }
            return null;
        }
    }
}
