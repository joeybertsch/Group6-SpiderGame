using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BathWater : MonoBehaviour
{
    const int X=145, Z=57;
    const float dx=.5f;
    readonly Vector3[] vertices=new Vector3[X*Z];
    readonly float[] velocity=new float[X*Z];
    Mesh mesh;
    float drip;

    public bool rectangular;

    float HalfWidth(float z)
    {
        return rectangular ? 36f : 36f - Mathf.Max(0,Mathf.Abs(z)-10f);
    }

    void Awake()
    {
        mesh=new Mesh { name="Bath wave grid" };
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh=mesh;
        int[] indices=new int[6*(X-1)*(Z-1)];
        int t=0;
        for(int z=0;z<Z;z++)
        for(int x=0;x<X;x++)
        {
            int k=z*X+x;
            float u=x*dx-36, v=z*dx-14;
            float end=HalfWidth(v);
            vertices[k]=new Vector3(u*end/36,0,v);
            if(x==X-1 || z==Z-1) continue;
            indices[t++]=k; indices[t++]=k+X; indices[t++]=k+1;
            indices[t++]=k+1; indices[t++]=k+X; indices[t++]=k+X+1;
        }
        mesh.vertices=vertices;
        mesh.triangles=indices;
        mesh.RecalculateNormals();
    }

    int Index(Vector3 local)
    {
        float end=HalfWidth(local.z);
        int x=Mathf.Clamp(Mathf.RoundToInt((local.x*36/Mathf.Max(1,end)+36)/dx),1,X-2);
        int z=Mathf.Clamp(Mathf.RoundToInt((local.z+14)/dx),1,Z-2);
        return z*X+x;
    }

    public bool Submerged(Vector3 point)
    {
        Vector3 q=transform.InverseTransformPoint(point);
        return Mathf.Abs(q.z)<=14 && Mathf.Abs(q.x)<=HalfWidth(q.z) && q.y<=vertices[Index(q)].y;
    }

    public void Splash(Vector3 point)
    {
        velocity[Index(transform.InverseTransformPoint(point))]-=5;
    }

    void FixedUpdate()
    {
        float dt=Mathf.Min(.024f,Time.fixedDeltaTime);
        drip-=dt;
        if(drip<=0) { velocity[28*X+5]-=3; drip=1.15f; }
        for(int z=1;z<Z-1;z++)
        for(int x=1;x<X-1;x++)
        {
            int k=z*X+x;
            float lap=vertices[k-1].y+vertices[k+1].y+vertices[k-X].y+vertices[k+X].y-4*vertices[k].y;
            velocity[k]=(velocity[k]+400*lap*dt)*Mathf.Exp(-.5f*dt);
        }
        for(int i=0;i<vertices.Length;i++) vertices[i].y+=velocity[i]*dt;
        mesh.vertices=vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    void OnDestroy() { if(mesh) Destroy(mesh); }
}
