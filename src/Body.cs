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
        }

        // Speeds in m/s. The game sinks a blade in from 3 m/s, so that alone does not mean a deep cut.
        private const float DeepSlash = 5f, DeepNeckSlash = 3f;
        private const float OozeSeconds = 20f, ShallowFlow = 4f, DeepFlow = 10f;
        private const float SpurtFlow = 1100f, SpurtSpeed = 3.2f;
        private const float SameWound = 0.05f, SameSwing = 0.5f; // metres, seconds
        private const int MaxWounds = 8;
        private const RagdollPart.Type ArteryParts = RagdollPart.Type.Neck | RagdollPart.Type.LeftArm | RagdollPart.Type.RightArm
            | RagdollPart.Type.LeftLeg | RagdollPart.Type.RightLeg;

        public readonly Creature creature;
        private readonly Heart heart = new Heart();
        private readonly List<Wound> wounds = new List<Wound>();

        public Body(Creature creature)
        {
            this.creature = creature;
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

        public void Update()
        {
            wounds.RemoveAll(w => w.part == null || w.part.isSliced || (w.artery ? heart.Stopped : w.age > OozeSeconds));
            int arteries = 0;
            foreach (Wound w in wounds) if (w.artery) arteries++;
            float push = heart.Tick(Time.deltaTime, arteries, creature.isKilled);
            foreach (Wound w in wounds)
            {
                w.age += Time.deltaTime;
                Vector3 direction = w.part.transform.TransformDirection(w.direction);
                Vector3 position = w.part.transform.TransformPoint(w.position) + direction * 0.01f;
                if (w.artery) Drops.Emit(position, direction, SpurtFlow * push, SpurtSpeed * push, 0.08f);
                else Drops.Emit(position, direction, w.flow * (1f - w.age / OozeSeconds), 0.15f, 0.5f);
            }
        }
    }
}
