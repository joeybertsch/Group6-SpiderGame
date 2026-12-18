using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Level2CollisionFix : MonoBehaviour
{
    public GameObject table;
    public GameObject drawer;

    public GameObject blocker;

    public GameObject tableCollision;
    public GameObject drawerCollision;

    int timer;

    // Start is called before the first frame update
    void Start()
    {
        timer = 2;
    }

    // Update is called once per frame
    void Update()
    {
        if (timer == 0)
        {
            table.GetComponent<MeshCollider>().enabled = false;
            drawer.GetComponent<MeshCollider>().enabled = false;
            tableCollision.SetActive(true);
            drawerCollision.SetActive(true);
            Destroy(blocker);
            Destroy(this.gameObject);
        }
        else
        {
            timer--;
        }
    }
}
