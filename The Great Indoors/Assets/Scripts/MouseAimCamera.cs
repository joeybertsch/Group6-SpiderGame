using UnityEngine;

public class MouseAimCamera : MonoBehaviour
{
    public GameObject target;
    public bool locked;
    public bool noSpin;
    public bool stopped;

    float XRotateSpeed = 0.9f;
    float YRotateSpeed = 0.8f;

    float cameraPitch = 0f;

    Vector3 cameraOffset;

    float desiredAngle;

    // Start is called before the first frame update
    void Start()
    {
        locked = false;
        noSpin = false;
        stopped = false;
        cameraOffset = new Vector3(0.0f, 1.4f, -7.0f);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Update is called once per frame
    void LateUpdate()
    {
        float horizontal = Input.GetAxis("Mouse X") * XRotateSpeed;
        float vertical = Input.GetAxis("Mouse Y") * YRotateSpeed;

        if (!stopped)
        {
            cameraPitch += vertical;
        }

        if (!locked && !stopped)
        {
            target.GetComponent<SpiderLogic>().facingAngle += horizontal;
            target.transform.Rotate(0, horizontal, 0);
        }

        if (cameraPitch > 80f)
        {
            cameraPitch = 80f;
        }
        if (cameraPitch < -76f)
        {
            cameraPitch = -76f;
        }


        Vector3 focus = new Vector3(target.transform.position.x, target.transform.position.y, target.transform.position.z + 4.0f);

        if (!noSpin)
        {
            desiredAngle = target.transform.eulerAngles.y;
        }

        Quaternion rotation = Quaternion.Euler(-cameraPitch, desiredAngle, 0);

        focus = target.transform.position + (rotation * (focus - target.transform.position));
        transform.position = focus + (rotation * cameraOffset);
        transform.LookAt(focus);
        if (target.transform.position.y - this.transform.position.y > 0)
        {
            transform.position = new Vector3(this.transform.position.x, target.transform.position.y, this.transform.position.z);
        }
    }
}
