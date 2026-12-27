using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nemesis.Boxing
{
    // Static tiers and eight independently moving sections. No colliders or per-fan Updates.
    [DefaultExecutionOrder(500)]
    public sealed class StadiumBowl : MonoBehaviour
    {
        readonly List<Object> owned = new List<Object>();
        readonly Transform[] fans = new Transform[8];
        MatchManager match;
        Transform bowl;
        Mesh cube;
        Shader shader;
        readonly List<CombineInstance> parts = new List<CombineInstance>();
        void Box(Vector3 center,Quaternion rotation,Vector3 size)
        {
            parts.Add(new CombineInstance {mesh=cube, transform=Matrix4x4.TRS(center,rotation,size)});
        }
        Transform Batch(string title, Color tint)
        {
            var go=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(bowl,false);
            var mesh=new Mesh {name=title,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(parts.ToArray(),true,true);
            parts.Clear();
            var mat=new Material(shader);
            if(mat.HasProperty("_Color")) mat.SetColor("_Color",tint);
            if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",tint);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            owned.Add(mesh); owned.Add(mat);
            return go.transform;
        }
        void Start()
        {
            match=GetComponent<MatchManager>();
            var sample=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube=sample.GetComponent<MeshFilter>().sharedMesh;
            shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(!shader) shader=Shader.Find("Unlit/Color");
            if(!shader) shader=sample.GetComponent<Renderer>().sharedMaterial.shader;
            sample.SetActive(false);
            Destroy(sample);
            bowl=new GameObject("Nemesis | Night Arena").transform;
            for(int i=0;i<64;i++)
            {
                var q=Quaternion.Euler(0,i*5.625f,0);
                for(int row=0;row<6;row++)
                    Box(q*new Vector3(0,row*.58f-.85f,8.5f+row),q,new Vector3(.85f+.1f*row,1.1f,1.05f));
                Box(q*new Vector3(0,3,15),q,new Vector3(1.55f,10,.25f));
                Box(q*new Vector3(0,6.6f,9),q,new Vector3(.94f,.42f,.45f));
            }
            Batch("Upper deck",new Color(.034f,.051f,.086f));
            var rng=new System.Random(32);
            Color[] palette={new Color(.17f,.24f,.34f),new Color(.34f,.16f,.18f),
                new Color(.11f,.15f,.24f),new Color(.28f,.29f,.36f)};
            for(int group=0;group<8;group++)
            {
                for(int row=0;row<6;row++)
                for(int seat=group;seat<96;seat+=8)
                {
                    if(seat%24==0 || rng.NextDouble()<.09) continue;
                    float h=.56f+.16f*(float)rng.NextDouble();
                    var q=Quaternion.Euler(0,seat*3.75f+row*1.75f,0);
                    var p=q*new Vector3(0,row*.58f-.31f,8.5f+row);
                    Box(p+Vector3.up*h*.5f,q,new Vector3(.39f,h,.27f));
                    Box(p+Vector3.up*(h+.14f),q,new Vector3(.236f,.26f,.23f));
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        bool up=rng.NextDouble()<.47;
                        Box(p+q*new Vector3(sign*.286f,h+(up ? .09f : -.22f),-.07f),
                            q*Quaternion.Euler(-18,0,sign*(up?-23:16)),new Vector3(.105f,.54f,.11f));
                    }
                }
                fans[group]=Batch("Supporters "+group,palette[group%4]);
            }
            for(int s=0;s<2;s++)
            {
                for(int i=0;i<64;i++) if((i/8)%2==s)
                {
                    var q=Quaternion.Euler(0,i*5.625f,0);
                    foreach(float y in new[]{-.17f,4.35f,4.54f})
                        Box(q*new Vector3(0,y,y<0?7.7f:13.95f),q,new Vector3(y<0 ? .73f : 1.32f,.095f,.1f));
                }
                Batch("Corner ribbon",s==0?new Color(.12f,.57f,1):new Color(1,.18f,.11f));
            }
            for(int i=0;i<48;i++)
            {
                var q=Quaternion.Euler(0,7.5f*i,0);
                for(int j=-1;j<=1;j++) Box(q*new Vector3(.27f*j,6.43f,8.74f),q,new Vector3(.2f,.19f,.22f));
            }
            Batch("Light banks",new Color(1,.91f,.68f));
        }
        void Update()
        {
            float t=Time.time;
            float cheer=Mathf.Clamp01(1-(t-match.LastImpact)*1.6f);
            for(int i=0;i<fans.Length;i++)
                if(fans[i]) fans[i].localPosition=Vector3.up*(.03f+cheer*.21f)*Mathf.Abs(Mathf.Sin(t*(2+i*.17f)+i*3.7f));
        }
        // The regular camera computes a fresh base pose each frame.
        void LateUpdate()
        {
            if (!match || !match.cameraController || match.cameraController.IsFpp ||
                string.IsNullOrEmpty(match.Finish) || Time.timeScale <= 0) return;
            float t = (Time.time-match.LastSpecial)/1.02f;
            if(t<0 || t>=1) return;
            float pulse=Mathf.Sin(Mathf.PI*Mathf.Sqrt(t));
            var view=match.cameraController.transform;
            Vector3 center=(match.red.transform.position+match.blue.transform.position)*.5f+Vector3.up*1.12f;
            Vector3 delta=center-view.position;
            view.position+=delta*(.19f*pulse)+view.right*(.29f*pulse);
            view.rotation=Quaternion.Slerp(view.rotation,Quaternion.LookRotation(center-view.position),pulse);
        }
        void OnDestroy()
        {
            if(bowl) Destroy(bowl.gameObject);
            foreach(var obj in owned) if(obj) Destroy(obj);
        }
    }
}
