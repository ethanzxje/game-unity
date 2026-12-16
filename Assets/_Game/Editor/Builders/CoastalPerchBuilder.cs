using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Sample only real top-facing render triangles in both LODs. No runtime raycast or collision proxy.</summary>
    public static class CoastalPerchBuilder
    {
        private readonly struct Face
        {
            public readonly Vector3 A,B,C;
            public Face(Vector3 a,Vector3 b,Vector3 c) { A=a;B=b;C=c; }
        }

        public static List<Transform> Build(Transform world,Transform parent,StringBuilder log)
        {
            var result=new List<Transform>();
            var candidates=new List<Transform>();
            foreach(string name in Quest3ArtBuilder.SeaRocks)candidates.Add(world.Find(name));
            var set=world.Find("ReferenceCoast");
            if(set!=null)
            {
                candidates.Add(set.Find("Conifer headland and open arch"));
                candidates.Add(set.Find("Keeper headland"));
            }
            foreach(Transform rock in candidates)
            {
                if(rock==null)continue;
                string name=rock.name;
                var group=rock.GetComponentInChildren<LODGroup>(true);
                var lod=group!=null?group.GetLODs():null;
                if(lod==null||lod.Length<2)continue;
                string only=name=="Conifer headland and open arch"?"TidalArch":name=="Keeper headland"?"LayeredRock":null;
                var fine=Gather(lod[0].renderers,out Bounds extent,only);
                var coarse=Gather(lod[1].renderers,out _,only);
                if(fine.Count==0||coarse.Count==0)continue;
                Vector3 best=default;
                float score=float.NegativeInfinity;
                for(float x=extent.center.x-3.15f;x<=extent.center.x+3.16f;x+=.22f)
                for(float z=extent.center.z-3.15f;z<=extent.center.z+3.16f;z+=.22f)
                {
                    if(!Stable(fine,coarse,x,z,out float y) || y<extent.max.y-.88f)continue;
                    float quality=y-.065f*Vector2.Distance(new Vector2(x,z),new Vector2(extent.center.x,extent.center.z));
                    if(quality<=score)continue;
                    score=quality;best=new Vector3(x,y+.008f,z);
                }
                if(float.IsNegativeInfinity(score))continue;
                var anchor=new GameObject(name+" real rock perch").transform;
                anchor.SetParent(parent,false);
                anchor.position=best;
                result.Add(anchor);
                log.AppendLine($"Gull perch {name}: {best:F3}, checked a 22 cm stance against both rendered LODs.");
            }
            return result;
        }

        private static bool Stable(List<Face> fine,List<Face> coarse,float x,float z,out float height)
        {
            height=Highest(fine,x,z);
            if(float.IsNegativeInfinity(height))return false;
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI*.25f;
                float a=x+.105f*Mathf.Cos(angle), b=z+.105f*Mathf.Sin(angle);
                if(Mathf.Abs(Highest(fine,a,b)-height)>.028f || Mathf.Abs(Highest(coarse,a,b)-height)>.075f)
                    return false;
            }
            return true;
        }

        private static List<Face> Gather(Renderer[] renderers,out Bounds extent,string only)
        {
            var result=new List<Face>();
            extent=default;bool first=true;
            foreach(Renderer r in renderers)
            {
                if(r==null||only!=null&&!r.name.Contains(only)||!r.TryGetComponent(out MeshFilter filter)||filter.sharedMesh==null)continue;
                Mesh m=filter.sharedMesh;
                if(first){extent=r.bounds;first=false;}else extent.Encapsulate(r.bounds);
                var pts=m.vertices;
                var tri=m.triangles;
                for(int i=0;i<pts.Length;i++)pts[i]=r.transform.TransformPoint(pts[i]);
                for(int i=0;i<tri.Length;i+=3)
                {
                    Vector3 a=pts[tri[i]],b=pts[tri[i+1]],c=pts[tri[i+2]];
                    Vector3 n=Vector3.Cross(b-a,c-a);
                    if(n.y<=0.001f||n.y<.86f*n.magnitude)continue;
                    result.Add(new Face(a,b,c));
                }
            }
            return result;
        }

        private static float Highest(List<Face> faces,float x,float z)
        {
            float highest=float.NegativeInfinity;
            foreach(Face f in faces)
            {
                var a=f.A;var b=f.B-a;var c=f.C-a;
                float d=b.x*c.z-b.z*c.x;
                if(Mathf.Abs(d)<.00001f)continue;
                float u=((x-a.x)*c.z-(z-a.z)*c.x)/d;
                if(u<0f||u>1f)continue;
                float v=(b.x*(z-a.z)-b.z*(x-a.x))/d;
                if(v>=0f && u+v<=1f)highest=Mathf.Max(highest,a.y+u*b.y+v*c.y);
            }
            return highest;
        }
    }
}
