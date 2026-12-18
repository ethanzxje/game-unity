using System;
using MyVrGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.Environment
{
    /// <summary>Sea1-only coastal sightings. Authored world paths, one bounded group, no colliders or runtime probes.</summary>
    public sealed class Sea1Wildlife : MonoBehaviour
    {
        public const int MaxBirds = 5;
        private const float PerchBodyY = .218f;
        private static readonly int Wing = Shader.PropertyToID("_GullWing");

        [SerializeField] private CoastalWildlifeWindow window;
        [SerializeField] private Mesh gullMesh, ternMesh, cormorantMesh, perchedGullMesh;
        [SerializeField] private Material gullMaterial;
        [SerializeField] private Transform[] perches;
        [SerializeField] private Vector4[] flightKeepouts;
        [SerializeField] private float seaLevel;
        [SerializeField] private int captureSeed;

        private readonly struct Bird
        {
            public readonly Vector3 Offset;
            public readonly float Lag, Span, Phase, Period;
            public Bird(Vector3 offset,float lag,float span,float phase,float period)
            { Offset=offset; Lag=lag; Span=span; Phase=phase; Period=period; }
        }

        private readonly Bird[] birds = new Bird[MaxBirds];
        private readonly MeshRenderer[] pool = new MeshRenderer[MaxBirds];
        private readonly MeshFilter[] models = new MeshFilter[MaxBirds];
        private readonly MaterialPropertyBlock[] wingData = new MaterialPropertyBlock[MaxBirds];
        private WildlifeRhythm rhythm;
        private WildlifeRandom random;
        private WildlifeEvent flight, pending;
        private const float FlightRate = 0.75f;
        private float time, nextBird, birdStart, pendingUntil, halfFlight, arc, transit, rest, exit;
        private Vector3 flightCentre, across, along, entry, landFrom, platformFacing, exitHeading;
        private Transform selectedPerch;
        private bool flying, pendingChosen, touched;
        private int lastSide, lastKind, lastPerch = -1;

        public int SessionSeed { get; private set; }
        public int BirdEvents { get; private set; }
        public int Landings { get; private set; }
        public int BirdSide { get; private set; }
        public int BirdKind => flying ? flight.Kind : -1;
        public bool Perched { get; private set; }
        public int CurrentBirdCount => flying ? flight.Count : 0;
        public float Elapsed => time;
        public float NextBirdTime => nextBird;
        public Vector3 FlightCentre => flightCentre;
        public Transform ContactPerch => selectedPerch;
        public Transform LeadBird => pool[0] ? pool[0].transform : null;

        private void Awake()
        {
            for (int i=0;i<pool.Length;i++)
            {
                var go=new GameObject("Coastal bird " + (i+1));
                go.transform.SetParent(transform,false);
                models[i]=go.AddComponent<MeshFilter>();
                var r=go.AddComponent<MeshRenderer>();
                r.sharedMaterial=gullMaterial;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.receiveShadows=false;
                r.lightProbeUsage=LightProbeUsage.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.enabled=false;
                pool[i]=r;
                wingData[i]=new MaterialPropertyBlock();
            }
        }

        private void OnEnable() => StartSequence(captureSeed!=0 ? captureSeed : Guid.NewGuid().GetHashCode());

        public void StartSequence(int seed)
        {
            SessionSeed=seed; rhythm=new WildlifeRhythm(seed); random=new WildlifeRandom(seed ^ 0x81B1933);
            time=0f; nextBird=rhythm.FirstDelay(); lastSide=0; lastKind=-1; lastPerch=-1; pendingChosen=false;
            Landings=BirdEvents=0;
            Clear();
        }

        private void Clear()
        {
            flying=Perched=false;
            selectedPerch=null;
            for(int i=0;i<pool.Length;i++) if(pool[i]!=null)pool[i].enabled=false;
        }

        private void OnDisable() => Clear();
        private void LateUpdate() => Advance(Time.deltaTime);

        private void Advance(float delta)
        {
            if(window==null) return;
            time+=delta;
            if(!flying && time>=nextBird) StartFlight();
            if(!flying)return;
            float age=(time-birdStart)*FlightRate;
            if(flight.Kind==WildlifeRhythm.Landing) AnimatePerch(age);
            else AnimatePass(age);
        }

        private void StartFlight()
        {
            if(!window.Available || !window.TryView(out CoastalView view))
            {
                nextBird=time+random.Range(1.7f,3.4f); return;
            }
            bool perchReady=false;
            if(!pendingChosen)
            {
                pending=rhythm.Next(); if(pending.Kind==lastKind)pending=rhythm.Next();
                pendingChosen=true; pendingUntil=time+8.4f;
                // A natural opening on the route can get the first perch, but never summon it off-screen.
                if(BirdEvents>0 && Landings==0 && lastKind!=WildlifeRhythm.Landing && PlanPerch(view))
                {
                    pending=new WildlifeEvent(WildlifeRhythm.Landing,1,pending.Seconds,pending.QuietAfter);
                    perchReady=true;
                }
            }
            if(pending.Kind==WildlifeRhythm.Landing)
            {
                if(!perchReady && !PlanPerch(view))
                {
                    // A real turn of the head or rowing speed can briefly hide the rocks. Defer instead of teleporting
                    // a gull there or permanently wasting the first eligible rocky approach.
                    if(time<pendingUntil) { nextBird=time+random.Range(1.7f,3.0f);return; }
                    pending=new WildlifeEvent(lastKind==WildlifeRhythm.GullSoar?WildlifeRhythm.Tern:WildlifeRhythm.GullSoar,2,pending.Seconds,pending.QuietAfter);
                    if(!PlanPass(view,pending.Kind)) {nextBird=time+random.Range(2.1f,4.4f);return;}
                }
            }
            else if(!PlanPass(view,pending.Kind)) {nextBird=time+random.Range(2.1f,4.4f);return;}

            flight=pending;
            Mesh chosen=flight.Kind==WildlifeRhythm.Tern ? ternMesh : flight.Kind==WildlifeRhythm.Cormorant ? cormorantMesh : gullMesh;
            if(chosen==null) {nextBird=float.PositiveInfinity;return;}
            for(int i=0;i<flight.Count;i++)
            {
                // Loose, individual beats and paths; different pitch/bank, never a single synchronized rig.
                Vector3 offset=along*((i-(flight.Count-1)*.5f)*1.28f+random.Range(-.29f,.29f))+
                    across*random.Range(-1.22f,1.22f)+Vector3.up*random.Range(-.43f,.56f);
                birds[i]=new Bird(offset,random.Range(-.035f,.035f),random.Range(.87f,1.09f),
                    random.Range(0f,1f),random.Range(2.2f,4.9f));
                models[i].sharedMesh=chosen;
            }
            birdStart=time; pendingChosen=false; flying=true; touched=false;
            lastSide=BirdSide; lastKind=flight.Kind;
            BirdEvents++;
            // Once the gull settles, a small (often peripheral) grounded silhouette need not block a far breach.
            window.Reserve(transit/FlightRate+1.05f);
        }

        private bool PlanPass(CoastalView view,int kind)
        {
            selectedPerch=null;
            int preferred=lastSide==0 ? (random.Index(2)==0?-1:1) : random.Index(5)==0 ? lastSide : -lastSide;
            for(int i=0;i<9;i++)
            {
                int side=i<5?preferred:-preferred;
                float y=kind==WildlifeRhythm.Tern?random.Range(1.8f,3.45f):
                    kind==WildlifeRhythm.Cormorant?random.Range(2.35f,4.0f):
                    kind==WildlifeRhythm.GullSoar?random.Range(5.3f,8.3f):random.Range(3.3f,5.9f);
                var p=view.LeftRightPoint(random.Range(25f,39f),random.Range(6.0f,13.1f)*side,seaLevel+y);
                p.y=SafeAltitude(p,flightKeepouts);
                if(!view.InFrontAndVisible(p,22f,53f,.13f)||!view.ClearSight(p))continue;
                var axis=(Quaternion.AngleAxis(random.Range(-13f,13f),Vector3.up)*view.Right)*-side;
                float span=46f+random.Range(0,8f);
                // The first bird is genuinely outside the initial visible view; position is not camera-relative once chosen.
                var a=p-axis*span;var b=p+axis*span;
                if(view.Visible(a,-.08f) || view.Visible(b,-.08f))continue;
                flightCentre=p; across=axis; along=Vector3.Cross(across,Vector3.up);
                halfFlight=span; arc=random.Range(1.9f,4.1f);
                transit=(span*2f)/(kind==WildlifeRhythm.Tern?random.Range(9.4f,11.2f):
                    kind==WildlifeRhythm.Cormorant?random.Range(8.3f,9.7f):random.Range(6.1f,8.45f));
                BirdSide=side;
                return true;
            }
            return false;

        }

        private bool PlanPerch(CoastalView view)
        {
            if(perchedGullMesh==null || perches==null)return false;
            float best=float.NegativeInfinity;
            int chosen=-1;
            Vector3 from=default;
            for(int i=0;i<perches.Length;i++)
            {
                var p=perches[i];if(p==null)continue;
                var point=p.position+Vector3.up*PerchBodyY;
                if(!view.InFrontAndVisible(point,19f,63f,.09f)||!view.ClearSight(point))continue;
                float s=Vector3.Dot(point-view.Boat,view.Right)>0?1f:-1f;
                Vector3 start=default;bool safe=false;
                for(int j=0;j<4;j++)
                {
                    start=point+view.Right*s*(44f+12f*j)+view.Forward*random.Range(-4f,7f)+Vector3.up*(3.7f+2.5f*j);
                    if(!view.Visible(start,-.08f)){safe=true;break;}
                }
                if(!safe)continue;
                float score=random.Range(0,8f)+(i!=lastPerch?5f:0f)+(s!=lastSide?2f:0f)-
                    .22f*Mathf.Abs(Vector3.Distance(view.Boat,point)-34f);
                if(score<=best)continue;
                best=score; chosen=i; from=start;
            }
            if(chosen<0)return false;
            lastPerch=chosen; selectedPerch=perches[chosen]; flightCentre=selectedPerch.position;
            Vector3 pointAt=flightCentre;
            platformFacing=Vector3.ProjectOnPlane(pointAt-from,Vector3.up).normalized;
            entry=from; landFrom=pointAt-platformFacing*6.0f+Vector3.up*4.2f;
            exitHeading=Vector3.zero;
            transit=random.Range(6.1f,7.7f); rest=random.Range(3.4f,6.85f)*FlightRate; exit=random.Range(4.1f,5.15f);
            BirdSide=Vector3.Dot(pointAt-view.Boat,view.Right)>0?1:-1;
            return true;
        }

        private void AnimatePass(float age)
        {
            float fraction=age/transit;
            if(fraction>1f && (fraction>1.52f || !StillVisible()))
            { StopFlight(); return; }
            for(int i=0;i<flight.Count;i++)
            {
                var b=birds[i];
                float u=fraction+b.Lag;
                float sweep=2f*u-1f;
                float phase=b.Phase*6.2832f;
                Vector2 mid=Bend(flight.Kind,u,phase);
                Vector2 inc=Bend(flight.Kind,u+.012f,phase)-Bend(flight.Kind,u-.012f,phase);
                float ageWave=Mathf.Sin(age*.83f+phase);
                Vector3 p=flightCentre+across*(sweep*halfFlight)+along*(mid.x*arc)+b.Offset;
                p.y=SafeAltitude(p+Vector3.up*mid.y,flightKeepouts);
                Vector3 dir=across*(.048f*halfFlight)+along*(arc*inc.x)+Vector3.up*inc.y;
                float bank=Mathf.Clamp(mid.x*(-12.2f)+ageWave*3.8f,-26f,26f);
                float breath=(age/b.Period+b.Phase)%1f;
                float burst=Smooth(.04f,.12f,breath)*(1f-Smooth(.37f,.48f,breath));
                float hz=flight.Kind==WildlifeRhythm.Tern?3.9f:flight.Kind==WildlifeRhythm.Cormorant?3.14f:2.15f;
                float strength=flight.Kind==WildlifeRhythm.Tern?.52f:flight.Kind==WildlifeRhythm.Cormorant?.38f:.57f;
                if(flight.Kind==WildlifeRhythm.GullSoar)burst*=.42f;
                if(flight.Kind==WildlifeRhythm.Cormorant)burst=.48f+.44f*burst;
                float flap=.105f+.061f*ageWave+Mathf.Sin((age*hz+b.Phase)*6.283185f)*strength*burst;
                Pose(i,p,dir,bank,b.Span,flap,burst*.17f,0f);
            }
        }

        private void AnimatePerch(float age)
        {
            const float approachEnd=.71f;
            Vector3 feet=selectedPerch.position;
            if(age >= transit + rest - .74f && exitHeading == Vector3.zero)
                exitHeading = WildlifeRhythm.ExitHeading(feet - window.BoatPosition, platformFacing);
            if(age<transit)
            {
                float u=age/transit;
                Vector3 p,dir;
                if(u<approachEnd)
                {
                    float t=u/approachEnd;
                    p=Vector3.Lerp(entry,landFrom,t);
                    p.y=SafeAltitude(p,flightKeepouts);
                    dir=landFrom-entry;
                }
                else
                {
                    float t=(u-approachEnd)/(1f-approachEnd);
                    Vector3 target=feet+Vector3.up*PerchBodyY;
                    p=Curve(landFrom,landFrom+platformFacing*2f,target-platformFacing*.45f+Vector3.up*.22f,target,t);
                    dir=Vector3.Lerp(platformFacing+Vector3.down*.2f,platformFacing,t);
                }
                float folded=Smooth(.77f,1f,u);
                float brake=Mathf.Sin(age*14f)*(1f-folded)*.45f+.22f*Mathf.Sin(u*Mathf.PI);
                Pose(0,p,dir,4.5f*Mathf.Sin(u*3.3f),1f,brake,.15f,folded);
            }
            else if(age<transit+rest)
            {
                if(!touched){touched=true; Landings++;}
                Perched=true;
                models[0].sharedMesh=perchedGullMesh;
                float look=Mathf.Sin((age-transit)*.79f)*12f+Mathf.Sin((age-transit)*1.61f)*4f;
                Vector3 facing=Quaternion.AngleAxis(look,Vector3.up)*platformFacing;
                float turn=Smooth(transit+rest-.74f,transit+rest,age);
                if(turn>0f)
                    facing=Vector3.Slerp(facing,exitHeading,turn);
                Pose(0,feet,facing,0,1,0,0,0);
            }
            else
            {
                Perched=false;
                float seconds=age-(transit+rest);
                float u=seconds/exit;
                float fade=WildlifeRhythm.ExitFade(u);
                if(u>1f && (fade>=1f || !StillVisible())) {StopFlight();return;}
                Vector3 p=feet+Vector3.up*PerchBodyY+WildlifeRhythm.Departure(exitHeading,seconds,out Vector3 velocity);
                models[0].sharedMesh=gullMesh;
                float beat=1f-Smooth(.8f,1.6f,seconds);
                Pose(0,p,velocity,-8f*beat,1f,.10f+Mathf.Sin(age*18f)*.56f*beat,.19f*beat,1f-Smooth(0,.32f,seconds),fade);
            }
        }

        private bool StillVisible()
            =>window.TryView(out CoastalView v) && pool[0].enabled && v.Visible(pool[0].transform.position,.018f);

        private void Pose(int i,Vector3 p,Vector3 forward,float bank,float scale,float lift,float bend,float fold,float fade=0f)
        {
            var r=pool[i];
            var d=p-window.BoatPosition;
            r.enabled=d.x*d.x+d.z*d.z>14f*14f;
            if(!r.enabled)return;
            r.transform.SetPositionAndRotation(p,Quaternion.LookRotation(forward)*Quaternion.AngleAxis(bank,Vector3.forward));
            r.transform.localScale=Vector3.one*scale;
            wingData[i].SetVector(Wing,new Vector4(lift,bend,fade,fold));
            r.SetPropertyBlock(wingData[i]);
        }

        private void StopFlight()
        {
            nextBird=time+flight.QuietAfter;
            Clear();
        }

        public static float SafeAltitude(Vector3 p,Vector4[] keepouts)
        {
            float altitude=p.y;
            if(keepouts==null)return altitude;
            foreach(Vector4 o in keepouts)
            {
                float dx=p.x-o.x,dz=p.z-o.y;
                float d2=dx*dx+dz*dz,influence=o.z+6f;
                if(p.y>=o.w||d2>influence*influence)continue;
                altitude=Mathf.Max(altitude,Mathf.Lerp(p.y,o.w,1f-Smooth(o.z,influence,Mathf.Sqrt(d2))));
            }
            return altitude;
        }

        private static Vector2 Bend(int kind,float t,float phase)
        {
            if(kind==WildlifeRhythm.Tern)
                return new Vector2(Mathf.Sin(t*6.58f+phase)*.84f, -1.23f*Smooth(.26f,.47f,t)*(1f-Smooth(.52f,.73f,t))+.28f*Mathf.Sin(t*9.1f+phase));
            if(kind==WildlifeRhythm.Cormorant)
                return new Vector2(Mathf.Sin(t*2.6f)*.35f,.24f*Mathf.Sin(t*3.2f+phase));
            if(kind==WildlifeRhythm.GullSoar)
                return new Vector2(-Mathf.Cos(t*2.74f+.22f),1.76f*Mathf.Sin(t*2.85f-.38f)+.25f*Mathf.Sin(t*7f+phase));
            return new Vector2(Mathf.Sin(t*2.55f+phase*.20f)*.68f,.52f*Mathf.Sin(t*3.8f+phase));
        }

        private static Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
        {float u=1f-t;return u*u*u*a+3f*u*u*t*b+3f*u*t*t*c+t*t*t*d;}

        private static float Smooth(float a,float b,float v)
        {float t=Mathf.Clamp01((v-a)/(b-a));return t*t*(3f-2f*t);}
    }
}
