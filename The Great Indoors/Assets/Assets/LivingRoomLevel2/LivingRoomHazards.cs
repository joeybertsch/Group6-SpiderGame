using System;
using System.Collections.Generic;
using UnityEngine;

// Attached to the existing Level2 scene. Never regenerates or moves the furniture.
[DefaultExecutionOrder(-100)]
public sealed class LivingRoomHazards : MonoBehaviour
{
    public Transform room;
    public Transform[] drinks, speakers;
    public Transform spiderModel, finishShelf;
    public RuntimeAnimatorController spiderAnimator;
    public bool enablePlaytestController = true;
    [Header("Spills (world units)")]
    [Range(0.7f, 1.8f)] public float spillSize = 1.15f;
    public float spillContactHeight = 0.32f;
    [Header("Speaker cycle (seconds)")]
    public float quietSeconds = 3f, warningSeconds = 1.0f, waveSeconds = 1.2f;
    public float waveRange = 19f, waveHalfAngle = 57f, waveThickness = 2.0f;
    public float waveHeight = 3.2f;
    public bool playBassSound = true;
    const string GeneratedName = "Level 2 hazard effects (generated)";
    GameObject generated;
    Material coffee, water, waveMaterial;
    readonly List<Spill> spills = new List<Spill>();
    readonly List<SpeakerWave> waves = new List<SpeakerWave>();
    LivingRoomTraversal traversal;
    SpiderLogic legacy;
    Transform player;
    float started;
    class Spill { public Mesh mesh; public Bounds bounds; public Vector3[] points; public int[] triangles; }
    class SpeakerWave {
        public Vector3 origin, direction; public float offset, surfaceY;
        public LineRenderer[] lines; public AudioSource audio; public bool fired;
    }

    void Start(){
        Generate(false);
        traversal = FindObjectOfType<LivingRoomTraversal>();
        legacy = FindObjectOfType<SpiderLogic>();
        if (traversal && traversal.enabled) player = traversal.transform;
        else if (legacy && legacy.enabled) player = legacy.transform;
        else if (enablePlaytestController) SetupPlayer();
        started = Time.time;
    }

