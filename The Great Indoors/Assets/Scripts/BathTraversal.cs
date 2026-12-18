using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

[DefaultExecutionOrder(100)]
public sealed class BathTraversal : MonoBehaviour
{
    public Transform[] landings;
    public Transform fly;
    public BathWater water;
    public float lethalDrop = 19f;
    SpiderLogic spider;
    GameplayMenuManager menus;
    AudioSource splash;
    int step;
    float high;
    bool ending;
    Level2FinishFly pickup;

    void Awake()
    {
        spider = FindObjectOfType<SpiderLogic>();
        menus = FindObjectOfType<GameplayMenuManager>();
        pickup = fly.GetComponent<Level2FinishFly>();
        pickup.PickupEnabled = false;
        splash = gameObject.AddComponent<AudioSource>();
        splash.clip = Resources.Load<AudioClip>("LevelSounds/SpillSplash");
        splash.ignoreListenerPause = true;
    }

    void Start()
    {
        high = spider.transform.position.y;
        RecordTakeoff(spider.transform.position);
    }

    void RecordTakeoff(Vector3 position)
    {
        spider.GrappleTakeoff = position - Vector3.up * .12f;
    }

    void FixedUpdate()
    {
        if (!spider || spider.dead || spider.won || ending) return;
        Vector3 p = spider.transform.position;
        bool supported = spider.BathWebMotion != 0;
        high = supported ? p.y : Mathf.Max(high,p.y);
        bool wet = water.Submerged(p - Vector3.up * .48f);
        bool onFloat = OnDeck(p,landings[1]) || OnDeck(p,landings[2]) || OnDeck(p,landings[3]);
        bool onFinish = OnDeck(p,landings[landings.Length-1]);
        bool impact = spider.BathGrounded && !onFloat && !onFinish && high-p.y >= lethalDrop;
        if (spider.BathGrounded || onFloat) high = p.y;
        if (wet || p.y <= .62f || impact)
        {
            if (wet) { water.Splash(p); splash.Play(); }
            spider.dead = true;
            return;
        }
        if (!spider.BathGrounded) return;
        RecordTakeoff(p);
        if (step < landings.Length && OnDeck(p,landings[step]))
        {
            step++;
            if (step == landings.Length) pickup.PickupEnabled = true;
        }
    }

    static bool OnDeck(Vector3 p, Transform deck)
    {
        Vector3 q = deck.InverseTransformPoint(p - Vector3.up * .5f);
        return Mathf.Abs(q.x) <= .51f && Mathf.Abs(q.z) <= .51f &&
               Mathf.Abs((q.y-.5f)*deck.lossyScale.y) < .16f;
    }

    void LateUpdate()
    {
        //if (!ending && spider && spider.won)
        //{
        //    ending = true;
        //    menus.enabled = false;
        //    menus.winMenu.SetActive(false);
        //    Time.timeScale = 0;
        //    StartCoroutine(Complete());
        //}
    }

    IEnumerator Complete()
    {
        yield return new WaitForSecondsRealtime(2.1f);
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenuScene");
    }
}
