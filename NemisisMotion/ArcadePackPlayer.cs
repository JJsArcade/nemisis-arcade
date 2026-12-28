using UnityEngine;
using UnityEngine.SceneManagement;
using Nemesis.Boxing;

// Runs after ArcadeSkins (400). The normal animation remains active for unmapped states.
[DefaultExecutionOrder(510)]
public sealed class ArcadePackPlayer : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
    }
    static void Loaded(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="Phase6_NemesisArena") return;
        foreach(var m in Object.FindObjectsByType<MatchManager>(FindObjectsSortMode.None))
            if(m.gameObject.scene==scene && !m.GetComponent<ArcadePackPlayer>())
                m.gameObject.AddComponent<ArcadePackPlayer>();
    }
    MatchManager match;
    Target player,opponent;
    bool bound;
    void Awake()
    {
        match=GetComponent<MatchManager>();

    }
    static Target Bind(BoxerController fighter,string id)
    {
        if(!(fighter.visualsBehaviour is AnimatedBoxerVisuals v) || !v.bodyAnimator) return null;
        var root=v.bodyAnimator.transform.Find(id+"(Clone)");
        if(!root){ Debug.LogWarning("Arcade pack cannot find "+id+" model. Check ArcadeSkins.");return null; }
        return new Target(v,root.gameObject,id);
    }
    void LateUpdate()
    {
        if(!match.Arcade || !match.cameraController || match.cameraController.IsFpp)return;
        // Both components are installed by sceneLoaded callbacks. All Start
        // methods must finish before looking for the instantiated models.
        if (!bound)
        {
            player = Bind(match.blue, "Player");
            opponent = Bind(match.red, "Cyborg");
            bound = true;
        }
        player?.Sample();
        opponent?.Sample();
    }
    sealed class Target
    {
        readonly AnimatedBoxerVisuals visual;
        readonly GameObject root;
        readonly Transform[] joints;
        readonly Quaternion[] original;
        readonly Transform pelvis, leftToe, rightToe;
        float SupportHeight => Mathf.Min(leftToe.position.y, rightToe.position.y);
        readonly System.Collections.Generic.Dictionary<string,AnimationClip> clips=new System.Collections.Generic.Dictionary<string,AnimationClip>();
        public Target(AnimatedBoxerVisuals v,GameObject body,string id)
        {
            visual=v;root=body;
            foreach(var clip in Resources.LoadAll<AnimationClip>("ArcadeRetarget/"+id))
                clips[clip.name]=clip;
            if (clips.Count == 0) return;
            joints = root.GetComponentsInChildren<Transform>(true);
            original = new Quaternion[joints.Length];
            foreach (var joint in joints)
            {
                if (joint.name == "Pelvis") pelvis = joint;
                if (joint.name == "Toe.L") leftToe = joint;
                if (joint.name == "Toe.R") rightToe = joint;
            }
        }
        public void Sample()
        {
            if (clips.Count == 0) return;
            visual.ArcadePose(out string key,out float phase);
            if (!clips.TryGetValue(key, out var clip)) return;

            // ArcadeSkins already sampled this frame's original pose. Blend the
            // ends of retargeted strikes into it, preserving full contact.
            bool strike = key == "Jab" || key == "Cross" || key == "LowKick" || key == "HighKick";
            float weight = strike ? Mathf.SmoothStep(0, 1, Mathf.Min(phase / .15f, (1 - phase) / .22f)) : 1;
            if (weight <= 0) return;
            if (weight < 1)
                for (int i = 0; i < joints.Length; i++) original[i] = joints[i].localRotation;
            bool ground = strike && pelvis && leftToe && rightToe;
            float floor = ground ? SupportHeight : 0;
            clip.SampleAnimation(root, Mathf.Clamp01(phase) * clip.length);
            if (weight < 1)
                for (int i = 0; i < joints.Length; i++)
                    joints[i].localRotation = Quaternion.Slerp(original[i], joints[i].localRotation, weight);
            // The original FBX rewrites pelvis translation every frame.
            if (ground) pelvis.position += Vector3.up * (floor - SupportHeight);
        }
    }
}
