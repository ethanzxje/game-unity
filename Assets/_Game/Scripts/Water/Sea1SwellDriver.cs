using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>Uploads the same authored wave terms to the GPU and the plain WaterSource query. Sea1 only.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class Sea1SwellDriver : MonoBehaviour
    {
        private static readonly int Active = Shader.PropertyToID("_Sea1SwellActive");
        private static readonly int TermsA = Shader.PropertyToID("_Sea1SwellA");
        private static readonly int TermsB = Shader.PropertyToID("_Sea1SwellB");
        private static readonly int Boat = Shader.PropertyToID("_Sea1SwellBoat");
        private static readonly int View = Shader.PropertyToID("_Sea1SwellView");
        private static readonly int BoatVelocity = Shader.PropertyToID("_Sea1SwellBoatVelocity");
        private static readonly int RockAmplitude = Shader.PropertyToID("_Sea1RockAmplitude");
        private static readonly int ShoreRect = Shader.PropertyToID("_Sea1ShoreRect");

        [SerializeField] private Sea1SwellProfile profile;
        [SerializeField] private Transform centre;
        [SerializeField] private Texture2D rockAmplitude;
        [SerializeField] private Vector4 shoreRect;
        private Sea1SwellField field;
        private Vector2 lastBoat;
        private bool hasBoat;

        public Sea1SwellField Field
        {
            get
            {
                if (field == null && profile != null)
                {
                    field = new Sea1SwellField(profile.Terms());
                }
                return field;
            }
        }

        public void Configure(Sea1SwellProfile value, Transform boat)
        {
            profile = value;
            centre = boat;
            field = null;
        }

        public void SetShore(Texture2D amplitude, float origin, float inverseSize)
        {
            rockAmplitude = amplitude;
            shoreRect = new Vector4(origin, origin, inverseSize, .5f / amplitude.width);
        }

        public float AmplitudeAt(float x, float z)
        {
            if (rockAmplitude == null) return 1f;
            // GetPixelBilinear centres texel zero at UV 0, the GPU at half a texel.
            return rockAmplitude.GetPixelBilinear((x - shoreRect.x) * shoreRect.z - shoreRect.w,
                (z - shoreRect.y) * shoreRect.z - shoreRect.w).r;
        }

        public void SetView(Vector3 p)
        {
            // Called by the shared radial surface applier after it resolves the live eye position.
            Field?.SetView(new Vector2(p.x,p.z));
            Shader.SetGlobalVector(View,new Vector4(p.x,p.z,0f,0f));
        }

        private void OnEnable()
        {
            if (profile == null || centre == null)
            {
                return;
            }
            WaveTerm[] terms = profile.Terms();
            var a = new Vector4[Sea1SwellProfile.Count];
            var b = new Vector4[Sea1SwellProfile.Count];
            for (int i = 0; i < a.Length; i++)
            {
                a[i] = terms[i].PackA();
                b[i] = terms[i].PackB();
            }
            Shader.SetGlobalVectorArray(TermsA,a);
            Shader.SetGlobalVectorArray(TermsB,b);
            Shader.SetGlobalTexture(RockAmplitude, rockAmplitude != null ? rockAmplitude : Texture2D.whiteTexture);
            Shader.SetGlobalVector(ShoreRect, shoreRect);
            Shader.SetGlobalFloat(Active,1f);
            hasBoat = false;
            PushBoat();
            SetView(centre.position);
        }

        private void LateUpdate() => PushBoat();

        private void PushBoat()
        {
            if (centre == null || Field == null)
            {
                return;
            }
            Vector3 p = centre.position;
            var at = new Vector2(p.x,p.z);
            Vector2 speed = hasBoat && Time.deltaTime > .001f ? (at-lastBoat)/Time.deltaTime : Vector2.zero;
            Field.SetBoat(at,speed);
            Shader.SetGlobalVector(Boat,new Vector4(at.x,at.y,Sea1SwellProfile.ProtectFrom,Sea1SwellProfile.ProtectThrough));
            Shader.SetGlobalVector(BoatVelocity,new Vector4(speed.x,speed.y,0f,0f));
            lastBoat = at;
            hasBoat = true;
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(Active,0f);
            Shader.SetGlobalTexture(RockAmplitude, Texture2D.whiteTexture);
            Shader.SetGlobalVector(BoatVelocity,Vector4.zero);
        }
    }
}
