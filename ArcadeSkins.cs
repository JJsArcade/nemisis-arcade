using UnityEngine;
using System.Collections.Generic;

namespace Nemesis.Boxing
{
    [DefaultExecutionOrder(400)]
    public sealed class ArcadeSkins : MonoBehaviour
    {
        MatchManager match;
        readonly List<Renderer> original = new List<Renderer>();
        readonly List<Renderer> arcade = new List<Renderer>();
        readonly List<Material> owned = new List<Material>();
        bool showing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Attach;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += Attach;
        }
        static void Attach(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name != "Phase6_NemesisArena") return;
            var manager = Object.FindAnyObjectByType<MatchManager>();
            if (manager && !manager.GetComponent<ArcadeSkins>())
                manager.gameObject.AddComponent<ArcadeSkins>();
        }
        void Start()
        {
            match = GetComponent<MatchManager>();
            if (!match.Arcade) { enabled = false; return; }
            Bind(match.blue, "Player");
            Bind(match.red, "Cyborg");
        }
        void Bind(BoxerController fighter, string id)
        {
            if (!(fighter.visualsBehaviour is AnimatedBoxerVisuals visual) || !visual.bodyAnimator) return;
            var prefab = Resources.Load<GameObject>("NemesisFighters/" + id);
            var source = prefab ? prefab.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (!source || !source.sharedMesh) { Debug.LogError("Missing fighter: " + id); return; }
            var texture = Resources.Load<Texture2D>("NemesisFighters/" + id + "Color");
            var skins = visual.bodyAnimator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (!texture || skins.Length == 0 || !skins[0].sharedMaterial) return;
            var clips = new Dictionary<string,AnimationClip>();
            foreach (var clip in Resources.LoadAll<AnimationClip>("NemesisFighters/" + id))
            {
                if (clip.name.StartsWith("__preview__")) continue;
                clips[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }
            if (!clips.ContainsKey("Idle") || !clips.ContainsKey("HighKick"))
            {
                Debug.LogError("Check Generic animation import on " + id);
                return;
            }
            var model = Instantiate(prefab, visual.bodyAnimator.transform, false);
            // Player builds require an Animator on the exact SampleAnimation
            // target, even when a parent already has a combat controller.
            if (!model.TryGetComponent(out Animator animator))
                animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = true;
            var dst = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            dst.enabled = false;
            dst.updateWhenOffscreen = true;
            dst.localBounds = new Bounds(Vector3.zero, Vector3.one * 6f);
            var mat = new Material(skins[0].sharedMaterial);
            foreach (var prop in new[]{"_MainTex","_BaseMap"})
                if (mat.HasProperty(prop)) mat.SetTexture(prop,texture);
            foreach (var prop in new[]{"_BumpMap","_MetallicGlossMap"})
                if (mat.HasProperty(prop)) mat.SetTexture(prop,null);
            foreach (var prop in new[]{"_Color","_BaseColor"})
                if (mat.HasProperty(prop)) mat.SetColor(prop,Color.white);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic",0f);
            mat.DisableKeyword("_NORMALMAP");
            mat.DisableKeyword("_METALLICGLOSSMAP");
            dst.sharedMaterial = mat;
            owned.Add(mat);
            foreach (var skin in skins) if (skin.enabled) original.Add(skin);
            arcade.Add(dst);
            actors.Add(new Actor { body=model, visual=visual, clips=clips });
        }

        // Keep each FBX on its own bind pose. The controller still drives combat.
        sealed class Actor
        {
            public GameObject body;
            public AnimatedBoxerVisuals visual;
            public Dictionary<string,AnimationClip> clips;
            public void Sample()
            {
                visual.ArcadePose(out string name, out float phase);
                if (!clips.TryGetValue(name, out var clip)) clip=clips["Idle"];
                clip.SampleAnimation(body,phase*clip.length);
            }
        }
        readonly List<Actor> actors = new List<Actor>();
        void LateUpdate()
        {
            bool show = match.Arcade && match.cameraController && !match.cameraController.IsFpp;
            if (show) foreach (var actor in actors) actor.Sample();
            if (show == showing) return;
            showing = show;
            foreach (var r in original) if (r) r.enabled = !show;
            foreach (var r in arcade) if (r) r.enabled = show;
        }
        void OnDestroy() { foreach (var m in owned) if (m) Destroy(m); }
    }
}
