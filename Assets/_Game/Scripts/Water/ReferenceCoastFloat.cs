using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>Scenic floating props use the same water surface as the oars. No colliders or forces.</summary>
    public sealed class ReferenceCoastFloat : MonoBehaviour
    {
        [SerializeField] private WaterSource source;
        [SerializeField] private float height, rollGain;
        [SerializeField] private Vector3 drift;
        private Pose rest;

        public void Configure(WaterSource water,float above,float tilt,Vector3 travel)
        { source=water;height=above;rollGain=tilt;drift=travel; }

        private void Awake() => rest=new Pose(transform.position,transform.rotation);

        private void LateUpdate()
        {
            if(source==null || source.Query==null)return;
            float t=WaterTime.Wrap(Time.timeAsDouble);
            Vector3 p=rest.position+drift*Mathf.Sin(t*.027f);
            source.Query.Sample(p.x,p.z,t,out WaterPoint w);
            p.y=w.SurfaceY+height;
            var up=Vector3.Slerp(Vector3.up,w.Normal,rollGain);
            var forward=Vector3.ProjectOnPlane(rest.rotation*Vector3.forward,up);
            transform.SetPositionAndRotation(p,Quaternion.LookRotation(forward,up));
        }
    }
}
