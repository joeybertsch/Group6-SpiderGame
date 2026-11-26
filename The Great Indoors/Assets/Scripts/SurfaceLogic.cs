using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SurfaceLogic : MonoBehaviour
{

    public int surfaceType;
    // -- Surface Collision Types --
    // 0 : Floor Collision
    // 1 : Wall Collision
    // 2 : Ceiling Collision

    public bool autoGenerateStandardSurfaceTypes;

    // Start is called before the first frame update
    void Start()
    {
        if (autoGenerateStandardSurfaceTypes)
        {
            if (this.transform.rotation.eulerAngles.x < 1)
            {
                surfaceType = 1; // wall collision type
            }
            else if (this.transform.rotation.eulerAngles.x < 180)
            {
                surfaceType = 0; // floor collision type
            }
            else if (this.transform.rotation.eulerAngles.x < 181)
            {
                surfaceType = 1; // wall collision type
            }
            else
            {
                surfaceType = 2; // ceiling collision type
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