    static bool TryBounds(Transform target, out Bounds b){
        b = new Bounds(); if (!target) return false;
        bool any = false;
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>(false)) {
            if (!r.enabled) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any;
    }
    bool IsProp(Transform t){
        if (spiderModel && (t == spiderModel || t.IsChildOf(spiderModel))) return true;
        foreach (Transform p in drinks) if (p && (t == p || t.IsChildOf(p))) return true;
        foreach (Transform p in speakers) if (p && (t == p || t.IsChildOf(p))) return true;
        return false;
    }
    // Preserve authored colliders; only supply missing colliders for imported meshes during Play.
    void AddMissingColliders(){
        if (!room) return;
        foreach (MeshFilter mf in room.GetComponentsInChildren<MeshFilter>(false)) {
            if (!mf.sharedMesh || !mf.GetComponent<MeshRenderer>() || IsProp(mf.transform)) continue;
            if (mf.GetComponent<Collider>()) continue;
            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
        }
        foreach (Transform t in drinks) AddPropColliders(t);
        foreach (Transform t in speakers) AddPropColliders(t);
        Physics.SyncTransforms();
    }
    static void AddPropColliders(Transform t){
        if (!t) return;
        foreach (MeshFilter mf in t.GetComponentsInChildren<MeshFilter>(false)){
            if (!mf.sharedMesh || mf.GetComponent<Collider>()) continue;
            var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh;
        }
    }
    bool FindSurface(Vector3 at, float referenceY, float above, float below, out RaycastHit chosen){
        chosen = new RaycastHit(); float best = float.PositiveInfinity;
        Vector3 start = new Vector3(at.x, referenceY + above, at.z);
        foreach (RaycastHit h in Physics.RaycastAll(start, Vector3.down, above + below, ~(1 << 2), QueryTriggerInteraction.Ignore)){
            if (!h.collider || h.normal.y < .65f || IsProp(h.collider.transform)) continue;
            if (!room || !h.collider.transform.IsChildOf(room)) continue;
            float d = Mathf.Abs(h.point.y - referenceY);
            if (d < best) { best = d; chosen = h; }
        }
        return chosen.collider != null;
    }
    bool FindDrinkSurface(Transform drink, Bounds b, out RaycastHit hit){
        hit = new RaycastHit(); float best = float.PositiveInfinity;
        // Some cups are tipped over and the imported pivot is not the bottom.
        Vector3[] samples = { drink.position, b.center, b.center + Vector3.right*b.extents.x*.65f,
            b.center - Vector3.right*b.extents.x*.65f, b.center + Vector3.forward*b.extents.z*.65f,
            b.center - Vector3.forward*b.extents.z*.65f };
        foreach (Vector3 p in samples){
            RaycastHit h;
            if (!FindSurface(p, b.min.y, 3.5f, 7.0f, out h)) continue;
            float d = Mathf.Abs(h.point.y-b.min.y) + Vector2.Distance(new Vector2(p.x,p.z),new Vector2(b.center.x,b.center.z))*.15f;
            if (d < best) { hit = h; best = d; }
        }
        return hit.collider != null;
    }
    Material Liquid(Color c){
        var m = new Material(Shader.Find("Standard")); m.color = c;
        m.SetFloat("_Metallic", .08f); m.SetFloat("_Glossiness", .91f);
        return m;
    }
    GameObject Effect(string name){
        var g = new GameObject(name); g.transform.SetParent(generated.transform, false);
        return g;
    }
    public void ClearPreview(){
        if (Application.isPlaying) return;
        var old = transform.Find(GeneratedName);
        if (old) DestroyImmediate(old.gameObject);
        generated = null;
    }
    // Preview is intentionally transient. The scene stores source references/settings, not duplicated furniture.
    public void Generate(bool preview){
        if (preview) ClearPreview();
        else if (generated) return;
        if (!room) room = transform;
        if (drinks == null) drinks = new Transform[0];
        if (speakers == null) speakers = new Transform[0];
        if (!preview) AddMissingColliders();
        Physics.SyncTransforms();
        spills.Clear(); waves.Clear();
        generated = new GameObject(GeneratedName); generated.transform.SetParent(transform, false);
        if (preview) generated.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        coffee = Liquid(new Color(.31f,.135f,.052f,1));
        water = Liquid(new Color(.19f,.67f,.87f,1));
        waveMaterial = new Material(Shader.Find("Sprites/Default"));
        if (preview){ coffee.hideFlags=HideFlags.DontSave; water.hideFlags=HideFlags.DontSave; waveMaterial.hideFlags=HideFlags.DontSave; }
        for (int i=0; i<drinks.Length; i++) if(drinks[i]) BuildSpill(drinks[i], i, preview);
        for (int i=0; i<speakers.Length; i++) if(speakers[i]) BuildSpeaker(speakers[i], i, preview);
        Debug.Log("Living room hazards: " + spills.Count + " spills and " + waves.Count + " speaker waves generated.", this);
    }
    void BuildSpill(Transform drink, int index, bool preview){
        Bounds b; RaycastHit surface;
        if(!TryBounds(drink,out b) || !FindDrinkSurface(drink,b,out surface)){
            Debug.LogWarning("No nearby supporting surface for " + drink.name + ". Spill skipped instead of floating.", drink); return;
        }
        bool glass = drink.name.StartsWith("Glass", StringComparison.OrdinalIgnoreCase);
        Vector3 dir = glass ? Vector3.right : Vector3.back;
        Vector3 center = new Vector3(b.center.x, surface.point.y, b.center.z) + dir * .65f;
        float radius = Mathf.Clamp(Mathf.Max(b.size.x,b.size.z)*.68f*spillSize,2.1f,6.2f);
        float rx=radius*(glass?1.2f:1f), rz=radius*(glass?1f:1.25f);
        // Lumpy, spreading outline, clipped to the real table/cabinet top. No floating liquid.
        const int n=34; var v=new Vector3[(n+1)*(n+1)]; var valid=new bool[v.Length];
        for(int z=0;z<=n;z++) for(int x=0;x<=n;x++){
            int k=z*(n+1)+x;
            float u=(x/(float)n*2f-1f)*1.2f, w=(z/(float)n*2f-1f)*1.2f;
            float a=Mathf.Atan2(w,u); float edge=1f+.095f*Mathf.Sin(a*5+index)+.065f*Mathf.Cos(a*9-index*2f);
            if(u*u+w*w>edge*edge) continue;
            Vector3 p=center+new Vector3(u*rx,0,w*rz); RaycastHit h;
            if(!surface.collider.Raycast(new Ray(p+Vector3.up*2f,Vector3.down),out h,3.1f)) continue;
            if(h.normal.y<.75f || Mathf.Abs(h.point.y-surface.point.y)>.35f) continue;
            v[k]=h.point+Vector3.up*.045f; valid[k]=true;
        }
        var triangles=new List<int>();
        for(int z=0;z<n;z++) for(int x=0;x<n;x++){
            int a=z*(n+1)+x, b1=a+1, c=a+n+1, d=c+1;
            if(valid[a]&&valid[c]&&valid[b1]) {triangles.Add(a);triangles.Add(c);triangles.Add(b1);}
            if(valid[b1]&&valid[c]&&valid[d]) {triangles.Add(b1);triangles.Add(c);triangles.Add(d);}
        }
        if(triangles.Count==0){Debug.LogWarning("Spill has no valid tabletop area: "+drink.name,drink);return;}
        // Compact away unused grid vertices so bounds are accurate.
        var pts=new List<Vector3>(); var remap=new Dictionary<int,int>();
        for(int i=0;i<triangles.Count;i++) {int old=triangles[i], id; if(!remap.TryGetValue(old,out id)){id=pts.Count;remap[old]=id;pts.Add(v[old]);}triangles[i]=id;}
        var g=Effect((glass?"Water spill - ":"Coffee spill - ")+drink.name);
        var mesh=new Mesh();mesh.name=g.name;mesh.vertices=pts.ToArray();mesh.triangles=triangles.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
        if(preview) mesh.hideFlags=HideFlags.DontSave;
        // Mesh points are world coordinates; generated parent is the identity room root.
        g.transform.position=Vector3.zero;g.transform.rotation=Quaternion.identity;
        g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=glass?water:coffee;
        spills.Add(new Spill{mesh=mesh,bounds=mesh.bounds,points=mesh.vertices,triangles=mesh.triangles});
    }
    void BuildSpeaker(Transform source,int index,bool preview){
        Bounds b;if(!TryBounds(source,out b))return;
        // The two existing speakers are placed at the north-wall hearth, facing the room.
        Vector3 dir=Vector3.back; Vector3 origin=b.center+dir*(b.extents.z+.12f);
        RaycastHit support;float y=b.min.y;
        if(FindSurface(b.center,b.min.y,2.5f,7f,out support))y=support.point.y;
        origin.y=y+.85f;
        var w=new SpeakerWave{origin=origin,direction=dir,surfaceY=y,offset=index*1.1f,lines=new LineRenderer[3]};
        var g=Effect("Timed sound attack - "+source.name);
        for(int k=0;k<3;k++){
            var line=new GameObject("Sound wave "+(k+1));line.transform.SetParent(g.transform,false);
            var lr=line.AddComponent<LineRenderer>();lr.useWorldSpace=true;lr.positionCount=35;lr.sharedMaterial=waveMaterial;lr.startWidth=lr.endWidth=.23f;lr.numCapVertices=3;
            w.lines[k]=lr;lr.enabled=false;
        }
        if(!preview&&playBassSound){
            w.audio=g.AddComponent<AudioSource>();g.transform.position=origin;w.audio.playOnAwake=false;w.audio.spatialBlend=1f;w.audio.minDistance=4;w.audio.maxDistance=36;w.audio.volume=.45f;
            const int rate=22050;var samples=new float[rate/3];for(int i=0;i<samples.Length;i++){float t=i/(float)rate;samples[i]=Mathf.Sin(2*Mathf.PI*(65*t-18*t*t))*Mathf.Sin(Mathf.PI*i/(samples.Length-1))*Mathf.Exp(-4*t)*.65f;}
            var clip=AudioClip.Create("Speaker bass pulse",samples.Length,1,rate,false);clip.SetData(samples,0);w.audio.clip=clip;
        }
        waves.Add(w);
        if(preview) DrawWave(w,Mathf.Min(waveRange*.5f,8f),new Color(1f,.57f,.12f,1f),true);
    }
    void DrawWave(SpeakerWave w,float radius,Color color,bool visible){
        for(int k=0;k<w.lines.Length;k++){
            var lr=w.lines[k];float r=radius-k*.85f;lr.enabled=visible&&r>.05f;if(!lr.enabled)continue;
            lr.startColor=lr.endColor=color;lr.startWidth=lr.endWidth=k==0?.30f:.15f;
            for(int j=0;j<lr.positionCount;j++){
                float a=Mathf.Lerp(-waveHalfAngle,waveHalfAngle,j/(float)(lr.positionCount-1));
                Vector3 p=w.origin+Quaternion.Euler(0,a,0)*w.direction*r;p.y=w.surfaceY+.55f+k*.95f;lr.SetPosition(j,p);
            }
        }
    }
    bool Touches(Spill spill, Vector3 foot){
        if(foot.x<spill.bounds.min.x-.12f||foot.x>spill.bounds.max.x+.12f||foot.z<spill.bounds.min.z-.12f||foot.z>spill.bounds.max.z+.12f||foot.y<spill.bounds.min.y-.35f||foot.y>spill.bounds.max.y+spillContactHeight)return false;
        for(int i=0;i<spill.triangles.Length;i+=3){
            Vector3 a=spill.points[spill.triangles[i]], b=spill.points[spill.triangles[i+1]], c=spill.points[spill.triangles[i+2]];
            float den=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(den)<.00001f)continue;
            float u=((b.z-c.z)*(foot.x-c.x)+(c.x-b.x)*(foot.z-c.z))/den;
            float v=((c.z-a.z)*(foot.x-c.x)+(a.x-c.x)*(foot.z-c.z))/den;float q=1-u-v;
            if(u>=-.001f&&v>=-.001f&&q>=-.001f){float h=u*a.y+v*b.y+q*c.y;if(foot.y>=h-.35f&&foot.y<=h+spillContactHeight)return true;}
        }
        return false;
    }
    bool TryFeet(out Vector3 feet){
        feet=Vector3.zero;
        if(!player){traversal=FindObjectOfType<LivingRoomTraversal>();legacy=FindObjectOfType<SpiderLogic>();if(traversal&&traversal.enabled)player=traversal.transform;else if(legacy&&legacy.enabled)player=legacy.transform;}
        if(!player)return false;
        feet=traversal&&traversal.enabled?traversal.HazardFeet:player.position-Vector3.up*.12f;return true;
    }
    void Kill(string reason){
        if(traversal&&traversal.enabled)traversal.KillFromHazard(reason);
        else if(legacy&&legacy.enabled&&!legacy.won)legacy.dead=true;
    }
    void LateUpdate(){
        Vector3 foot;bool hasPlayer=TryFeet(out foot);
        if(hasPlayer){foreach(var s in spills){if(Touches(s,foot)||Touches(s,foot+Vector3.right*.22f)||Touches(s,foot-Vector3.right*.22f)||Touches(s,foot+Vector3.forward*.22f)||Touches(s,foot-Vector3.forward*.22f)){Kill("Liquid spill");hasPlayer=false;break;}}}
        float quiet=Mathf.Max(.5f,quietSeconds),warn=Mathf.Max(.2f,warningSeconds),active=Mathf.Max(.2f,waveSeconds),cycle=quiet+warn+active;
        foreach(var w in waves){
            float t=Mathf.Repeat(Time.time-started+w.offset,cycle);
            if(t<quiet){w.fired=false;DrawWave(w,0,Color.clear,false);continue;}
            if(t<quiet+warn){w.fired=false;DrawWave(w,1.8f+.45f*Mathf.Sin(t*16),new Color(1,.81f,.16f,1),true);continue;}
            if(!w.fired){w.fired=true;if(w.audio)w.audio.Play();}
            float progress=(t-quiet-warn)/active;float radius=Mathf.Lerp(1.0f,waveRange,progress);
            DrawWave(w,radius,new Color(1,.26f,.08f,1),true);
            if(!hasPlayer)continue;
            Vector3 d=foot-w.origin;float dy=foot.y-w.surfaceY;d.y=0;float distance=d.magnitude;
            if(dy<-.2f||dy>waveHeight||distance<.01f||distance>waveRange+waveThickness||Vector3.Angle(w.direction,d)>waveHalfAngle)continue;
            // Include distance travelled this frame so a fast wave cannot tunnel through the spider.
            float previous=Mathf.Max(0,radius-(waveRange-1f)*Time.deltaTime/active);
            if(distance>=previous-waveThickness&&distance<=radius+.5f){Kill("Speaker sound wave");hasPlayer=false;}
        }
    }
    // The uploaded scene has a model-only spider. Use its exact visual and scale for a test player.
    void SetupPlayer(){
        if(!spiderModel){Debug.LogWarning("No spider model assigned for hazard testing.",this);return;}
        Bounds b;if(!TryBounds(spiderModel,out b))return;
        Vector3 start=new Vector3(b.center.x,b.min.y,b.center.z);RaycastHit h;
        if(FindSurface(start,b.min.y,1.5f,9f,out h))start.y=h.point.y+.06f;
        var root=new GameObject("Spider - Level 2 test player");root.transform.position=start;
        // Reparent only in Play mode, preserving the original world-space visual dimensions.
        spiderModel.SetParent(root.transform,true);spiderModel.position+=start-new Vector3(b.center.x,b.min.y,b.center.z);
        foreach(Transform t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
        foreach(Collider c in root.GetComponentsInChildren<Collider>(true))c.enabled=false;
        Animator anim=spiderModel.GetComponentInChildren<Animator>();if(anim&&spiderAnimator){anim.runtimeAnimatorController=spiderAnimator;anim.applyRootMotion=false;}
        var body=root.AddComponent<CharacterController>();body.radius=.35f;body.height=1f;body.center=Vector3.up*.5f;body.skinWidth=.045f;body.stepOffset=.2f;
        var move=root.AddComponent<LivingRoomTraversal>();move.body=body;move.animator=anim&&anim.runtimeAnimatorController?anim:null;move.view=Camera.main;move.footOffset=0;move.speed=21f;move.jumpHeight=15.5f;move.gravity=23f;
        var spawn=Effect("Checkpoint - original start").transform;spawn.position=start;
        var cps=new List<Transform>{spawn};
        // The user's named finish shelf is retained; no guessed intermediate checkpoints in spill zones.
        Bounds end;if(TryBounds(finishShelf,out end)){
            Vector3 p=new Vector3(end.center.x,end.max.y,end.center.z);RaycastHit top;
            if(FindSurface(p,end.max.y,.4f,1.5f,out top))p.y=top.point.y;
            var f=Effect("Checkpoint - Finish").transform;f.position=p;cps.Add(f);
        }
        move.checkpoints=cps.ToArray();move.initialYaw=0f;move.useCheckpointHeading=false;traversal=move;player=root.transform;
    }
}
