using UnityEngine;

[DefaultExecutionOrder(-400)]
public sealed class LivingRoomSurfaces : MonoBehaviour
{
    public SurfaceLogic surface;
    public Transform armchair;
    public Transform[] furniture;
    public SpiderLogic player;

    void Awake()
    {
        Time.timeScale = 1f;
        foreach (BoxCollider box in GetComponentsInChildren<BoxCollider>())
        {
            if (!box.enabled || box.isTrigger || box.GetComponent<SurfaceLogic>()) continue;
            Bounds bounds = box.bounds;
            box.enabled = false;
            Solid(box.name, bounds, false);
        }

        foreach (Transform item in furniture)
        {
            if (!item) continue;
            var renderers = item.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) continue;
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            if (item == armchair) PlacePlayer(bounds);
            else Solid(item.name, bounds, true);
        }
        Physics.SyncTransforms();
    }

    void PlacePlayer(Bounds chair)
    {
        Vector3 start = new Vector3(player.currentSpawnX, chair.max.y + 2f, player.currentSpawnZ);
        float top = chair.min.y;
        foreach (MeshFilter filter in armchair.GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.sharedMesh) continue;
            var probe = filter.gameObject.AddComponent<MeshCollider>();
            probe.sharedMesh = filter.sharedMesh;
            if (probe.Raycast(new Ray(start, Vector3.down), out RaycastHit hit, chair.size.y + 4f))
                top = Mathf.Max(top, hit.point.y);
            probe.enabled = false;
            Destroy(probe);
        }
        if (top <= chair.min.y + .5f)
        {
            start = chair.center;
            top = chair.max.y;
        }
        start.y = top;
        Face("Armchair seat", start, 13f, 13f, 90, 0, true);
        start.y += .54f;
        player.transform.position = start;
        player.currentSpawnX = start.x;
        player.currentSpawnY = start.y;
        player.currentSpawnZ = start.z;
    }

    void Solid(string label, Bounds b, bool grapple)
    {
        Vector3 p = b.center, e = b.extents, size = b.size;
        Face(label, p + Vector3.up*e.y, size.x, size.z, 90, 0, grapple);
        Face(label, p - Vector3.up*e.y, size.x, size.z, -90, 0, grapple);
        Face(label, p + Vector3.right*e.x, size.z, size.y, 0, -90, grapple);
        Face(label, p - Vector3.right*e.x, size.z, size.y, 0, 90, grapple);
        Face(label, p + Vector3.forward*e.z, size.x, size.y, 0, 180, grapple);
        Face(label, p - Vector3.forward*e.z, size.x, size.y, 0, 0, grapple);
    }

    void Face(string label, Vector3 point, float width, float height, float pitch, float yaw, bool grapple)
    {
        if (width < .01f || height < .01f) return;
        var face = Instantiate(surface, point, Quaternion.Euler(pitch,yaw,0), transform);
        face.name = label + " surface";
        face.transform.localScale = new Vector3(width,height,1);
        face.GetComponent<MeshRenderer>().enabled = false;
        face.autoGenerateStandardSurfaceTypes = false;
        face.surfaceType = pitch == 90 ? 0 : pitch == -90 ? 2 : 1;
        face.limitPlayerGrappleDistance = true;
        face.maxAllowedGrappleDistance = grapple ? 80f : 0f;
    }
}
