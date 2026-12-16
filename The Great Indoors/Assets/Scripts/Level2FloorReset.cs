using UnityEngine;
using UnityEngine.SceneManagement;

// Level 2 only. Reloading resets the original controller, grapple state,
// hazard timers and fly without introducing a second player controller.
[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent]
public sealed class Level2FloorReset : MonoBehaviour
{
    public BoxCollider floor;
    [Min(0f)] public float playerGroundOffset = 0.5f;
    [Min(0f)] public float contactTolerance = 0.05f;
    private SpiderLogic spider;
    private bool resetting;

    void Start()
    {
        spider = FindObjectOfType<SpiderLogic>();
        if (!floor) Debug.LogError("Assign the Level 2 room floor collider.", this);
    }

    void LateUpdate()
    {
        if (resetting || !floor || Time.timeScale == 0f) return;
        if (!spider) spider = FindObjectOfType<SpiderLogic>();
        if (!spider || spider.dead || spider.won) return;

        // SpiderLogic places the root 0.5 units above a landed-on surface.
        // All furniture platforms are above the actual room floor.
        // The decorative room floor may have its collider disabled once authored surfaces are added.
        float floorTop = floor.transform.TransformPoint(floor.center + Vector3.up * floor.size.y * .5f).y;
        if (spider.transform.position.y > floorTop + playerGroundOffset + contactTolerance) return;

        resetting = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.name);
    }
}
