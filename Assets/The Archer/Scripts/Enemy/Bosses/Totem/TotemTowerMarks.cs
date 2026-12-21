using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrX.Enemy
{
    // One world-space mesh for every warning in the encounter. No canvas or per-cast objects.
    internal sealed class TotemTowerMarks : System.IDisposable
    {
        const int Sides = 40;
        readonly Vector3[] circle = new Vector3[Sides + 1];
        readonly List<Vector3> points = new List<Vector3>(4096);
        readonly List<Color32> colors = new List<Color32>(4096);
        readonly List<int> indices = new List<int>(6144);
        readonly Mesh mesh;
        readonly MeshRenderer view;
        readonly Material ink;
        readonly Color gold = Tint(0xffc13a);
        readonly Color ivory = Tint(0xfff6b2);
        readonly Color ember = Tint(0xff4319);
        readonly Color scarlet = Tint(0xf11228);
        readonly Color wine = Tint(0x520622);
        readonly Color jade = Tint(0x00ffc8);
        readonly Color dark = Tint(0x062733);

        static Color Tint(int hex)
        {
            Color c = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        }

        static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public TotemTowerMarks(bool effects=false)
        {
            for (int i = 0; i <= Sides; ++i)
            {
                float a = i * (2f * Mathf.PI / Sides);
                circle[i] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            }
            if(effects)
            {
                points.Capacity=colors.Capacity=10800;
                indices.Capacity=16200;
            }
            var go = new GameObject(effects?"Totem • Skill light":"Totem • Floor signs") { hideFlags = HideFlags.HideAndDontSave };
            mesh = new Mesh { name = go.name, hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            ink = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")) { hideFlags = HideFlags.HideAndDontSave };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = go.AddComponent<MeshRenderer>();
            view.sharedMaterial = ink;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.sortingOrder=effects?1:2;
            view.enabled = false;
        }

        public void Begin()
        {
            points.Clear();
            colors.Clear();
            indices.Clear();
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color)
        {
            int i = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            for (int j = 0; j < 4; ++j) colors.Add(color);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        void Ring(Vector3 p, float inner, float outer, Color color, float arc = 1f)
        {
            float end = Mathf.Clamp01(arc) * Sides;
            for (int i = 0; i < end; ++i)
            {
                Vector3 a = circle[i], b = Vector3.Lerp(circle[i], circle[i + 1], end - i);
                Quad(p + a * inner, p + a * outer, p + b * outer, p + b * inner, color);
            }
        }

        void Diamond(Vector3 p, float size, Color color)
        {
            Vector3 x = Vector3.right * size, z = Vector3.forward * size;
            Quad(p + z, p + x, p - z, p - x, color);
        }

        void Chevron(Vector3 tip, Vector3 forward, float size, Color color)
        {
            var back = tip - forward * size;
            var wing = Vector3.Cross(Vector3.up, forward) * size;
            var notch = tip - forward * (size * .6f);
            Quad(tip, back + wing, notch, back - wing, color);
        }

        // Gradients use the existing unlit vertex-colour mesh, with no texture or particle per ray.
        static readonly Color honey=Tint(0xff8b15), ruby=Tint(0xd61333), sun=Tint(0xfff4ad);
        static readonly Color dusk=Tint(0x240c4d), violet=Tint(0x9832ee), orchid=Tint(0xff4cab);
        static readonly Color pearl=Tint(0xffdfed), cyan=Tint(0x54fff0);
        static readonly Color clear=new Color(0,0,0,0);

        void Fade(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 start,Color32 end)
        {
            Quad(a,b,c,d,start);
            colors[colors.Count-1]=colors[colors.Count-2]=end;
        }

        void Stripe(Vector3 a,Vector3 b,Vector3 halfWidth,Color color)
        {
            Quad(a-halfWidth,a+halfWidth,b+halfWidth,b-halfWidth,color);
        }

        void Glow(Vector3 a,Vector3 b,Vector3 halfWidth,Color color)
        {
            Fade(a,b,b+halfWidth,a+halfWidth,color,clear);
            Fade(b,a,a-halfWidth,b-halfWidth,color,clear);
        }

        void Halo(Vector3 center, float radius, Color tint)
        {
            for(int i=0;i<Sides;i+=4)
                Fade(center,center,center+circle[i]*radius,center+circle[i+4]*radius,tint,clear);
        }

        void Inlay(Vector3 center,Vector3 axis,Vector3 side,Color color)
        {
            Quad(center+axis,center+side,center-axis,center-side,color);
        }

        // Cut-stone sun bezel. The inner jade stone is reserved for collectible seals.
        void Bezel(Vector3 p,float r,float spin,bool safe)
        {
            Ring(p,.82f*r,r,Alpha(safe?dark:wine,.96f));
            Ring(p,.93f*r,.98f*r,gold);
            Ring(p,.72f*r,.76f*r,safe?cyan:honey);
            float sin=Mathf.Sin(spin),cos=Mathf.Cos(spin);
            for(int i=0;i<Sides;i+=5)
            {
                var n=circle[i]*cos+circle[(i+10)%Sides]*sin;
                var w=new Vector3(n.z,0f,-n.x);
                Vector3 hub=p+n*(r*.87f);
                Inlay(hub,n*(r*.21f),w*(r*.145f),safe?dark:wine);
                Inlay(hub,n*(r*.175f),w*(r*.105f),gold);
                Inlay(hub,n*(r*.108f),w*(r*.056f),safe?jade:ruby);
                var s=circle[(i+2)%Sides]*cos+circle[(i+12)%Sides]*sin;
                Diamond(p+s*(r*.86f),r*.055f,ivory);
            }
        }

        public void SunCrown(Vector3 center,float time)
        {
            center.y=.105f;
            Halo(center,1.83f,Alpha(ember,.72f));
            Bezel(center,1.2f,time*.68f,false);
            Ring(center,1.27f,1.31f,honey);
            for(int i=0;i<8;i++)
            {
                float angle=time*.68f+i*Mathf.PI*.25f;
                var n=new Vector3(Mathf.Sin(angle),0f,Mathf.Cos(angle));
                var w=new Vector3(n.z,0f,-n.x);
                var jewel=center+n*1.34f;
                Inlay(jewel,n*.19f,w*.12f,wine);
                Inlay(jewel,n*.155f,w*.082f,gold);
                Diamond(jewel,.053f,ivory);
            }
        }

        public void SunRay(Vector3 from,Vector3 d,float length,float time,int id,bool radial)
        {
            if(length<.03f)return;
            var end=from+d*length;
            var side=new Vector3(d.z,0f,-d.x);
            float wave=.5f+.5f*Mathf.Sin(8f*time+id*.45f);
            var ground=from; ground.y=.065f;
            Glow(ground,ground+d*length,side*.39f,Alpha(ruby,.36f));
            Glow(from,end,side*(.30f+.035f*wave),Alpha(ember,.67f));
            Stripe(from,end,side*.105f,ruby);
            Stripe(from,end,side*.080f,honey);
            Stripe(from,end,side*(.037f+.01f*wave),sun);
            // Moving highlights and lozenges convey which side the beam came from.
            for(float distance=Mathf.Repeat(time*6.2f+id*.69f,3.7f);distance<length;distance+=3.7f)
            {
                var point=from+d*distance;
                Inlay(point,d*.31f,side*.105f,Color.white);
                Inlay(point,d*.135f,side*.159f,sun);
                Diamond(point+side*(.16f+.08f*wave),.035f,gold);
            }
            if(!radial)
            {
                var socket=from+d*.09f;
                Inlay(socket,d*.30f,side*.25f,wine);
                Inlay(socket,d*.25f,side*.19f,gold);
                Inlay(socket,d*.18f,side*.125f,ruby);
                Diamond(socket,.088f,ivory);
            }
            Halo(end,.46f,Alpha(ember,.84f));
            Inlay(end,d*.35f,side*.074f,gold);
            Inlay(end,side*(.21f+.095f*wave),d*.069f,sun);
            Diamond(end,.088f,Color.white);
        }

        // Two tapered, counterlit ribbons wrap a 3D funnel. The base stays at the real hit position.
        public void Vortex(Vector3 p,float time,int id)
        {
            p.y=.075f;
            float spin=time*9.6f+id*1.72f;
            Halo(p,.64f,Alpha(dusk,.91f));
            Ring(p,.422f,.49f,Alpha(orchid,.82f));
            Diamond(p,.135f,pearl);
            var top=p+Vector3.up*1.52f;
            // Faceted core below the ribbons stays legible when a vortex is only 20 pixels wide.
            for(int i=0;i<Sides;i+=4)
            {
                var lo0=p+circle[i]*.065f;
                var lo1=p+circle[i+4]*.065f;
                var hi0=top+circle[i]*.395f;
                var hi1=top+circle[i+4]*.395f;
                Fade(lo0,lo1,hi1,hi0,Alpha(orchid,.87f),Alpha(dusk,.89f));
            }
            const int steps=21;
            const float step=.476f;
            float dx=Mathf.Sin(spin),dz=Mathf.Cos(spin);
            float cos=Mathf.Cos(step),sin=Mathf.Sin(step);
            Vector3 prev=Vector3.zero,prevWing=Vector3.zero;
            for(int i=0;i<=steps;i++)
            {
                float u=i/(float)steps;
                float radius=.068f+.423f*u;
                var offset=new Vector3(dx,0,dz)*radius;
                var c=p+Vector3.up*(.04f+u*1.36f);
                float nextX=dx*cos+dz*sin;
                dz=dz*cos-dx*sin;
                dx=nextX;
                if(i>0)
                {
                    Vector3 lift=Vector3.up*(.16f+.12f*u);
                    Vector3 lower=prev+prevWing,upper=c+offset;
                    Quad(lower,upper,upper+lift,lower+lift,dusk);
                    Fade(lower+lift,upper+lift,upper+lift*.4f,lower+lift*.4f,orchid,violet);
                    Stripe(lower+lift,upper+lift,Vector3.up*.035f,pearl);
                    lower=prev-prevWing;
                    upper=c-offset;
                    Quad(lower,upper,upper+lift,lower+lift,violet);
                    Stripe(lower+lift,upper+lift,Vector3.up*.042f,gold);
                }
                prev=c;
                prevWing=offset;
            }
            Ring(top,0f,.42f,Alpha(dusk,.90f));
            Ring(top,.31f,.38f,orchid);
            Halo(top,.46f,Alpha(violet,.80f));
            Inlay(top,Vector3.forward*.27f,Vector3.right*.18f,dusk);
            Inlay(top,Vector3.forward*.20f,Vector3.right*.12f,gold);
            Diamond(top,.077f,pearl);
            for(int j=0;j<3;j++)
            {
                float a=spin*.7f+j*2.0944f;
                var spark=top+new Vector3(Mathf.Sin(a)*.46f,.12f*Mathf.Cos(a),Mathf.Cos(a)*.46f);
                Diamond(spark,.057f,j==1?gold:pearl);
            }
        }

        public void Fracture(Vector3 center,float t)
        {
            center.y=.12f;
            float fade=1f-t;
            float radius=.38f+1.04f*(1f-fade*fade);
            Halo(center,radius,Alpha(ember,fade*.88f));
            Ring(center,radius-.115f*fade,radius,Alpha(gold,fade));
            for(int i=0;i<Sides;i+=4)
            {
                var n=circle[i];
                var mid=center+circle[(i+1)%Sides]*radius*.59f;
                var outer=center+n*radius;
                var w=new Vector3(n.z,0f,-n.x);
                Stripe(center,mid,w*(fade*.053f),Alpha(honey,fade));
                Stripe(mid,outer,w*(fade*.026f),Alpha(sun,fade));
                var shard=outer+Vector3.up*(4f*t*fade*(i%8==0?.96f:.47f));
                Inlay(shard,n*(.22f*fade),w*(.105f*fade),i%8==0?gold:ivory);
            }
        }

        public void Slam(Vector3 center, float radius, float progress)
        {
            float t = Mathf.Clamp01(progress);
            center.y = .075f;
            Ring(center, 0, radius, Alpha(wine, .70f));
            Ring(center, 0, radius * t, Alpha(scarlet, .87f));
            if(GraphicsEffectsSettings.IsHigh)
            {
                Bezel(center,radius,-.52f*t,false);
                Halo(center,.63f,Alpha(honey,.73f*t));
            }
            else Ring(center, radius * .87f, radius, ember);
            Ring(center, radius * .93f, radius, gold, t);
            Diamond(center, radius * .34f, gold);
            Diamond(center, radius * .24f, wine);
            Diamond(center, radius * .13f, ivory);
            for (int i = 0; i < Sides; i += Sides / 4)
            {
                Vector3 ray = circle[i];
                Chevron(center + ray * (radius * (.66f - .24f * t)), -ray, radius * .23f, ivory);
            }
        }

        public void Lane(Vector3 from, Vector3 to, float width, float progress)
        {
            from.y = to.y = .065f;
            float length = (to - from).magnitude;
            if (length < .01f || width <= 0f) return;
            Vector3 dir = (to - from) / length;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * (.5f * width);
            float t = Mathf.Clamp01(progress);
            if(GraphicsEffectsSettings.IsHigh)
            {
                // The slim guides stay quieter than live beams. Violet trails predict each vortex.
                bool wind=width>.6f;
                Color edge=wind?orchid:ember;
                Quad(from-side,from+side,to+side,to-side,Alpha(wind?dusk:wine,.36f+t*.30f));
                Stripe(from+side,to+side,side.normalized*.021f,Alpha(edge,.57f+t*.40f));
                Stripe(from-side,to-side,side.normalized*.021f,Alpha(edge,.57f+t*.40f));
                int cues=wind?3:2;
                for(int i=0;i<cues;i++)
                {
                    var tip=from+dir*(length*(i+.12f+.76f*t)/cues);
                    if(wind)Chevron(tip,dir,.23f,Color.Lerp(orchid,pearl,t));
                    else Inlay(tip,dir*.22f,side*.9f,gold);
                }
                return;
            }
            Quad(from - side, from + side, to + side, to - side, Alpha(scarlet, .38f + t * .34f));
            side *= .34f;
            Quad(from - side, from + side, to + side, to - side, Color.Lerp(ember, gold, t));
            int count = Mathf.Clamp(Mathf.CeilToInt(length / 2f), 1, 9);
            for (int i = 0; i < count; ++i)
            {
                var p = from + dir * (length * (i + .33f + .52f * t) / count);
                Chevron(p, dir, Mathf.Clamp(width * .85f, .14f, .30f), ivory);
            }
        }

        // Show direction at the escape lane before the sweep starts, including feints.
        public void Guide(Vector3 origin, Vector3 direction)
        {
            origin.y=.11f;
            for(int i=0;i<3;i++)
            {
                var tip=origin+direction*(.31f*i);
                Chevron(tip,direction,.24f,dark);
                Chevron(tip,direction,.17f,i==2?ivory:jade);
            }
        }

        // A compact countdown fits inside one 1.36-unit opening, clear of the beams.
        public void SlideGuide(Vector3 center, float side, float progress, float flash)
        {
            center.y=.115f;
            Vector3 dir=Vector3.forward*side;
            for(int i=0;i<3;i++)
            {
                float lit=Mathf.Clamp01(3f*progress-i);
                Vector3 tip=center+dir*((i-1)*.29f+.10f);
                float size=.17f+.035f*lit+.05f*flash;
                Chevron(tip,dir,size+.055f,dark);
                Chevron(tip,dir,size,Color.Lerp(Color.Lerp(jade,gold,lit),ivory,flash));
            }
        }

        // Keep the opening visible when the seal is taken before the cyclones arrive.
        public void GateCenter(Vector3 center)
        {
            center.y=.095f;
            Diamond(center,.25f,dark);
            Diamond(center,.18f,jade);
            Diamond(center,.075f,ivory);
        }

        public void Seal(Vector3 center, float radius, float progress)
        {
            center.y = .095f;
            float t = Mathf.Clamp01(progress);
            if(GraphicsEffectsSettings.IsHigh)
            {
                Halo(center,1.42f*radius,Alpha(jade,.70f));
                Ring(center,0,radius,dark);
                Bezel(center,radius,Time.time*1.8f,true);
                Ring(center,.57f*radius,.65f*radius,cyan);
                Ring(center,.57f*radius,.65f*radius,gold,t);
                Diamond(center,.46f*radius,jade);
                Diamond(center,.30f*radius,dark);
                Diamond(center,.20f*radius,ivory);
                return;
            }
            Ring(center, 0, radius, Alpha(dark, .92f));
            Ring(center, .88f * radius, radius, jade);
            Ring(center, .88f * radius, radius, gold, t);
            Ring(center, .71f * radius, .76f * radius, jade);
            Diamond(center, radius * .62f, gold);
            Diamond(center, radius * .49f, dark);
            Diamond(center, radius * .37f, jade);
            Diamond(center, radius * .17f, ivory);
            for (int i = 0; i < Sides; i += Sides / 4)
            {
                Vector3 ray = circle[i];
                Chevron(center + ray * (radius * (1.19f - .16f * t)), -ray, .25f * radius, ivory);
                Diamond(center + circle[i + Sides / 8] * (.77f * radius), .13f * radius, gold);
            }
        }

        public void End()
        {
            if (!view) return;
            view.enabled = points.Count > 0;
            if (!view.enabled) return;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        public void Dispose()
        {
            if (view) Object.Destroy(view.gameObject);
            if (mesh) Object.Destroy(mesh);
            if (ink) Object.Destroy(ink);
        }
    }
}


