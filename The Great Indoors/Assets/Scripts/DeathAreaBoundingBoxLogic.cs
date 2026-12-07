using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeathAreaBoundingBoxLogic : MonoBehaviour
{

    public bool debugShowBounds;

    GameObject player;

    // Start is called before the first frame update
    void Start()
    {
        player = GameObject.Find("Spider");
        this.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

        if (debugShowBounds)
        {
            this.GetComponent<MeshRenderer>().enabled = true;
        }
        else
        {
            this.GetComponent<MeshRenderer>().enabled = false;
        }

        this.transform.localScale = new Vector3(Mathf.Abs(this.transform.lossyScale.x), Mathf.Abs(this.transform.lossyScale.y), Mathf.Abs(this.transform.lossyScale.z));
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 playerPosition = new Vector3((player.transform.position.x - this.transform.position.x) + (this.transform.lossyScale.x * 0.5f), ((player.transform.position.y - 0.12f) - this.transform.position.y) + (this.transform.lossyScale.y * 0.5f), (player.transform.position.z - this.transform.position.z) + (this.transform.lossyScale.z * 0.5f));

        if ((playerPosition.x >= 0f) && (playerPosition.x <= this.transform.lossyScale.x) && (playerPosition.y >= 0f) && (playerPosition.y <= this.transform.lossyScale.y) && (playerPosition.z >= 0f) && (playerPosition.z <= this.transform.lossyScale.z))
        {
            player.GetComponent<SpiderLogic>().dead = true;
        }
    }
}
