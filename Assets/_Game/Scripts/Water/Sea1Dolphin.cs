using System;
using UnityEngine;
using MyVrGame.Core;

namespace MyVrGame.Water
{
    /// <summary>A single distant dolphin at a time, with up to three separated, visible route beats.</summary>
    public sealed class Sea1Dolphin : MonoBehaviour
    {
        [SerializeField] private CoastalWildlifeWindow window;
        [SerializeField] private WaterSource water;
        [SerializeField] private WaterRipples ripples;
        [SerializeField] private MeshRenderer animal;
        [SerializeField] private ParticleSystem spray;
        [SerializeField] private Vector4[] waterKeepouts;
        public const float MinDistance=23f, MaxDistance=56f;
        public const int MaxEncounters=3;
        private static readonly int Tail = Shader.PropertyToID("_DolphinTail");
        private MaterialPropertyBlock pose;
        private bool jumping, entered, left;
        private int spentStages, lastSide;
        private float elapsed, eventAt, duration, thrown, finalAngle, height, pace;
        private Vector3 centre, heading;
        private float lastNose;
        private uint bits;
        public int JumpCount { get; private set; }
        public int SplashCount { get; private set; }
        public int Side { get; private set; }
        public float BeginsAt => eventAt;
        public float Elapsed => elapsed;
        public bool Jumping => jumping;
        public Vector3 Centre => centre;
        public Transform Animal => animal!=null?animal.transform:null;

        private void Awake() => pose=new MaterialPropertyBlock();

        private void OnEnable() => ResetVisit(Guid.NewGuid().GetHashCode());

