using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace Arterial
{
    /// <summary>All flying blood: one particle system made from the drops of the game's own bleeding effect.</summary>
    public class Drops : MonoBehaviour
    {
        private const string Prefab = "Bas.Particle.Bleeding.Flesh";
        private const float StainDelay = 0.1f, MaxFloorAngle = 45f;

        private static bool requested;
        private static ParticleSystem system;

        private readonly List<ParticleCollisionEvent> landed = new List<ParticleCollisionEvent>();
        private EffectData stain;
        private float nextStain;

        /// <summary>Lets out this many drops per second for the current frame.</summary>
        public static void Emit(Vector3 position, Vector3 direction, float perSecond, float speed, float spread)
        {
            if (!requested)
            {
                requested = true;
                Catalog.LoadAssetAsync<GameObject>(Prefab, Create, "Arterial");
            }
            if (system == null) return;
            int count = Mathf.FloorToInt(perSecond * Time.deltaTime + Random.value);
            for (int i = 0; i < count; i++)
            {
                Vector3 velocity = (direction + Random.insideUnitSphere * spread) * (speed * Random.Range(0.8f, 1f));
                system.Emit(new ParticleSystem.EmitParams
                {
                    // Spread along the path of this frame, or the stream shows as clumps.
                    position = position + velocity * (Random.value * Time.deltaTime),
                    velocity = velocity,
                    startSize = Random.Range(0.003f, 0.009f),
                    startLifetime = 2f
                }, 1);
            }
        }

        private static void Create(GameObject prefab)
        {
            Transform drop = prefab != null ? prefab.transform.Find("Drop") : null;
            if (drop == null)
            {
                Debug.LogError($"[Arterial] The game's '{Prefab}' effect has no 'Drop' part, so there is no blood to show.");
                return;
            }
            GameObject copy = Instantiate(drop.gameObject);
            copy.name = "Arterial drops";
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.transform.localScale = Vector3.one;
            DontDestroyOnLoad(copy);
            Destroy(copy.GetComponent<EffectParticleChild>());

            var particles = copy.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1f;
            main.maxParticles = 3000;
            main.startColor = new Color(0.55f, 0f, 0f);
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = false;
            ParticleSystem.CollisionModule collision = particles.collision;
            collision.collidesWith = 1; // only the level: on bodies, drops would die on the wound they came from
            collision.quality = ParticleSystemCollisionQuality.Low;
            collision.sendCollisionMessages = true;
            var look = copy.GetComponent<ParticleSystemRenderer>();
            // The game's splash pictures are thin webs that vanish at this size, so its blood material gets a solid drop.
            look.sharedMaterial = new Material(look.sharedMaterial);
            look.sharedMaterial.SetTexture("_Texture", Drop());
            look.sharedMaterial.SetTexture("_Normal", null);
            look.sharedMaterial.SetFloat("_Smoothness", 0.2f); // flat drops at the game's 0.87 flash white in the light
            look.sharedMaterial.SetColor("_SpecularColor", Color.black);
            ParticleSystem.TextureSheetAnimationModule sheet = particles.textureSheetAnimation;
            sheet.enabled = false;
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.012f;
            look.lengthScale = 1f;

            copy.AddComponent<Drops>();
            particles.Play();
            system = particles;
            Debug.Log("[Arterial] Blood drops ready.");
        }

        private static Texture2D Drop()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Arterial drop" };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fromMiddle = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude / (size / 2f);
                float solid = Mathf.Clamp01((1f - fromMiddle) * 4f);
                texture.SetPixel(x, y, new Color(solid, solid, solid, solid));
            }
            texture.Apply(true, true);
            return texture;
        }

        private void OnParticleCollision(GameObject other)
        {
            if (Time.time < nextStain) return;
            int count = system.GetCollisionEvents(other, landed);
            for (int i = 0; i < count; i++)
            {
                Vector3 normal = landed[i].normal;
                if (Vector3.Angle(normal, Vector3.up) > MaxFloorAngle) continue;
                stain = stain ?? Catalog.GetData<EffectData>("DropBlood");
                if (stain == null) return;
                nextStain = Time.time + StainDelay;
                EffectInstance effect = stain.Spawn(landed[i].intersection, Quaternion.AngleAxis(Random.Range(0f, 360f), normal) * Quaternion.LookRotation(normal), null, null, true, null, false, 1f, 1f);
                effect.SetIntensity(Random.value);
                effect.Play();
                return;
            }
        }
    }
}
