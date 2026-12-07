using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SurfaceLogic : MonoBehaviour
{
    // -- Surface Collision Types --
    // 0 : Floor Collision
    // 1 : Wall Collision
    // 2 : Ceiling Collision
    public int surfaceType;

    // -- Surface Attributes --
    public bool autoGenerateStandardSurfaceTypes;
    public bool limitPlayerGrappleDistance;
    public float maxAllowedGrappleDistance;
    public bool preventReelingInSwingBufferPeriod;
    public bool preventReelingWhileSwinging;
    public bool limitReelLineMinDistance;
    public float maxPreventReelingLineDistance;
    public bool forbidPlayerStandardReeling;
    public bool forbidPlayerSwinging;
    public bool forbidPlayerFullReelIn;
    public bool forbidPlayerGrappleInFullReelIn;

    // -- Surface Events --
    public void eventPlayerWebGrappleLineBroke()
    {
        if (transform.parent != null)
        {
            if (transform.parent.TryGetComponent<SurfaceEventHandler>(out SurfaceEventHandler parentScript))
            {
                GetComponentInParent<SurfaceEventHandler>().processSurfaceEvent(0);
            }
        }
    }
    public void eventPlayerWebGrappleLinePulled()
    {
        if (transform.parent != null)
        {
            if (transform.parent.TryGetComponent<SurfaceEventHandler>(out SurfaceEventHandler parentScript))
            {
                GetComponentInParent<SurfaceEventHandler>().processSurfaceEvent(1);
            }
        }
    }
    public void eventPlayerWebGrappleLineConnected()
    {
        if (transform.parent != null)
        {
            if (transform.parent.TryGetComponent<SurfaceEventHandler>(out SurfaceEventHandler parentScript))
            {
                GetComponentInParent<SurfaceEventHandler>().processSurfaceEvent(2);
            }
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        if (autoGenerateStandardSurfaceTypes)
        {
            //Debug.Log(this.transform.rotation.eulerAngles.x);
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

        if (maxPreventReelingLineDistance <= 0f)
        {
            maxPreventReelingLineDistance = 0f;
            limitReelLineMinDistance = false;
        }
    }

    // Update is called once per frame
    void Update()
    {

    }
}