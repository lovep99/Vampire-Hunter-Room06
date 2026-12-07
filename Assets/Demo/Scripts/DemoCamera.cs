using UnityEngine;
public class DemoCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0, 10, -10);
    public bool confineToNave;
    public Vector2 focusZLimits;
    void LateUpdate()
    {
        if (!target) return;
        var focus = target.position;
        if (confineToNave) focus.z = Mathf.Clamp(focus.z, focusZLimits.x, focusZLimits.y);
        transform.position = focus + offset;
        transform.LookAt(focus);
    }
}
