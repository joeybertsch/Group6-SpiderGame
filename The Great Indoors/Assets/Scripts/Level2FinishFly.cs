using UnityEngine;
using System.Collections;

[DisallowMultipleComponent]
public sealed class Level2FinishFly : MonoBehaviour
{
    public Transform finishShelf;
    public Transform visual;
    [Min(0.1f)] public float eatDistance = 1.4f;
    public float flySize = 2f;
    public float hoverAmplitude = 0.12f;
    public float hoverFrequency = 2f;
    [Header("Completion Sounds")]
    public AudioClip flyEatSound;
    public AudioClip victorySound;
    [Range(0f, 1f)] public float flyEatVolume = 0.85f;
    [Range(0f, 1f)] public float victoryVolume = 0.75f;
    private AudioSource completionAudio;
    private SpiderLogic spider;
    private Vector3 visualHome;
    private bool eaten;
    private bool ready;

    void Start()
    {
        if (!visual)
        {
            GameObject model = Resources.Load<GameObject>("FinishFlyModel/FinishFly");
            if (!model) { Debug.LogError("Finish fly model is missing.", this); return; }
            visual = Instantiate(model, transform).transform;
            visual.name = "Fly visual";
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;
            Bounds bounds;
            if (!TryBounds(visual, out bounds)) { Debug.LogError("Finish fly model has no renderers.", this); return; }
            float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (largest > 0.0001f) visual.localScale *= flySize / largest;
            TryBounds(visual, out bounds);
            Bounds shelfBounds;
            if (finishShelf && TryBounds(finishShelf, out shelfBounds))
            {
                transform.position = new Vector3(shelfBounds.center.x,
                    shelfBounds.max.y + 0.15f + bounds.extents.y + Mathf.Abs(hoverAmplitude), shelfBounds.center.z);
                TryBounds(visual, out bounds);
            }
            visual.position += transform.position - bounds.center;
        }
        if (!flyEatSound)
            flyEatSound = Resources.Load<AudioClip>("LevelSounds/FlyEat");
        if (!victorySound)
            victorySound = Resources.Load<AudioClip>("LevelSounds/LevelVictory");
        completionAudio = gameObject.AddComponent<AudioSource>();
        completionAudio.playOnAwake = false;
        completionAudio.spatialBlend = 0f;
        completionAudio.ignoreListenerPause = true;
        visualHome = visual.localPosition;
        ready = true;
    }

    static bool TryBounds(Transform target, out Bounds bounds)
    {
        bounds = new Bounds(); bool any = false;
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled) continue;
            if (!any) { bounds = renderer.bounds; any = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return any;
    }

    void Update()
    {
        if (!ready || eaten || Time.timeScale == 0f) return;
        visual.localPosition = visualHome + Vector3.up *
            (Mathf.Sin(Time.time * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude);
        if (!spider) spider = FindObjectOfType<SpiderLogic>();
        if (!spider || !spider.isActiveAndEnabled || spider.dead || spider.won) return;
        Vector3 point = transform.position + Vector3.up *
            (Mathf.Sin(Time.time * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude);
        if ((spider.transform.position - point).sqrMagnitude > eatDistance * eatDistance) return;
        eaten = true;
        if (visual != transform) visual.gameObject.SetActive(false);
        else foreach (Renderer renderer in GetComponentsInChildren<Renderer>()) renderer.enabled = false;
        StartCoroutine(PlayCompletionSounds());
        spider.won = true;
        GameplayMenuManager menu = FindObjectOfType<GameplayMenuManager>();
        if (menu && menu.isActiveAndEnabled && menu.winMenu && menu.deathMenu && menu.pauseMenu)
            menu.ShowWinMenu();
    }

    IEnumerator PlayCompletionSounds()
    {
        if (flyEatSound)
        {
            completionAudio.PlayOneShot(flyEatSound, flyEatVolume);
            // The win menu sets Time.timeScale to zero. Use real time.
            yield return new WaitForSecondsRealtime(flyEatSound.length + 0.05f);
        }
        if (victorySound)
            completionAudio.PlayOneShot(victorySound, victoryVolume);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, eatDistance);
    }
}
