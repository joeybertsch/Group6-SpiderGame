using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class KitchenHazards : MonoBehaviour
{
    public BathWater sink;
    public Transform[] burners;
    public Material flame;
    public float litSeconds = 3f;
    public float coolSeconds = 2.5f;
    SpiderLogic spider;
    AudioSource splash;
    Mesh plume;
    float clock;

    void Awake()
    {
        spider = FindObjectOfType<SpiderLogic>();
        splash = gameObject.AddComponent<AudioSource>();
        splash.clip = Resources.Load<AudioClip>("LevelSounds/SpillSplash");
        splash.ignoreListenerPause = true;
        plume = MakeFlames();
        foreach (Transform burner in burners)
        {
            burner.gameObject.AddComponent<MeshFilter>().sharedMesh = plume;
            var renderer = burner.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = flame;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        Tick(false);
    }

    void FixedUpdate()
    {
        if (!spider || spider.dead || spider.won) return;
        clock += Time.fixedDeltaTime;
        Vector3 feet = spider.transform.position - Vector3.up * .48f;
        if (sink.Submerged(feet))
        {
            sink.Splash(feet);
            splash.Play();
            spider.dead = true;
            return;
        }
        Tick(true);
    }

    void Tick(bool check)
    {
        float cycle = litSeconds + coolSeconds;
        for (int i = 0; i < burners.Length; i++)
        {
            Transform burner = burners[i];
            float phase = Mathf.Repeat(clock + (i < 4 ? 0 : cycle * .5f), cycle);
            bool hot = phase < litSeconds;
            float height = hot ? 3.6f : phase > cycle - .6f ? .32f : 0;
            if (burner.gameObject.activeSelf != (height > 0))
                burner.gameObject.SetActive(height > 0);
            burner.localScale = new Vector3(1, height, 1);
            if (!hot || !check) continue;
            Vector3 q = spider.transform.position - burner.position;
            if (q.y >= -1.2f && q.y <= height + .48f && q.x*q.x + q.z*q.z <= 16f)
                spider.dead = true;
        }
    }

    static Mesh MakeFlames()
    {
        const int sides = 9, rings = 6, count = 19;
        var points = new Vector3[sides*rings*count];
        var uv = new Vector2[points.Length];
        var indices = new int[sides*(rings-1)*count*6];
        int n = 0;
        for (int j = 0; j < count; j++)
        {
            float angle = j * 2.399963f;
            float radius = 3.12f * Mathf.Sqrt(j / 18f);
            Vector3 center = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            for (int r = 0; r < rings; r++)
            for (int k = 0; k < sides; k++)
            {
                int a = (j*rings+r)*sides+k;
                float t = r / (rings-1f);
                float theta = k * Mathf.PI * 2 / sides;
                float width = (.79f + .35f*Mathf.Sin(t*Mathf.PI*1.5f)) * (1-t*t);
                points[a] = center + new Vector3(width*Mathf.Cos(theta), t, width*Mathf.Sin(theta));
                uv[a] = new Vector2(angle, t);
                if (r == rings-1) continue;
                int b = k == sides-1 ? a-k : a+1;
                indices[n++]=a; indices[n++]=a+sides; indices[n++]=b;
                indices[n++]=b; indices[n++]=a+sides; indices[n++]=b+sides;
            }
        }
        var mesh = new Mesh { name = "Gas flames", vertices = points, uv = uv, triangles = indices };
        mesh.bounds = new Bounds(Vector3.up*.5f, new Vector3(10,2,10));
        return mesh;
    }

    void OnDestroy() { if (plume) Destroy(plume); }
}
