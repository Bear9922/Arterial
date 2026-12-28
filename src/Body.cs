using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace Arterial
{
    /// <summary>One victim: a heart and the wounds that bleed from it.</summary>
    internal class Body
    {
        private class Wound
        {
            public RagdollPart part;
            public Vector3 position, direction; // in the part's own space
            public bool artery;
            public float flow; // drops per second when oozing
            public float age;
            public float open = 1f; // less while a hand presses on it
        }

        // Speeds in m/s. The game sinks a blade in from 3 m/s, so that alone does not mean a deep cut.
        private const float DeepSlash = 5f, DeepNeckSlash = 3f;
        private const float OozeSeconds = 20f, ShallowFlow = 4f, DeepFlow = 10f;
        private const float SpurtFlow = 1100f, SpurtSpeed = 3.2f;
        private const float SameWound = 0.05f, SameSwing = 0.5f; // metres, seconds
        private const int MaxWounds = 8;
        private const float HandReach = 0.15f; // metres from the player's palm to a wound it can press shut
        private const float PlayerPress = 0.25f, OwnPress = 0.6f; // share of the blood that still gets past the hands
        private const RagdollPart.Type ArteryParts = RagdollPart.Type.Neck | RagdollPart.Type.LeftArm | RagdollPart.Type.RightArm
            | RagdollPart.Type.LeftLeg | RagdollPart.Type.RightLeg;

        public readonly Creature creature;
        private readonly Heart heart = new Heart();
        private readonly List<Wound> wounds = new List<Wound>();
        private readonly Weakness weakness;

        public Body(Creature creature)
        {
            this.creature = creature;
            weakness = new Weakness(creature);
            if (creature.isKilled) heart.Stop();
        }

        public void Hit(CollisionInstance hit)
        {
            DamageStruct damage = hit.damageStruct;
            RagdollPart part = damage.hitRagdollPart;
            bool stab = damage.damageType == DamageType.Pierce;
            if (part == null || part.isSliced || damage.sliceDone || !damage.active || damage.damage <= 0f || !stab && damage.damageType != DamageType.Slash) return;
            string material = hit.targetMaterial != null ? hit.targetMaterial.id : "";
            if (damage.penetration == DamageStruct.Penetration.None && material != "Flesh" && material != "Fabric") return; // stopped by armour
            Imbue imbue = hit.sourceColliderGroup != null ? hit.sourceColliderGroup.imbue : null;
            if (imbue != null && imbue.energy > 0f && imbue.spellCastBase != null && imbue.spellCastBase.id == "Fire") return; // sealed by the heat, as in the game

            float speed = hit.impactVelocity.magnitude;
            // A stab reports a second hit when it gets deep.
            bool deep = stab ? damage.penetrationDeepReached : speed >= (part.type == RagdollPart.Type.Neck ? DeepNeckSlash : DeepSlash);
            bool artery = deep && (part.type & ArteryParts) != 0;
            // By then the body has moved on, so ask where the blade went in.
            Vector3 entry = damage.penetrationJoint ? hit.GetPiercedObjectWorldAnchor() : hit.contactPoint;
            if (artery && !stab && part.type == RagdollPart.Type.Neck) weakness.NeckCut();
            Add(part, entry, hit.contactNormal, artery, deep ? DeepFlow : ShallowFlow);
            Debug.Log($"[Arterial] {(artery ? "artery" : deep ? "deep" : "shallow")}: {damage.damageType} on {part.type}, {speed:0.0} m/s");
        }

        /// <summary>A part has come off: the stump it leaves is an open artery.</summary>
        public void Sliced(RagdollPart part)
        {
            RagdollPart stump = part.parentPart;
            if (stump == null || stump.isSliced) return;
            part.GetSlicePositionAndDirection(out Vector3 position, out Vector3 direction);
            Add(stump, position, direction, true, DeepFlow);
            Debug.Log($"[Arterial] artery: {part.type} cut off");
        }

        private void Add(RagdollPart part, Vector3 position, Vector3 direction, bool artery, float flow)
        {
            Vector3 local = part.transform.InverseTransformPoint(position);
            // One swing makes about ten hits along the skin, but a limb has one artery: it spurts from the newest cut.
            Wound open = artery ? wounds.Find(w => w.artery && w.part.type == part.type) : null;
            if (open != null)
            {
                artery = open.age > SameSwing;
                open.artery = !artery;
            }
            Wound wound = wounds.Find(w => w.part == part && (w.position - local).sqrMagnitude < SameWound * SameWound);
            if (wound == null)
            {
                if (wounds.Count >= MaxWounds) wounds.RemoveAt(Mathf.Max(0, wounds.FindIndex(w => !w.artery)));
                wound = new Wound { part = part, position = local, direction = part.transform.InverseTransformDirection(direction.normalized) };
                wounds.Add(wound);
            }
            wound.artery |= artery;
            wound.flow = Mathf.Max(wound.flow, flow);
            wound.age = 0f;
        }

        /// <summary>Undoes what the blood loss did to the victim, for when they die, vanish or the mod is turned off.</summary>
        public void Release(bool dying = false) => weakness.Release(dying);

        /// <summary>See <see cref="Weakness.Spare"/>.</summary>
        public void Spare(CollisionInstance hit) => weakness.Spare(hit);

        public void Update()
        {
            wounds.RemoveAll(w => w.part == null || w.part.isSliced || (w.artery ? heart.Stopped : w.age > OozeSeconds * Settings.Duration));
            float arteries = 0f;
            bool neckOpen = false;
            foreach (Wound w in wounds)
            {
                bool neck = w.part.type == RagdollPart.Type.Neck;
                w.open = Pressed(w.part.transform.TransformPoint(w.position)) ? PlayerPress : neck && weakness.Clutching ? OwnPress : 1f;
                if (!w.artery) continue;
                arteries += w.open;
                neckOpen |= neck;
            }
            float push = heart.Tick(Time.deltaTime, arteries, creature.isKilled, Settings.Duration);
            float reach = Mathf.Sqrt(Settings.Strength); // twice the speed would throw four times as far
            foreach (Wound w in wounds)
            {
                w.age += Time.deltaTime;
                Vector3 direction = w.part.transform.TransformDirection(w.direction);
                Vector3 position = w.part.transform.TransformPoint(w.position) + direction * 0.01f;
                if (w.artery) Drops.Emit(position, direction, SpurtFlow * push * w.open * Settings.Strength, SpurtSpeed * push * w.open * reach, 0.08f);
                else Drops.Emit(position, direction, w.flow * w.open * (1f - w.age / (OozeSeconds * Settings.Duration)), 0.15f, 0.5f);
            }
            weakness.Update(heart.Strength, neckOpen); // last, because it can kill, and that can add wounds
        }

        // A player's hand on the wound: holding that spot of the body, or an empty hand squeezed on it.
        private static bool Pressed(Vector3 wound)
        {
            Creature player = Player.currentCreature;
            return player != null && (Presses(player.handLeft, wound) || Presses(player.handRight, wound));
        }

        private static bool Presses(RagdollHand hand, Vector3 wound)
        {
            if (hand == null || hand.playerHand == null || (hand.grip.position - wound).sqrMagnitude > HandReach * HandReach) return false;
            return hand.grabbedHandle != null ? hand.grabbedHandle is HandleRagdoll : hand.playerHand.controlHand.gripPressed;
        }
    }
}
