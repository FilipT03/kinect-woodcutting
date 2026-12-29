using TemplateScripts;
using UnityEngine;

public class FallingLog : MonoBehaviour
{
    private Vector3 hinge, lip, axis;
    private float closeAngle, groundY, height, radius;
    private float angle, speed;
    [SerializeField] private AudioClip creaking, thump;
    [SerializeField] private float creakingVolume = 1f, thumpVolume = 1f;

    public void Begin(Vector3 hinge, Vector3 lip, Vector3 direction,
                      float closeAngle, float groundY, float height, float radius)
    {
        this.hinge = hinge;
        this.lip = lip;
        this.closeAngle = closeAngle;
        this.groundY = groundY;
        this.height = height;
        this.radius = radius;
        axis = Vector3.Cross(Vector3.up, direction);
        speed = 5f;
        AudioManager.Instance.PlaySound(creaking, creakingVolume);
    }

    private void Update()
    {
        float acceleration = 1.5f * 9.81f / height * Mathf.Sin(angle * Mathf.Deg2Rad);
        speed += acceleration * Mathf.Rad2Deg * Time.deltaTime;

        float step = speed * Time.deltaTime;
        transform.RotateAround(angle < closeAngle ? hinge : lip, axis, step);
        angle += step;

        // lowest point of the log's top end
        float topY = transform.TransformPoint(0f, height / 2f, 0f).y;
        float tilt = Mathf.Sqrt(Mathf.Max(0f, 1f - transform.up.y * transform.up.y));
        if (speed > 0f && topY - radius * tilt <= groundY)
        {
            if (speed < 10f) enabled = false;
            else speed *= -0.15f;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        AudioManager.Instance.PlaySound(thump, thumpVolume);
    }
}