using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    public GameObject target;
    public float damping = 20;

    Vector3 cameraOffset;

    // Start is called before the first frame update
    void Start()
    {
        cameraOffset = new Vector3(0.0f, 1.4f, -7.0f);
    }

    // Update is called once per frame
    void LateUpdate()
    {
        float currentAngle = transform.eulerAngles.y;
        float desiredAngle = target.transform.eulerAngles.y;

        float angle = Mathf.LerpAngle(currentAngle, desiredAngle, Time.deltaTime * damping);

        Vector3 focus = new Vector3(target.transform.position.x, target.transform.position.y, target.transform.position.z + 4.0f);

        Quaternion rotation = Quaternion.Euler(0, angle, 0);
        focus = target.transform.position + (rotation * (focus - target.transform.position));
        transform.position = focus + (rotation * cameraOffset);

        transform.LookAt(focus);
    }
}
