using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 4 - lightweight procedural animator for the rigged NPC-pack characters.
/// The FBX files carry a 19-bone humanoid armature and skin weights (built by Blender npc_rig_build.py);
/// this component bends the bones directly at runtime (Idle / Walk / Talk + short gestures) so no
/// AnimatorController or extra clips are needed and every NPC stays cheap on low-end phones.
/// Character faces +Z (same as the player).
/// </summary>
public class NpcRigAnimator : MonoBehaviour
{
    static readonly string[] BoneNames =
    {
        "Hips", "Spine", "Chest", "Neck", "Head",
        "Shoulder_L", "UpperArm_L", "Forearm_L", "Hand_L",
        "Shoulder_R", "UpperArm_R", "Forearm_R", "Hand_R",
        "Thigh_L", "Shin_L", "Foot_L",
        "Thigh_R", "Shin_R", "Foot_R",
    };

    class BoneRef
    {
        public string name;
        public Transform t;
        public Quaternion restLocal;
        public Quaternion restRoot;
        public Quaternion invRestRoot;
    }

    readonly List<BoneRef> bones = new List<BoneRef>();
    readonly Dictionary<string, BoneRef> map = new Dictionary<string, BoneRef>();

    public int BoneCount { get { return bones.Count; } }
    public bool RigReady { get; private set; }
    public float CurrentSpeed { get; private set; }
    public float WalkBlend { get; private set; }
    public float TalkBlend { get; private set; }
    public bool IsTalking { get { return talkHold > 0f || talkPinned; } }
    public float WalkPhase { get; private set; }
    public string MissingSummary { get; private set; }

    float idleTime;
    float talkTime;
    float walkPhase;
    float sampleOffset;
    float motionSpeed;
    float talkHold;
    bool talkPinned;
    float talkBlend;
    bool cached;

    void Awake()
    {
        CacheRig();
    }

    void Start()
    {
        CacheRig();
    }

    public void CacheRig()
    {
        if (cached) return;
        cached = true;
        sampleOffset = (Mathf.Abs(gameObject.name.GetHashCode()) % 100) * 0.13f;
        idleTime = sampleOffset;
        walkPhase = sampleOffset;

        // gather all transforms below this wrapper (the FBX model instance is a child)
        var all = new List<Transform>();
        Collect(transform, all);
        var byName = new Dictionary<string, Transform>();
        for (int i = 0; i < all.Count; i++)
        {
            if (!byName.ContainsKey(all[i].name)) byName[all[i].name] = all[i];
        }

        Quaternion invRoot = Quaternion.Inverse(transform.rotation);
        var missing = new List<string>();
        for (int i = 0; i < BoneNames.Length; i++)
        {
            Transform t;
            if (!byName.TryGetValue(BoneNames[i], out t)) { missing.Add(BoneNames[i]); continue; }
            var b = new BoneRef();
            b.name = BoneNames[i];
            b.t = t;
            b.restLocal = t.localRotation;
            b.restRoot = invRoot * t.rotation;   // rest orientation relative to the character root
            b.invRestRoot = Quaternion.Inverse(b.restRoot);
            bones.Add(b);
            map[b.name] = b;
        }
        RigReady = bones.Count >= 15;
        MissingSummary = string.Join(",", missing.ToArray());
        if (!RigReady) Debug.LogWarning("NPC_RIG_WARN " + name + " bones=" + bones.Count + " missing=" + MissingSummary);
    }

    static void Collect(Transform t, List<Transform> outList)
    {
        for (int i = 0; i < t.childCount; i++)
        {
            var c = t.GetChild(i);
            outList.Add(c);
            Collect(c, outList);
        }
    }

    /// <summary>Ground speed (m/s) of the character this frame. 0 = idle.</summary>
    public void SetMotion(float speed) { motionSpeed = Mathf.Max(0f, speed); }

    public void SetTalking(bool on)
    {
        talkPinned = on;
        if (on) talkTime = 0f;
    }

    /// <summary>Talk/gesture for a fixed number of seconds (e.g. cashier printing a bill).</summary>
    public void PlayGesture(float seconds) { talkHold = Mathf.Max(talkHold, seconds); talkTime = 0f; }

