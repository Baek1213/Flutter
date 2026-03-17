using UnityEngine;

public class Followcam : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(-0.5f, 0, -10);

    void Update()
    {
        if (!target) return;

        float posX = (target.position.x < 0f) ? offset.x : target.position.x + offset.x;
        transform.position = new Vector3(posX, offset.y, offset.z);
    }
}
