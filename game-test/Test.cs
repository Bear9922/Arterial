using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq;
using ThunderRoad; using UnityEngine;
// A throwaway mod that cuts enemies in the arena and takes pictures of the blood. Started by run.sh.
public class ArterialGameTest : ThunderScript
{
    static readonly string dir = Environment.GetEnvironmentVariable("ARTEST_OUT"); static bool begun;
    static void Log(string s) => Debug.Log("[ARTEST] " + s);
    public override void ScriptEnable() { if (dir == null || begun) return; begun = true; GameManager.local.StartCoroutine(Guard()); }
    static IEnumerator Guard()
    {
        GameManager.local.StartCoroutine(Hush());
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        while (stack.Count > 0)
        {
            object now;
            try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } now = stack.Peek().Current; }
            catch (Exception e) { Log("FAILED " + e); break; }
            if (now is IEnumerator inner && !(now is CustomYieldInstruction)) { stack.Push(inner); continue; }
            yield return now;
        }
        Log("QUIT"); yield return new WaitForSecondsRealtime(1f); Application.Quit();
    }
    static IEnumerator Hush() { float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 110f) { AudioListener.volume = 0f; yield return null; } Log("TIMEOUT"); Application.Quit(); }

    static Camera cam; static RenderTexture rt;
    static void Shot(string name, Vector3 at, Vector3 from)
    {
        if (cam == null)
        {
            cam = new GameObject("ArterialTestCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 45f; cam.nearClipPlane = 0.02f; cam.stereoTargetEye = StereoTargetEyeMask.None;
            rt = new RenderTexture(1200, 1200, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
            var lamp = cam.gameObject.AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 5f; lamp.intensity = 0.25f;
        }
        cam.transform.position = from; cam.transform.LookAt(at); cam.Render();
        RenderTexture was = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1200, 1200, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1200, 1200), 0, 0); t.Apply(); RenderTexture.active = was;
        File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), ImageConversion.EncodeToJPG(t, 92)); UnityEngine.Object.Destroy(t);
        var drops = GameObject.Find("Arterial drops"); Log($"{name} at {Time.time:0.00} s, drops in the air: {(drops != null ? drops.GetComponent<ParticleSystem>().particleCount : -1)}");
    }
    static void Facing(Creature c, out Vector3 front, out Vector3 right)
    {
        right = (c.handRight.upperArmPart.transform.position - c.handLeft.upperArmPart.transform.position).normalized;
        front = Vector3.Cross(right, (c.ragdoll.headPart.transform.position - c.ragdoll.rootPart.transform.position).normalized).normalized;
    }
    // Level direction pointing away from the body; side is 0 in front of it, 1 at its right, -1 at its left.
    static Vector3 From(Creature c, float side)
    {
        Facing(c, out var front, out var right); return Vector3.ProjectOnPlane(front * (1f - Mathf.Abs(side)) + right * side, Vector3.up).normalized;
    }
    static Vector3 Middle(RagdollPart p) => p.colliderGroup.colliders[0].bounds.center;
    static IEnumerator Spawn(Vector3 at, Action<Creature> got, bool fights = false)
    {
        var data = (CreatureData)Catalog.GetData<CreatureData>("HumanMale").Clone(); data.containerID = "TribalGladiator"; Creature c = null;
        data.SpawnAsync(at, 180f, null, false, null, x => c = x);
        while (c == null || !c.initialized) yield return null;
        yield return new WaitForSeconds(2f);
        if (!fights) { c.maxHealth = 100000f; c.currentHealth = 100000f; } if (!fights) { c.brain.Stop(); c.SetFaction(0); } got(c);
    }
    // Drives a new sword's edge (near the tip) or point into the front of a part, then pulls it out.
    static IEnumerator Hit(Creature c, RagdollPart part, Damager.Type type, float speed, int steps = 10, float side = 0f)
    {
        Item i = null; Catalog.GetData<ItemData>("SwordShortCommon").SpawnAsync(x => i = x, new Vector3(0, 30, 0), Quaternion.identity, null, false);
        while (i == null) yield return null; yield return null; i.physicBody.useGravity = false;
        Damager Find(Damager.Type t) => i.GetComponentsInChildren<Damager>().Where(x => x.type == t).OrderByDescending(x => t == Damager.Type.Slash ? x.penetrationLength : x.penetrationDepth).First();
        Damager d = Find(type); Vector3 front = From(c, side), at = Middle(part) + front * 0.28f;
        Quaternion turn = Quaternion.LookRotation(-front, type == Damager.Type.Slash ? Quaternion.AngleAxis(80f, front) * Vector3.up : Vector3.up) * Quaternion.Inverse(d.transform.rotation);
        i.transform.rotation = turn * i.transform.rotation; i.transform.position += at - d.transform.position;
        if (type == Damager.Type.Slash)
        {
            Vector3 tip = Find(Damager.Type.Pierce).transform.position, along = Vector3.ProjectOnPlane(tip - i.transform.position, front).normalized;
            i.transform.position += Vector3.ProjectOnPlane(at - tip, front) + along * 0.07f;
        }
        i.physicBody.velocity = Vector3.zero; i.physicBody.angularVelocity = Vector3.zero; Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        for (int n = 0; n < steps; n++) { i.physicBody.angularVelocity = Vector3.zero; i.physicBody.velocity = -front * speed; yield return new WaitForFixedUpdate(); }
        for (int n = 0; n < 15; n++) { i.physicBody.velocity = front * 5f; yield return new WaitForFixedUpdate(); }
        if (i != null) i.Despawn();
    }
    // A row of pictures from the side, so that the reach of the spurt shows.
    static IEnumerator Film(string name, Creature c, RagdollPart part, int frames, float gap, float dist = 1.4f, float side = 0f)
    {
        for (int k = 0; k < frames; k++)
        {
            Vector3 front = From(c, side), right = Vector3.Cross(front, Vector3.up) * (side < 0f ? -1f : 1f), mid = Middle(part) + front * 0.25f - Vector3.up * 0.1f;
            Shot(name + "_" + k.ToString("00"), mid, mid + (right + front * 0.2f).normalized * dist + Vector3.up * 0.15f); yield return new WaitForSeconds(gap);
        }
    }
    // The mod's own private numbers, by name.
    const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
    static Type Mod(string type) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Arterial." + type)).First(t => t != null);
    static object Get(object from, string field) => from.GetType().GetField(field, Any).GetValue(from);
    static object BodyOf(Creature c) => ((IEnumerable)Mod("ArterialScript").GetField("Bodies", Any).GetValue(null)).Cast<object>().FirstOrDefault(b => (Creature)Get(b, "creature") == c);
    static float Blood(Creature c) { var b = BodyOf(c); if (b == null) return -1f; var h = Get(b, "heart"); return (float)h.GetType().GetProperty("Strength").GetValue(h); }
    static void Tell(string when, Creature c) => Log($"{when}: blood {Blood(c):0.00}, health {c.currentHealth / c.maxHealth:0.00}, killed {c.isKilled}, {c.state}/{c.ragdoll.state}, hands up {c.ragdoll.ik.GetHandPositionWeight(Side.Left):0.0}, helpless {c.brain.isIncapacitated}, thinking {c.brain.instance?.updateTree}, attacking {c.brain.isAttacking}, holds {c.handLeft.grabbedHandle?.item?.itemId ?? "-"}/{c.handRight.grabbedHandle?.item?.itemId ?? "-"}, speed {string.Join(",", c.locomotion.speedModifiers.Select(m => m.forwardSpeedMultiplier.ToString("0.00")))}");
    static IEnumerator CutNeck(Creature c)
    {
        for (int n = 0; n < 8 && !(BodyOf(c) is object b && Get(b, "wounds") is IEnumerable w && w.Cast<object>().Any(x => (bool)Get(x, "artery") && ((RagdollPart)Get(x, "part")).type == RagdollPart.Type.Neck)); n++)
        { yield return Hit(c, c.ragdoll.GetPart(RagdollPart.Type.Neck), Damager.Type.Slash, 5f, 10, -0.6f); Tell("cut " + n, c); }
    }
    // An enemy who fights gets a neck cut and is left alone until dead.
    static IEnumerator Bleeding(Vector3 at)
    {
        Creature p = Player.currentCreature, c = null; p.maxHealth = p.currentHealth = 1e6f;
        yield return Spawn(at, x => c = x, true); Tell("before", c); Shot("before", Middle(c.ragdoll.headPart), Middle(c.ragdoll.headPart) + From(c, 0.4f) * 1.8f);
        yield return CutNeck(c);
        float start = Time.time;
        for (int k = 0; Time.time - start < 65f; k++)
        {
            if (c.ragdoll.state == Ragdoll.State.NoPhysic) c.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // the game's own camera looks elsewhere
            Vector3 mid = Middle(c.ragdoll.GetPart(RagdollPart.Type.Torso)); Shot("bleed_" + k.ToString("00"), mid + Vector3.up * 0.1f, mid + From(c, 0.4f) * 2.2f + Vector3.up * 0.3f); Tell($"{Time.time - start:0.0} s", c);
            if (c.isKilled && k > 0) { for (int d = 0; d < 4; d++) { yield return new WaitForSeconds(0.3f); mid = Middle(c.ragdoll.GetPart(RagdollPart.Type.Torso)); Shot("fall_" + d, mid, mid + From(c, 0.4f) * 2.2f + Vector3.up * 0.4f); } yield return new WaitForSeconds(3f); mid = Middle(c.ragdoll.GetPart(RagdollPart.Type.Torso)); Shot("dead", mid, mid + new Vector3(1f, 1.6f, 1f)); Tell("dead", c); yield break; }
            yield return new WaitForSeconds(k < 24 ? 0.5f : 2f);
        }
    }
    // The game's animations that go down on the knees, with hands held at the neck.
    static IEnumerator Knees(Vector3 at)
    {
        Creature c = null; yield return Spawn(at, x => c = x); Transform neck = c.ragdoll.GetPart(RagdollPart.Type.Neck).bone.animation, head = c.ragdoll.headPart.bone.animation; bool on = true;
        var left = new GameObject("l").transform; var right = new GameObject("r").transform;
        IEnumerator Hands() { while (on && c != null) { Vector3 up = (head.position - neck.position).normalized, r = Vector3.ProjectOnPlane(c.transform.right, up).normalized, f = Vector3.Cross(r, up); left.position = neck.position + f * 0.1f - r * 0.07f - up * 0.02f; right.position = neck.position + f * 0.1f + r * 0.07f - up * 0.05f; yield return null; } }
        GameManager.local.StartCoroutine(Hands());
        foreach (var (side, t) in new[] { (Side.Left, left), (Side.Right, right) }) { c.ragdoll.ik.SetHandAnchor(side, t); c.ragdoll.ik.SetHandState(side, true, false); c.ragdoll.ik.SetHandWeight(side, 1f, 0f); }
        foreach (string id in new[] { "Bas.Animation.Death_KneelMid", "Bas.Animation.Death_KneelForward", "Bas.Animation.Death_KneelForward2", "Bas.Animation.Death_KneelForward3", "Bas.Animation.Death_KneelBackward", "Bas.Animation.Human.CowerStart", "Bas.Animation.Idle.KneelingStart" })
        {
            AnimationClip clip = null; Catalog.LoadAssetAsync<AnimationClip>(id, x => clip = x, "test"); while (clip == null) yield return null;
            c.PlayAnimation(clip, false); float t = Time.time; string name = id.Substring(id.LastIndexOf('.') + 1); Log(name + " " + clip.length);
            for (int k = 0; k < 8; k++) { while (Time.time - t < 0.4f + k * 0.4f) yield return null; Vector3 mid = Middle(c.ragdoll.GetPart(RagdollPart.Type.Torso)); mid.y = c.transform.position.y + 0.8f; Shot($"{name}_{k}", mid, mid + From(c, 0.5f) * 2.4f + Vector3.up * 0.2f); }
            c.StopAnimation(true); yield return new WaitForSeconds(0.6f);
        }
        on = false;
    }
    // On the knees: one is killed there, one survives because blood loss damage is low. Then a new enemy, to see that nothing stays behind.
    static IEnumerator After(Vector3 at)
    {
        Player.currentCreature.maxHealth = Player.currentCreature.currentHealth = 1e6f; Creature c = null; var damage = Mod("Settings").GetField("Damage"); var duration = Mod("Settings").GetField("Duration");
        void Look(string name, Creature v) { Vector3 mid = Middle(v.ragdoll.GetPart(RagdollPart.Type.Torso)); Shot(name, mid, mid + From(v, 0.4f) * 2.2f + Vector3.up * 0.3f); Tell(name, v); }
        IEnumerator Cut() { yield return Spawn(at, x => c = x, true); yield return CutNeck(c); }
        yield return Cut(); yield return new WaitForSeconds(6.5f); Look("kill_0", c); c.Kill();
        for (int k = 1; k < 5; k++) { yield return new WaitForSeconds(0.25f); Look("kill_" + k, c); }
        c.Despawn(); yield return null; damage.SetValue(null, 0.25f); duration.SetValue(null, 0.25f);
        yield return Cut(); for (int k = 0; k < 12; k++) { yield return new WaitForSeconds(2f); Look("live_" + k.ToString("00"), c); }
        c.Despawn(); yield return null; yield return Spawn(at, x => c = x); Look("new", c);
    }
    // Is it this mod that takes enemies apart when the game turns their physics off, more than 5 metres away?
    static IEnumerator Far(Vector3 at)
    {
        Creature c = null; at += Player.local.transform.forward * 5f; yield return Spawn(at, x => c = x); yield return new WaitForSeconds(3f);
        foreach (string name in new[] { "far_culled", "far_animated" })
        {
            Vector3 mid = Middle(c.ragdoll.GetPart(RagdollPart.Type.Torso)); Shot(name, mid, mid + From(c, 0.3f) * 1.9f + Vector3.up * 0.3f); Tell(name, c);
            c.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; yield return new WaitForSeconds(1f);
        }
    }
    // The same cut arm: let alone, pressed by the player's hand, and with the strength slider at its ends.
    static IEnumerator Pressing(Vector3 at)
    {
        Creature c = null; var strength = Mod("Settings").GetField("Strength"); Mod("Settings").GetField("Damage").SetValue(null, 0f); RagdollHand hand = Player.currentCreature.handRight; Transform grip = hand.grip; Vector3 home = grip.localPosition;
        foreach (var (name, press, amount) in new[] { ("open", false, 1f), ("pressed", true, 1f), ("weak", false, 0.25f), ("strong", false, 2f) })
        {
            strength.SetValue(null, amount); yield return Spawn(at, x => c = x); yield return Hit(c, c.handRight.upperArmPart, Damager.Type.Slash, 7f);
            object body = BodyOf(c), wound = body == null ? null : ((IEnumerable)Get(body, "wounds")).Cast<object>().FirstOrDefault(x => (bool)Get(x, "artery")); if (wound == null) { Log(name + ": no artery hit"); c.Despawn(); yield return null; continue; }
            float t = Time.time, blood = Blood(c), shot = 0f; int k = 0;
            while (Time.time - t < 3f)
            {
                var part = (RagdollPart)Get(wound, "part");
                if (press) { grip.position = part.transform.TransformPoint((Vector3)Get(wound, "position")); hand.playerHand.controlHand.gripPressed = true; }
                if (Time.time - t > shot) { shot += 0.12f; if (k < 8) { Vector3 front = From(c, 0f), mid = Middle(part) + front * 0.25f - Vector3.up * 0.1f; Shot(name + "_" + k++.ToString("00"), mid, mid + (Vector3.Cross(front, Vector3.up) + front * 0.2f).normalized * 1.4f + Vector3.up * 0.15f); } }
                yield return null;
            }
            Log($"{name}: blood {blood:0.00} to {Blood(c):0.00} in 3 s, open {Get(wound, "open")}"); grip.localPosition = home; hand.playerHand.controlHand.gripPressed = false; c.Despawn(); yield return null;
        }
    }
    // The same spurt with drops of different sizes and stretch.
    static IEnumerator Looks(Vector3 at)
    {
        AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Arterial.Drops")).First(t => t != null).GetMethod("Emit").Invoke(null, new object[] { Vector3.zero, Vector3.up, 0f, 0f, 0f });
        GameObject drops = null; while ((drops = GameObject.Find("Arterial drops")) == null) yield return null;
        var ps = drops.GetComponent<ParticleSystem>(); var look = drops.GetComponent<ParticleSystemRenderer>(); int n = 0; at += Vector3.up * 1.4f;
        foreach (var (min, max, stretch, length, rate) in new[] { (0.008f, 0.022f, 0.035f, 1.2f, 220f), (0.006f, 0.014f, 0.035f, 1f, 500f), (0.01f, 0.025f, 0.035f, 1f, 400f), (0.015f, 0.035f, 0.02f, 1f, 300f), (0.006f, 0.014f, 0.01f, 1f, 700f), (0.01f, 0.02f, 0.01f, 1f, 500f), (0.004f, 0.02f, 0.02f, 1f, 700f), (0.02f, 0.05f, 0.01f, 1f, 220f) })
        {
            look.velocityScale = stretch; look.lengthScale = length; ps.Clear(); float t = 0f;
            while (t < 0.2f)
            {
                float push = Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 0.2f));
                for (int i = Mathf.FloorToInt(rate * push * Time.deltaTime + UnityEngine.Random.value); i > 0; i--)
                {
                    Vector3 v = (Vector3.right + Vector3.up * 0.3f + UnityEngine.Random.insideUnitSphere * 0.08f) * 3.2f * push * UnityEngine.Random.Range(0.8f, 1f);
                    ps.Emit(new ParticleSystem.EmitParams { position = at + v * (UnityEngine.Random.value * Time.deltaTime), velocity = v, startSize = UnityEngine.Random.Range(min, max), startLifetime = 2f }, 1);
                }
                yield return null; t += Time.deltaTime;
            }
            Shot("look_" + n++, at + Vector3.right * 0.3f, at + new Vector3(0.3f, 0.1f, -1.2f)); yield return new WaitForSeconds(0.1f); Shot("look_" + n++, at + Vector3.right * 0.3f, at + new Vector3(0.3f, 0.1f, -1.2f));
        }
    }
    static IEnumerator Run()
    {
        while (Level.current == null || Level.current.data == null || Level.current.data.id != "Arena" || !Level.current.loaded) yield return null;
        yield return new WaitForSeconds(4f);
        Vector3 at = Player.local.transform.position + Player.local.transform.forward * 2.5f; Creature c = null;
        foreach (var r in Player.currentCreature.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        RagdollPart Part(RagdollPart.Type t) => c.ragdoll.GetPart(t);
        if (Environment.GetEnvironmentVariable("ARTEST_SCENE") == "look") { yield return Looks(at); yield break; }
        if (Environment.GetEnvironmentVariable("ARTEST_SCENE") == "bleed") { yield return Bleeding(at); yield break; }
        if (Environment.GetEnvironmentVariable("ARTEST_SCENE") == "after") { yield return After(at); yield break; }
        if (Environment.GetEnvironmentVariable("ARTEST_SCENE") == "knees") { yield return Knees(at); yield break; }
        if (Environment.GetEnvironmentVariable("ARTEST_SCENE") == "press") { yield return Pressing(at); yield break; }
        if (Environment.GetEnvironmentVariable("ARTEST_SCENE") == "neck")
        {
            yield return Spawn(at, x => c = x); yield return Hit(c, Part(RagdollPart.Type.Neck), Damager.Type.Slash, 5f, 10, -0.6f);
            yield return Film("neck", c, Part(RagdollPart.Type.Neck), 12, 0.07f, 1.4f, -0.6f); yield return new WaitForSeconds(14f);
            yield return Film("later", c, Part(RagdollPart.Type.Neck), 14, 0.1f, 1.4f, -0.6f); c.Kill(); yield return new WaitForSeconds(1.2f);
            yield return Film("killed", c, Part(RagdollPart.Type.Neck), 8, 0.12f, 1.4f, -0.6f); yield return new WaitForSeconds(4f);
            Vector3 floor = c.ragdoll.headPart.transform.position; Shot("floor", floor, floor + new Vector3(0.9f, 1.5f, -0.9f)); yield break;
        }
        yield return Spawn(at, x => c = x); yield return Hit(c, c.handLeft.upperArmPart, Damager.Type.Slash, 4f, 9, -1f); yield return new WaitForSeconds(1.5f);
        yield return Film("shallow", c, c.handLeft.upperArmPart, 6, 0.3f, 0.8f, -1f); c.Despawn(); yield return null;
        yield return Spawn(at, x => c = x); yield return Hit(c, c.handRight.upperArmPart, Damager.Type.Slash, 7f);
        yield return Film("arm", c, c.handRight.upperArmPart, 8, 0.08f); c.Despawn(); yield return null;
        yield return Spawn(at, x => c = x); yield return Hit(c, Part(RagdollPart.Type.LeftLeg), Damager.Type.Pierce, 9f, 16); yield return new WaitForSeconds(0.8f);
        yield return Film("leg", c, Part(RagdollPart.Type.LeftLeg), 8, 0.08f); c.Despawn(); yield return null;
        yield return Spawn(at, x => c = x); RagdollPart cut = c.handRight.lowerArmPart; Log($"slice {cut.name}: allowed {cut.sliceAllowed}, blocked {(bool)cut.sliceBlocked}, result {c.ragdoll.TrySlice(cut)}"); yield return new WaitForSeconds(0.3f);
        yield return Film("stump", c, c.handRight.upperArmPart, 8, 0.08f);
    }
}
