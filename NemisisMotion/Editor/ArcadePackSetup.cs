using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using System.Collections.Generic;
using System.Linq;
using System.IO;

public sealed class ArcadePackSetup : EditorWindow
{
    static readonly string[] keys={"Jab","Cross","LowKick","HighKick","GuardHi","GuardLo","Idle","HookL","HookR","Uppercut","BodyShot","Duck","SlipL","SlipR","Knockdown"};
    [SerializeField] AnimationClip[] clips=new AnimationClip[keys.Length];
    [SerializeField] float[] contact=Enumerable.Repeat(.43f,keys.Length).ToArray();
    Vector2 scroll;
    const string folder="Assets/Resources/ArcadeRetarget/";
    [MenuItem("Nemesis/Those Who Fighter")]
    static void ShowSetup(){ GetWindow<ArcadePackSetup>("Those Who Fighter"); }
    void OnGUI()
    {
        EditorGUILayout.HelpBox("Select the imported pack folder in Project to suggest Humanoid clips, or drag clips below. Check suggestions. For the first four strikes set the fraction of the source clip where contact occurs. Only assigned slots are baked. Clear old overrides before a fresh mapping.",MessageType.Info);

        if (AssetDatabase.IsValidFolder(pack) && GUILayout.Button("Load Those Who Fighter strike preset"))
            LoadPreset();
        if(GUILayout.Button("Suggest from selected folder"))Suggest(AssetDatabase.GetAssetPath(Selection.activeObject));
        scroll=EditorGUILayout.BeginScrollView(scroll);
        for(int i=0;i<keys.Length;i++)
        {
            clips[i]=(AnimationClip)EditorGUILayout.ObjectField(keys[i],clips[i],typeof(AnimationClip),false);
            if(i<4 && clips[i])contact[i]=EditorGUILayout.Slider("Contact fraction",contact[i],.05f,.95f);
        }
        EditorGUILayout.EndScrollView();
        using(new EditorGUI.DisabledScope(EditorApplication.isPlaying || !clips.Any(c=>c)))
            if(GUILayout.Button("Bake assigned clips for both fighters"))Bake();
        if(GUILayout.Button("Remove generated overrides") && EditorUtility.DisplayDialog("Restore original moves?","Remove only generated clips under "+folder+"?","Remove","Cancel"))
            foreach(string id in new[]{"Player","Cyborg"})foreach(string key in keys)
                AssetDatabase.DeleteAsset(folder+id+"/"+key+".anim");
    }
    const string pack = "Assets/EEJANAI_Team/FreeFighterAnimations";

    // Version 1.0. Fractions measured from the retargeted hand and foot trajectories.
    void LoadPreset()
    {
        Assign("Cross", "charge fist", .625f);
        Assign("LowKick", "low kick", .275f);
        Assign("HighKick", "axe kick", .325f);
    }

    void Assign(string key, string fileName, float fraction)
    {
        int slot = System.Array.IndexOf(keys, key);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{pack}/Animations/{fileName}.anim");
        if (!clip || !clip.humanMotion)
        {
            Debug.LogWarning($"Missing Humanoid clip for {key}: {fileName}");
            return;
        }
        clips[slot] = clip;
        contact[slot] = fraction;
    }

    [MenuItem("Nemesis/Bake Those Who Fighter preset", true)]
    static bool CanBakePreset() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        AssetDatabase.IsValidFolder(pack);

    [MenuItem("Nemesis/Bake Those Who Fighter preset")]
    public static void BakePreset()
    {
        var setup = CreateInstance<ArcadePackSetup>();
        try
        {
            setup.LoadPreset();
            if (setup.clips.Count(c => c) != 3)
                throw new System.InvalidOperationException("Import the three Those Who Fighter .anim files before baking.");
            setup.Bake();
        }
        finally { DestroyImmediate(setup); }
    }

