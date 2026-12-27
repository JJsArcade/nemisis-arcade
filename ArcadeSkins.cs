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
            Transform rig = visual.bodyAnimator.transform;
            var lookup = new Dictionary<string,Transform>();
            foreach (var tr in rig.GetComponentsInChildren<Transform>(true)) lookup[tr.name] = tr;
            var bones = source.bones;
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i] || !lookup.TryGetValue(bones[i].name, out Transform mapped))
                { Debug.LogError("Unmatched " + id + " bone " + i); return; }
                bones[i] = mapped;
            }
            var skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skins.Length == 0 || !skins[0].sharedMaterial) return;
            var go = new GameObject(id + " Arcade Skin");
            go.transform.SetParent(rig,false);
            go.transform.localPosition = prefab.transform.InverseTransformPoint(source.transform.position);
            go.transform.localRotation = Quaternion.Inverse(prefab.transform.rotation) * source.transform.rotation;
            go.transform.localScale = source.transform.localScale;
            var dst = go.AddComponent<SkinnedMeshRenderer>();
            dst.enabled = false;
            dst.sharedMesh = source.sharedMesh;
            dst.bones = bones;
            dst.rootBone = lookup.TryGetValue("Pelvis",out Transform pelvis) ? pelvis : rig;
            dst.updateWhenOffscreen = true;
            dst.localBounds = new Bounds(Vector3.zero, Vector3.one * 6f);
            var mats = source.sharedMaterials;
            for (int i=0;i<mats.Length;i++)
            {
                string key = mats[i] ? mats[i].name : "";
                var mat = new Material(skins[0].sharedMaterial);
                var color = key.Contains("Corner") ? (id == "Player" ? new Color(.08f,.38f,.98f) : new Color(.95f,.12f,.07f))
                    : key.Contains("Carbon") ? new Color(.09f,.11f,.15f)
                    : key.Contains("Steel") ? new Color(.42f,.53f,.65f) : new Color(.84f,.87f,.91f);
                foreach (var prop in new[]{"_MainTex","_BaseMap","_BumpMap","_MetallicGlossMap"})
                    if (mat.HasProperty(prop)) mat.SetTexture(prop,null);
                foreach (var prop in new[]{"_Color","_BaseColor"})
                    if (mat.HasProperty(prop)) mat.SetColor(prop,color);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic",key.Contains("Steel") ? .7f : .1f);
                mats[i] = mat;
                owned.Add(mat);
            }
            dst.sharedMaterials = mats;
            foreach (var skin in skins) if (skin.enabled) original.Add(skin);
            arcade.Add(dst);
        }
        void LateUpdate()
        {
            bool show = match.Arcade && match.cameraController && !match.cameraController.IsFpp;
            if (show == showing) return;
            showing = show;
            foreach (var r in original) if (r) r.enabled = !show;
            foreach (var r in arcade) if (r) r.enabled = show;
        }
        void OnDestroy() { foreach (var m in owned) if (m) Destroy(m); }
    }
}
