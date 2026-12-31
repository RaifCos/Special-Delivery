using UnityEngine;

[RequireComponent(typeof(Rigidbody))]

// Script to handle the behaviour of the Dumpster.
public class DumpsterTraversal : MonoBehaviour
{
    [SerializeField] private float speed;

    private float totalSpeed;
    private float topHeight;
    private bool grounded, beganShrinking;
    private Rigidbody rb;
    private Vector3[] routeNodes = new Vector3[2];

    void Awake() { rb = GetComponent<Rigidbody>(); }

    void OnEnable() {
        // Create route for the Dumpster and set starting position.
        routeNodes = GameManager.instance.GetComponent<ObstacleManager>().GetEdgePath();
        topHeight = Mathf.Max(routeNodes[0].y, routeNodes[1].y) + 8f;
        transform.position = new Vector3(routeNodes[0].x, 150, routeNodes[0].z);
        transform.localScale = new Vector3(1f, 1f, 1f); 
        totalSpeed = speed;
        beganShrinking = false;
    }

    void OnDisable() { StopAllCoroutines(); }

    void FixedUpdate() {
        if (!beganShrinking) { // Only move if the destination node has been reached...
            // ...and the Dumpster is on the ground.
            grounded = transform.position.y <= topHeight;
            Vector3 forward = rb.rotation * Vector3.forward;
            float forwardSpeed = Vector3.Dot(forward, rb.linearVelocity);
            if (grounded && forwardSpeed < totalSpeed) { 
                rb.MovePosition(Vector3.MoveTowards(transform.position, routeNodes[1], totalSpeed * Time.deltaTime));
                totalSpeed += totalSpeed * 0.004f; // Increase Speed every frame.
            }
            LookRotation();
            // Dumpster has arrived at the destination node, so begin shrinking.
            if (Vector3.Distance(rb.position, routeNodes[1]) < 3f) {
                StartCoroutine(GameManager.instance.GetComponent<ObstacleManager>().ShrinkAndDestroy(gameObject, false, true));
                // Set momentum of Dumpster after it stops moving.
                rb.linearVelocity = (routeNodes[1] - transform.position).normalized * totalSpeed; 
                rb.angularVelocity = Vector3.zero;
                beganShrinking = true;
            }
        }
    }

    // Function to set the rotation of the Dumpster to face the destination node.
    private void LookRotation() {
        Vector3 direction = (routeNodes[1] - transform.position).normalized;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 3f * Time.deltaTime);
    }
}