    void Suggest(string dir)
    {
        if(!AssetDatabase.IsValidFolder(dir)){ShowNotification(new GUIContent("Select an imported folder first"));return;}
        var found=AssetDatabase.FindAssets("",new[]{dir}).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p=>p.EndsWith(".anim",System.StringComparison.OrdinalIgnoreCase) ||
                      p.EndsWith(".fbx",System.StringComparison.OrdinalIgnoreCase))
            .Distinct().SelectMany(p=>AssetDatabase.LoadAllAssetsAtPath(p)).OfType<AnimationClip>()
            .Where(a=>a.humanMotion && !a.name.StartsWith("__preview__")).ToArray();
        string[] terms={"jab|leftpunch|punchleft|punch01","cross|rightpunch|punchright|punch02","lowkick|kicklow","highkick|kickhigh|axekick","highblock|blockhigh|guardhi|block","lowblock|blocklow","idle|stance","lefthook|hookleft","righthook|hookright","uppercut","bodyshot","duck","slipleft","slipright","knockdown"};
        for(int i=0;i<keys.Length;i++)
        {
            if(clips[i])continue;
            foreach(var token in terms[i].Split('|'))
            {
                // The pack ships matching .anim and .fbx pairs. Avoid confusing
                // "spinning axe kick" with "axe kick" or "low block" with "block".
                var hits = found.Where(c => Normalize(c.name) == token ||
                    Normalize(Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(c))) == token).ToArray();
                var standalone = hits.Where(c => AssetDatabase.GetAssetPath(c).EndsWith(".anim",
                    System.StringComparison.OrdinalIgnoreCase)).ToArray();
                if (standalone.Length > 0) hits = standalone;
                if(hits.Length==1 && !clips.Contains(hits[0])) {clips[i]=hits[0];break;}
            }
        }
        ShowNotification(new GUIContent(found.Length+" Humanoid clips found. Review slots."));
    }
    static string Normalize(string name) =>
        System.Text.RegularExpressions.Regex.Replace(name.ToLowerInvariant(),"[^a-z0-9]","");

    static Avatar MakeAvatar(GameObject go)
    {
        var map=new Dictionary<string,string>{{"Hips","Pelvis"},{"Spine","Spine"},{"Chest","Spine1"},{"UpperChest","Spine2"},{"Neck","Neck"},{"Head","Head"}};
        foreach(var s in new[]{"Left","Right"})
        {
            string end=s=="Left"?".L":".R";
            string[] src={"Shoulder","UpperArm","LowerArm","Hand","UpperLeg","LowerLeg","Foot","Toes"};
            string[] dst={"Clavicle","UpperArm","Forearm","Hand","Thigh","Calf","Foot","Toe"};
            for(int i=0;i<src.Length;i++)map[s+src[i]]=dst[i]+end;
        }
        var ts=go.GetComponentsInChildren<Transform>(true);
        var h=new HumanDescription{
            human=map.Select(k=>new HumanBone{humanName=k.Key,boneName=k.Value,limit=new HumanLimit{useDefaultValues=true}}).ToArray(),
            skeleton=ts.Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray(),
            upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=.05f,legStretch=.05f
        };
        return AvatarBuilder.BuildHumanAvatar(go,h);
    }
    void Bake()
    {
        var pending=new Dictionary<string,AnimationClip>();
        try
        {
            foreach(var id in new[]{"Player","Cyborg"})
            {
                var prefab=Resources.Load<GameObject>("NemesisFighters/"+id);
                if(!prefab)throw new System.Exception("Missing fighter "+id);
                for(int i=0;i<keys.Length;i++)if(clips[i])
                {
                    if(!clips[i].humanMotion || clips[i].length<=0)throw new System.Exception("Use a Humanoid clip for "+keys[i]);
                    pending.Add(folder+id+"/"+keys[i]+".anim",ConvertClip(prefab,i));
                }
            }
            string backup = "UserSettings/ArcadeBackups/" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
            foreach (string path in pending.Keys)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                if (!File.Exists(path)) continue;
                string copy = backup + "/" + path.Substring(folder.Length);
                Directory.CreateDirectory(Path.GetDirectoryName(copy));
                File.Copy(path, copy);
            }
            if (Directory.Exists(backup)) Debug.Log("Previous animations backed up to " + backup);
            AssetDatabase.Refresh();
            foreach(var kv in pending)
            {
                var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(kv.Key);
                if(old){EditorUtility.CopySerialized(kv.Value,old);EditorUtility.SetDirty(old);}
                else AssetDatabase.CreateAsset(kv.Value,kv.Key);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Arcade retarget complete. Generated "+pending.Count+" clips.");
        }
        catch (System.Exception ex)
        {
            if (Application.isBatchMode) throw;
            Debug.LogException(ex);
            EditorUtility.DisplayDialog("Bake failed",ex.Message,"OK");
        }
        finally{foreach(var c in pending.Values)if(c && !AssetDatabase.Contains(c))DestroyImmediate(c);}
    }
    AnimationClip ConvertClip(GameObject prefab,int slot)
    {
        var go=(GameObject)Instantiate(prefab);go.hideFlags=HideFlags.HideAndDontSave;
        Avatar avatar=null;PlayableGraph graph=default;
        try
        {
            avatar=MakeAvatar(go);
            if(!avatar || !avatar.isValid || !avatar.isHuman)throw new System.Exception("Cannot build the Humanoid avatar for "+prefab.name+". Check the 22 bone T-pose.");
            if (!go.TryGetComponent(out Animator anim)) anim=go.AddComponent<Animator>();
            anim.avatar=avatar;anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;anim.Rebind();
            var source=clips[slot];
            graph=PlayableGraph.Create("Arcade Bake");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable=AnimationClipPlayable.Create(graph,source);playable.SetApplyFootIK(false);playable.SetSpeed(0);
            AnimationPlayableOutput.Create(graph,"Pose",anim).SetSourcePlayable(playable);graph.Play();
            var bones=go.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Pelvis" || t.name.StartsWith("Spine") || t.name=="Head" || t.name=="Neck" || t.name.EndsWith(".L") || t.name.EndsWith(".R")).ToArray();
            if(bones.Length!=22)throw new System.Exception("Expected 22 bones on "+prefab.name);
            int frames=Mathf.Max(30,Mathf.CeilToInt(source.length*60));
            // Include an exact sample at combat contact (3/7).
            frames = ((frames + 6) / 7) * 7;
            var curves=Enumerable.Range(0,bones.Length*4).Select(_=>new AnimationCurve()).ToArray();
            var prev=new Quaternion[bones.Length];float change=0;
            for(int f=0;f<=frames;f++)
            {
                float t=f/(float)frames,u=t;
                if(slot<4){const float peak=9f/21f;u=t<peak?t/peak*contact[slot]:Mathf.Lerp(contact[slot],1,(t-peak)/(1-peak));}
                playable.SetTime(Mathf.Min(source.length-.00001f,source.length*u));graph.Evaluate(0);
                for(int b=0;b<bones.Length;b++)
                {
                    var q=bones[b].localRotation;
                    if(f>0){change+=Quaternion.Angle(prev[b],q);if(Quaternion.Dot(prev[b],q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);}
                    prev[b]=q;
                    for(int j=0;j<4;j++)curves[b*4+j].AddKey(t*source.length,q[j]);
                }
            }
            if(slot<4 && !(change>5))throw new System.Exception("No strike motion sampled in "+source.name);
            var result=new AnimationClip{name=keys[slot],frameRate=60};
            for(int b=0;b<bones.Length;b++)for(int j=0;j<4;j++)
                result.SetCurve(AnimationUtility.CalculateTransformPath(bones[b],go.transform),typeof(Transform),"localRotation."+"xyzw"[j],curves[b*4+j]);
            result.EnsureQuaternionContinuity();return result;
        }
        finally{if(graph.IsValid())graph.Destroy();DestroyImmediate(go);if(avatar)DestroyImmediate(avatar);}
    }
}
