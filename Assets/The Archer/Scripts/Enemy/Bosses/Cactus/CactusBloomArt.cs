using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MrX.Enemy
{
    // Each head uses one draw. All flowers share the same library of opening poses.
    internal sealed class CactusBloomArt : IDisposable
    {
        const int Steps = 16;
        readonly Mesh[,] shapes = new Mesh[2,Steps+1];
        readonly MeshFilter[] heads = new MeshFilter[14];
        readonly Material paint;
        public CactusBloomArt()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            paint = new Material(shader) { name="Cactus blossom", hideFlags=HideFlags.DontSave };
            if(paint.HasProperty("_Cull")) paint.SetFloat("_Cull",0);
            for(int i=0;i<heads.Length;i++)
            {
                var g = new GameObject("Catus • Bloom "+i) { hideFlags=HideFlags.DontSave };
                g.SetActive(false);
                heads[i]=g.AddComponent<MeshFilter>();
                var r=g.AddComponent<MeshRenderer>();
                r.sharedMaterial=paint;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;
            }
        }
        public void Bloom(int id, Vector3 center, float radius, float open, float spin, bool charged)
        {
            var f=heads[id];
            if (!f) return;
            if(radius<=0f) { Hide(id); return; }
            int n=Mathf.RoundToInt(Mathf.Clamp01(open)*Steps), h=charged?1:0;
            if(!shapes[h,n]) shapes[h,n]=Make((float)n/Steps,charged);
            if(f.sharedMesh!=shapes[h,n]) f.sharedMesh=shapes[h,n];
            f.transform.SetPositionAndRotation(center,Quaternion.Euler(0f,spin,0f));
            f.transform.localScale=Vector3.one*radius;
            if(!f.gameObject.activeSelf) f.gameObject.SetActive(true);
        }
        static Color Tint(int hex)
        {
            Color c=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            return QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c;
        }
        // All cached poses have 24 petals and one disk. Reuse the scratch buffers.
        readonly List<Vector3> v = new List<Vector3>(24 * 8 * 8 + 5 * 20);
        readonly List<Color32> c = new List<Color32>(24 * 8 * 8 + 5 * 20);
        readonly List<int> tris = new List<int>((24 * 7 * 8 + 4 * 20) * 6);

        Mesh Make(float o, bool lit)
        {
            v.Clear();
            c.Clear();
            tris.Clear();
            void Stitch(int sides)
            {
                int k=v.Count-sides;
                for(int j=0;j<sides;j++)
                {
                    int a=k+j,b=k+(j+1)%sides;
                    tris.Add(a-sides);tris.Add(a);tris.Add(b);
                    tris.Add(b);tris.Add(b-sides);tris.Add(a-sides);
                }
            }
            Color rim=Tint(lit?0x9b2603:0x5d092d), light=Tint(lit?0xffffc3:0xffc59e);
            for(int layer=0;layer<3;layer++)
            {
                int count=10-layer*2;
                Color mid=Tint(lit?(layer==0?0xff8900:0xffda18):(layer==0?0xd30959:layer==1?0xff2651:0xff602c));
                float extent=1f-.175f*layer;
                for(int i=0;i<count;i++)
                {
                    float a=2f*Mathf.PI*(i+layer*.46f)/count;
                    var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var side=Vector3.Cross(Vector3.up,d);
                    for(int row=0;row<=7;row++)
                    {
                        float t=row/7f,s=Mathf.Max(0f,Mathf.Sin(Mathf.PI*t));
                        float w=Mathf.Pow(s,.67f)*(.18f+.105f*t)*Mathf.Lerp(.54f,1f,o);
                        float r=Mathf.Lerp(.06f+.23f*s+.045f*t,.08f+.92f*t,o)*extent;
                        float y=.065f*layer+Mathf.Lerp(t*(.78f-layer*.09f),(.13f+.064f*layer)*t*t+.08f*s,o);
                        for(int j=0;j<8;j++)
                        {
                            float x=Mathf.Sin(j*Mathf.PI/4f),top=Mathf.Cos(j*Mathf.PI/4f);
                            var p=d*r+side*w*(x+.2f*t)+Vector3.up*(y+w*(.26f*top+.17f*x*x));
                            v.Add(p);
                            Color petal=Color.Lerp(rim,mid,.15f+t*1.4f);
                            petal=Color.Lerp(petal,light,Mathf.Clamp01((t-.43f)*1.35f)*(j==1?1f:.68f));
                            c.Add(Color.Lerp(rim,petal,Mathf.Clamp01(top*1.38f)));
                        }
                        if(row>0) Stitch(8);
                    }
                }
            }
            // Fluted pollen disk with a dark amber seat and a glint above the petals.
            for(int row=0;row<5;row++)
            {
                float r=(row==0?.10f:row==1?.28f:row==2?.235f:row==3?.15f:0f)*(.53f+.47f*o);
                Color col=Tint(row==0?0x912006:row==1?0xd84b05:row==2?0xffab09:row==3?0xffeb33:0xffffd4);
                for(int j=0;j<20;j++)
                {
                    float a=j*Mathf.PI*.1f, tooth=(j%2==0 || row==4)?0f:1f;
                    v.Add(new Vector3(r*Mathf.Cos(a),.16f+row*.048f+tooth*.029f,r*Mathf.Sin(a)));
                    c.Add(Color.Lerp(col,light,tooth*.24f));
                }
                if(row>0) Stitch(20);
            }
            var m=new Mesh {name="Catus • Petals",hideFlags=HideFlags.DontSave};
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(tris,0);
            m.UploadMeshData(true);
            return m;
        }
        public void Hide(int id) { if(heads[id]) heads[id].gameObject.SetActive(false); }
        public void Dispose()
        {
            foreach(var f in heads) if(f) Object.Destroy(f.gameObject);
            foreach(var m in shapes) if(m) Object.Destroy(m);
            if(paint) Object.Destroy(paint);
        }
    }
}
