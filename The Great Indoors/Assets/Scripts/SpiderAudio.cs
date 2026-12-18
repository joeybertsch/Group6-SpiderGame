using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Footsteps, jumping and web shooting only. Observes the existing player without changing its behavior.
[DisallowMultipleComponent]
[RequireComponent(typeof(SpiderLogic))]
[DefaultExecutionOrder(1000)]
public sealed class SpiderAudio : MonoBehaviour
{
    [Range(0f, 1f)] public float footstepVolume = 0.22f;
    [Range(0f, 1f)] public float jumpVolume = 0.32f;
    [Range(0f, 1f)] public float webShootVolume = 0.48f;

    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo StateField = typeof(SpiderLogic).GetField("playState", Fields);
    private static readonly FieldInfo VerticalField = typeof(SpiderLogic).GetField("downwardVelocity", Fields);
    private static readonly FieldInfo GrappleField = typeof(SpiderLogic).GetField("webGrappleActive", Fields);
    private static readonly FieldInfo RetractingField = typeof(SpiderLogic).GetField("webGrappleRetracting", Fields);
    private const int Grounded = 0;
    private const int Ascending = 1;
    private const string SoundPath = "SpiderSounds/";

    private SpiderLogic spider;
    private GameObject audioRoot;
    private AudioSource footsteps, effects;
    private AudioClip[] footstepClips;
    private AudioClip jump, webShoot;
    private int previousState, stepNumber;
    private bool initialized, wasPaused, previousGrapple;
    private Vector3 previousPosition;
    private float nextFootstep;
    private readonly System.Random pitchRandom = new System.Random();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AttachInitialScene() { AttachToPlayers(); }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { AttachToPlayers(); }

    private static void AttachToPlayers()
    {
        foreach (SpiderLogic player in FindObjectsOfType<SpiderLogic>())
            if (player.GetComponent<SpiderAudio>() == null)
                player.gameObject.AddComponent<SpiderAudio>();
    }

    private void Awake()
    {
        spider = GetComponent<SpiderLogic>();
        if (StateField == null || StateField.FieldType != typeof(int) ||
            VerticalField == null || VerticalField.FieldType != typeof(float) ||
            GrappleField == null || GrappleField.FieldType != typeof(bool) ||
            RetractingField == null || RetractingField.FieldType != typeof(bool))
        {
            Debug.LogWarning("SpiderAudio: Unsupported SpiderLogic state fields; sound disabled.", this);
            enabled = false;
            return;
        }

        footstepClips = new[] { Load("Footstep01"), Load("Footstep02"), Load("Footstep03") };
        jump = Load("Jump");
        webShoot = Load("WebShoot");
        audioRoot = new GameObject("Spider Audio (Runtime)");
        audioRoot.transform.SetParent(transform, false);
        footsteps = CreateSource();
        effects = CreateSource();
    }

    private AudioClip Load(string filename)
    {
        AudioClip clip = Resources.Load<AudioClip>(SoundPath + filename);
        if (!clip) Debug.LogWarning("SpiderAudio: Missing clip " + SoundPath + filename, this);
        return clip;
    }

    private AudioSource CreateSource()
    {
        AudioSource source = audioRoot.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        return source;
    }

    private void FixedUpdate()
    {
        if (!spider || !spider.isActiveAndEnabled || !audioRoot)
        {
            if (footsteps) footsteps.Stop();
            if (effects) effects.Stop();
            initialized = false;
            return;
        }

        int state = (int)StateField.GetValue(spider);
        float vertical = (float)VerticalField.GetValue(spider);
        bool grapple = (bool)GrappleField.GetValue(spider);
        bool retracting = (bool)RetractingField.GetValue(spider);
        Vector3 position = spider.transform.position;
        if (!initialized)
        {
            previousState = state;
            previousPosition = position;
            previousGrapple = false;
            nextFootstep = 0f;
            initialized = true;
        }

        if (spider.dead || spider.won)
        {
            footsteps.Stop();
            effects.Stop();
            initialized = false;
            return;
        }

        Vector3 movement = position - previousPosition;
        float speed = new Vector2(movement.x, movement.z).magnitude /
                      Mathf.Max(Time.fixedDeltaTime, 0.001f);

        if (state == Ascending && previousState != Ascending &&
            Mathf.Abs(vertical - 0.055f) < 0.0001f && jump)
            effects.PlayOneShot(jump, jumpVolume);

        // A successful web connection, not an unsuccessful mouse click.
        // Exclude release/retraction, which temporarily also sets grapple active.
        if (grapple && !previousGrapple && !retracting && webShoot)
            effects.PlayOneShot(webShoot, webShootVolume);

        if (state == Grounded && speed > 0.10f)
        {
            nextFootstep -= Time.fixedDeltaTime;
            if (nextFootstep <= 0f)
            {
                AudioClip clip = footstepClips[stepNumber++ % footstepClips.Length];
                footsteps.pitch = 0.91f + (float)pitchRandom.NextDouble() * 0.18f;
                if (clip) footsteps.PlayOneShot(clip, footstepVolume);
                nextFootstep = Mathf.Lerp(0.30f, 0.15f, Mathf.Clamp01(speed / 2.1f));
            }
        }
        else
        {
            nextFootstep = 0f;
        }

        previousState = state;
        previousGrapple = grapple;
        previousPosition = position;
    }

    private void Update()
    {
        if (!audioRoot) return;
        bool paused = Time.timeScale <= 0f;
        if (paused && !wasPaused)
        {
            footsteps.Pause();
            effects.Pause();
        }
        else if (!paused && wasPaused)
        {
            footsteps.UnPause();
            effects.UnPause();
        }
        wasPaused = paused;
    }

    private void OnDisable()
    {
        if (footsteps) footsteps.Stop();
        if (effects) effects.Stop();
        initialized = false;
        wasPaused = false;
    }

    private void OnDestroy()
    {
        if (audioRoot) Destroy(audioRoot);
    }
}