    void LateUpdate()
    {
        if (!RigReady) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) dt = Mathf.Min(0.033f, Time.unscaledDeltaTime);
        if (dt > 0.1f) dt = 0.1f;   // keep animations stable even if a frame hitches
        idleTime += dt;
        if (talkHold > 0f) { talkHold -= dt; if (talkHold < 0f) talkHold = 0f; }

        CurrentSpeed = motionSpeed;
        bool moving = motionSpeed > 0.08f && !IsTalking;
        WalkBlend = Mathf.MoveTowards(WalkBlend, moving ? 1f : 0f, dt * 7.5f);
        talkBlend = Mathf.MoveTowards(talkBlend, IsTalking ? 1f : 0f, dt * 6f);
        TalkBlend = talkBlend;
        if (moving)
        {
            float rate = 5.0f * Mathf.Max(0.6f, motionSpeed);
            walkPhase += dt * rate;
            if (walkPhase > Mathf.PI * 200f) walkPhase -= Mathf.PI * 200f;
        }
        WalkPhase = walkPhase;
        ApplyPose();
        motionSpeed = 0f;   // callers must feed speed every frame while moving
    }

    // ------------------------------------------------------------ pose math
    // Quaternion.AngleAxis takes DEGREES (not radians) - passing deg * Deg2Rad made every pose ~57x too small (T-pose)
    static Quaternion Rx(float deg) { return Quaternion.AngleAxis(deg, Vector3.right); }
    static Quaternion Ry(float deg) { return Quaternion.AngleAxis(deg, Vector3.up); }
    static Quaternion Rz(float deg) { return Quaternion.AngleAxis(deg, Vector3.forward); }

    void SetBone(string name, Quaternion rootSpaceRot)
    {
        BoneRef b;
        if (!map.TryGetValue(name, out b)) return;
        b.t.localRotation = b.restLocal * (b.invRestRoot * rootSpaceRot * b.restRoot);
    }

    void ApplyPose()
    {
        float w = WalkBlend;
        float tb = talkBlend;
        float t = idleTime;
        float tt = talkTime;

        // ---------------- idle (arms lowered to the sides, gentle breathing/sway)
        float breath = Mathf.Sin(t * 1.65f);
        float sway = Mathf.Sin(t * 0.85f + sampleOffset);
        float lowerIdle = 72f + 1.3f * breath;
        float bendIdle = 13f + 2.2f * breath + 1.5f * sway;
        Quaternion spineI = Rx(1.2f + 0.9f * breath) * Ry(1.2f * sway);
        Quaternion chestI = Rx(0.8f + 0.8f * breath) * Ry(1.6f * sway);
        Quaternion headI = Rx(-1.5f + 1.2f * breath) * Ry(2.6f * Mathf.Sin(t * 0.55f + sampleOffset * 2f));
        Quaternion armLI = Rz(lowerIdle) * Rx(1.5f * sway);
        Quaternion armRI = Rz(-lowerIdle) * Rx(-1.5f * sway);
        Quaternion foreLI = Ry(bendIdle);
        Quaternion foreRI = Ry(-bendIdle);
        Quaternion thighLI = Rx(-0.8f + 0.8f * sway);
        Quaternion thighRI = Rx(0.8f - 0.8f * sway);
        Quaternion shinLI = Rx(2.5f);
        Quaternion shinRI = Rx(2.5f);
        Quaternion footLI = Quaternion.identity;
        Quaternion footRI = Quaternion.identity;

        // ---------------- walk (T-pose arms lowered then swung; legs alternate)
        if (w > 0.001f)
        {
            walkPhase = WalkPhase;
            float p = walkPhase;
            float s = Mathf.Sin(p);
            float c = Mathf.Cos(p);
            float amp = Mathf.Lerp(16f, 28f, Mathf.Clamp01(CurrentSpeed / 1.55f));
            float legIntensity = amp / 28f;
            float thighL = -amp * s;
            float thighR = amp * s;
            float kneeL = 5f + 46f * Mathf.Pow(Mathf.Max(0f, c), 1.35f) * legIntensity;
            float kneeR = 5f + 46f * Mathf.Pow(Mathf.Max(0f, -c), 1.35f) * legIntensity;
            float armSwing = 21f * s * legIntensity;
            float lowerWalk = 70f;
            float bendLW = 16f + 14f * Mathf.Max(0f, -s);
            float bendRW = 16f + 14f * Mathf.Max(0f, s);

            Quaternion spineW = Rx(2.5f) * Ry(-2.2f * s);
            Quaternion chestW = Rx(1.5f) * Ry(-4.0f * s);
            Quaternion headW = Rx(-2f) * Ry(1.5f * s);
            Quaternion armLW = Rx(armSwing) * Rz(lowerWalk);
            Quaternion armRW = Rx(-armSwing) * Rz(-lowerWalk);
            Quaternion foreLW = Ry(bendLW);
            Quaternion foreRW = Ry(-bendRW);
            Quaternion thighLW = Rx(thighL);
            Quaternion thighRW = Rx(thighR);
            Quaternion shinLW = Rx(kneeL);
            Quaternion shinRW = Rx(kneeR);
            Quaternion footLW = Rx(-(thighL + kneeL) * 0.42f);
            Quaternion footRW = Rx(-(thighR + kneeR) * 0.42f);

            spineI = Quaternion.Slerp(spineI, spineW, w);
            chestI = Quaternion.Slerp(chestI, chestW, w);
            headI = Quaternion.Slerp(headI, headW, w);
            armLI = Quaternion.Slerp(armLI, armLW, w);
            armRI = Quaternion.Slerp(armRI, armRW, w);
            foreLI = Quaternion.Slerp(foreLI, foreLW, w);
            foreRI = Quaternion.Slerp(foreRI, foreRW, w);
            thighLI = Quaternion.Slerp(thighLI, thighLW, w);
            thighRI = Quaternion.Slerp(thighRI, thighRW, w);
            shinLI = Quaternion.Slerp(shinLI, shinLW, w);
            shinRI = Quaternion.Slerp(shinRI, shinRW, w);
            footLI = Quaternion.Slerp(footLI, footLW, w);
            footRI = Quaternion.Slerp(footRI, footRW, w);
        }

        // ---------------- talk (right hand gestures while explaining / bargaining, head nods)
        if (tb > 0.001f)
        {
            talkTime += Time.deltaTime > 0f ? Mathf.Min(0.05f, Time.deltaTime) : 0.02f;
            float a = Mathf.Sin(tt * 3.1f + sampleOffset);
            float b = Mathf.Sin(tt * 2.2f + 1.3f);
            Quaternion armRT = Rx(-26f - 7f * a) * Rz(-54f - 3f * b);
            Quaternion foreRT = Ry(-(72f + 16f * a));
            Quaternion armLT = Rx(-6f) * Rz(68f + 2f * b);
            Quaternion foreLT = Ry(26f + 8f * a);
            Quaternion headT = Rx(3.5f + 3.5f * Mathf.Sin(tt * 3.7f)) * Ry(4f * b);
            Quaternion chestT = Rx(2f) * Ry(3f * b);

            armRI = Quaternion.Slerp(armRI, armRT, tb);
            foreRI = Quaternion.Slerp(foreRI, foreRT, tb);
            armLI = Quaternion.Slerp(armLI, armLT, tb);
            foreLI = Quaternion.Slerp(foreLI, foreLT, tb);
            headI = Quaternion.Slerp(headI, headT, tb);
            chestI = Quaternion.Slerp(chestI, chestT, tb);
        }

        SetBone("Spine", spineI);
        SetBone("Chest", chestI);
        SetBone("Head", headI);
        SetBone("UpperArm_L", armLI);
        SetBone("UpperArm_R", armRI);
        SetBone("Forearm_L", foreLI);
        SetBone("Forearm_R", foreRI);
        SetBone("Thigh_L", thighLI);
        SetBone("Thigh_R", thighRI);
        SetBone("Shin_L", shinLI);
        SetBone("Shin_R", shinRI);
        SetBone("Foot_L", footLI);
        SetBone("Foot_R", footRI);
    }

    /// <summary>Test helper: returns a bone's localRotation (identity if not found).</summary>
    public Quaternion GetBoneLocalRotation(string boneName)
    {
        BoneRef b;
        return map.TryGetValue(boneName, out b) ? b.t.localRotation : Quaternion.identity;
    }

    /// <summary>Test helper: returns a bone's rest localRotation.</summary>
    public Quaternion GetBoneRestLocalRotation(string boneName)
    {
        BoneRef b;
        return map.TryGetValue(boneName, out b) ? b.restLocal : Quaternion.identity;
    }
}
