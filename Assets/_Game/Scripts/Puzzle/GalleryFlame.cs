using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>Driven by the existing final puzzle flame. The light's energy is local, not global exposure.</summary>
    public sealed class GalleryFlame : MonoBehaviour
    {
        [SerializeField] private Light wickLamp;
        private static readonly int LightOrigin = Shader.PropertyToID("_GalleryWick");
        private float age;
        private float seed;
        public float CurrentEnergy { get; private set; }

        private void OnEnable()
        {
            seed=(GetInstanceID()&255)*.147f;
            age=0;
            if(wickLamp!=null)wickLamp.enabled=true;
            Apply(.07f);
        }
        private void LateUpdate()
        {
            age+=Time.deltaTime;
            float fade=Mathf.SmoothStep(.07f,1f,Mathf.Clamp01(age/.42f));
            float brief=1f+.16f*(1f-Mathf.Clamp01(age/1.16f))*Mathf.Clamp01(age/.25f);
            float breath=.985f+Mathf.Sin(age*6.13f+seed)*.023f+Mathf.Sin(age*11.27f+seed*.71f)*.017f+
                Mathf.Sin(age*23.9f+seed*1.20f)*.011f;
            Apply(fade*brief*breath);
        }
        private void Apply(float energy)
        {
            CurrentEnergy=energy;
            Vector3 p=transform.position+Vector3.up*.045f;
            Shader.SetGlobalVector(LightOrigin,new Vector4(p.x,p.y,p.z,energy));
            if(wickLamp!=null)wickLamp.intensity=2.35f*energy;
        }
        private void OnDisable()
        {
            Shader.SetGlobalVector(LightOrigin,Vector4.zero);
            CurrentEnergy=0;
            if(wickLamp!=null)wickLamp.enabled=false;
        }
    }
}