        public void ResetVisit(int seed)
        {
            bits=unchecked((uint)seed*747796405u)+2891336453u;
            elapsed=0f;
            spentStages=0;
            JumpCount=SplashCount=0;
            lastSide=Side=0;
            jumping=left=entered=false;
            eventAt=Range(10.5f,17.8f);
            if(animal!=null)animal.enabled=false;
            if(spray!=null)spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private float Range(float min,float max)
        {
            bits=unchecked(bits*747796405u+2891336453u);
            uint w=unchecked(((bits >> ((int)(bits >> 28)+4)) ^ bits)*277803737u);
            return Mathf.Lerp(min,max,((w ^ (w>>22))>>8)/16777216f);
        }

        private void OnDisable()
        {
            jumping=false;
            if(animal!=null)animal.enabled=false;
        }

        private void Update() => Advance(Time.deltaTime);

        private void Advance(float deltaTime)
        {
            elapsed+=deltaTime;
            if(!jumping && window!=null && JumpCount<MaxEncounters && elapsed>=eventAt &&
                window.Available && water!=null && water.Query!=null && animal!=null)
            {
                float progress=window.Progress;
                int phase=progress<27f?0:progress<59f?1:2;
                int mask=1<<phase;
                if(progress<94f && (spentStages&mask)==0)
                {
                    if(window.TryView(out CoastalView view) && Plan(view))
                    {
                        spentStages|=mask;
                        window.Reserve(duration+2.15f);
                        jumping=true; entered=left=false; thrown=elapsed; JumpCount++; lastNose=-.7f;
                        eventAt=elapsed+Range(18f,30f);
                    }
                    else eventAt=elapsed+Range(2.4f,5.2f);
                }
            }
            if(!jumping)return;
            float u=(elapsed-thrown)/duration;
            if(u>1.10f)
            {
                jumping=false;
                animal.enabled=false;
                return;
            }

            Vector3 p0=centre+heading*((u-.5f)*pace*duration);
            float t=WaterTime.Wrap(Time.timeAsDouble);
            WaterQuery query=water.Query;
            if(query==null)return;
            query.Sample(p0.x,p0.z,t,out WaterPoint surface);
            p0.y=surface.SurfaceY+ArcHeight(u,height);
            float vy=(height*4f*(1f-2f*u)-.18f)/duration;
            var facing=heading*pace+Vector3.up*vy;
            float roll=Mathf.Sin(Mathf.PI*Mathf.Clamp01(u))*finalAngle;
            Quaternion q=Quaternion.LookRotation(facing)*Quaternion.AngleAxis(roll,Vector3.forward);
            animal.transform.SetPositionAndRotation(p0,q);
            pose.SetFloat(Tail,.081f*Mathf.Sin(u*6.283f+.28f)+.105f*Mathf.SmoothStep(0f,1f,Mathf.Clamp01((u-.47f)*3.3f)));
            animal.SetPropertyBlock(pose);
            Vector3 separation=p0-window.BoatPosition;
            animal.enabled=separation.x*separation.x+separation.z*separation.z>19f*19f;

            Vector3 nose=p0+q*new Vector3(0f,-.015f,1.26f);
            query.Sample(nose.x,nose.z,t,out WaterPoint noseWater);
            float above=nose.y-noseWater.SurfaceY;
            if(!left && above>=0f)
            {
                left=true;
                Splash(nose,noseWater.SurfaceY,false);
            }
            if(left && !entered && u>.5f && above<=0f && lastNose>0f)
            {
                entered=true;
                Splash(nose,noseWater.SurfaceY,true);
            }
            lastNose=above;
        }

        private bool Plan(CoastalView view)
        {
            int prefer=lastSide==0 || Range(0,1)<.30f ? (Range(0,1)<.5f?-1:1) : -lastSide;
            for(int i=0;i<15;i++)
            {
                int side=i<8?prefer:-prefer;
                bool nearTower=window.Progress>=59f;
                Vector3 p=view.LeftRightPoint(Range(26f,nearTower?40f:46f),
                    Range(nearTower?12f:7.7f,nearTower?24.5f:17f)*side,water.LevelY+1.02f);
                if(!view.InFrontAndVisible(p,MinDistance,MaxDistance,.115f) || !view.ClearSight(p))continue;
                Vector3 axis=(view.Right*side*Range(.8f,1.12f)+view.Forward*Range(-.24f,.26f)).normalized;
                Vector3 atEntry=p-axis*4.85f, atExit=p+axis*4.85f;
                if(!view.InFrontAndVisible(atEntry,MinDistance,MaxDistance,.036f) ||
                    !view.InFrontAndVisible(atExit,MinDistance,MaxDistance,.036f) ||
                    !OpenWater(p) || !OpenWater(atEntry) || !OpenWater(atExit))continue;
                centre=p;
                heading=axis;
                Side=lastSide=side;
                duration=Range(1.42f,1.67f);
                height=Range(1.93f,2.21f);
                pace=Range(5.35f,6.38f);
                finalAngle=Range(7f,14f)*side;
                return true;
            }
            return false;
        }

        private bool OpenWater(Vector3 point)
        {
            if(waterKeepouts==null)return true;
            foreach(Vector4 area in waterKeepouts)
            {
                float dx=point.x-area.x,dz=point.z-area.y;
                if(dx*dx+dz*dz<area.z*area.z)return false;
            }
            return true;
        }

        public static float ArcHeight(float u,float height) => 4f*height*u*(1f-u)-.91f-.18f*u;

        private void Splash(Vector3 location,float heightY,bool landing)
        {
            SplashCount++;
            location.y=heightY+.035f;
            var axis=new Vector2(heading.x,heading.z);
            if(ripples!=null && ripples.Field!=null)
            {
                var field=ripples.Field;
                field.SpawnTrace(location.x,location.z,Time.time,landing?.62f:.38f,landing?1.25f:.9f,
                    landing?1.48f:1.05f,landing?.85f:.52f,Time.frameCount,axis,landing?1.55f:1.44f,
                    RippleField.TraceKind.Impact,axis*.22f);
            }
            if(spray==null)return;
            Vector3 right=Vector3.Cross(Vector3.up,heading);
            int count=landing?24:11;
            for(int i=0;i<count;i++)
            {
                float j=(i+.5f)/count, fan=(j-.45f)*2f;
                float a=Mathf.Sin(i*2.399963f+Side);
                float h=1f-j*.61f;
                var parameters=new ParticleSystem.EmitParams
                {
                    position=location+right*(.24f*fan)+heading*(.21f*a),
                    velocity=heading*((landing?.98f:.48f)+.76f*a)+right*(fan*(landing?2.1f:1f))+
                        Vector3.up*((landing?2.5f:1.43f)*h+.54f*Mathf.Abs(a)),
                    startSize=(landing?.12f:.079f)+.057f*Mathf.Abs(a),
                    startLifetime=(landing?.52f:.32f)+.18f*h,
                    startColor=new Color(.85f,.94f,.92f,landing?.85f:.63f)
                };
                spray.Emit(parameters,1);
            }
        }
    }
}
