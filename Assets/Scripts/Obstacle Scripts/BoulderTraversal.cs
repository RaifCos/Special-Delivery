using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]

// Script to handle the behaviour of the Boulder and Snowball.
public class BoulderTraversal : MonoBehaviour {
    public float speed;
    [SerializeField] private bool snowball;
    [SerializeField] private bool bowlingBall;
    [SerializeField] private float targetDistance = 25f;
    private bool grounded, beganShrinking;
    private Rigidbody rb;
    private Vector3[] routeNodes = new Vector3[2];
    private float scale = 1f;
    private float height;

    void Awake() { rb = GetComponent<Rigidbody>(); }

    void OnEnable() {
        beganShrinking = false;
        // Create route for the Boulder and set starting position.
        routeNodes = GameManager.instance.GetComponent<ObstacleManager>().GetClosestEdgePath(GameManager.gameplayManager.FindPlayer());
        transform.position = new Vector3(routeNodes[0].x, 25, routeNodes[0].z);
        transform.localScale = new Vector3(1f, 1f, 1f); 
        float highestNode = MathF.Max(routeNodes[0].y, routeNodes[1].y);
        height = snowball ? highestNode + 9f: highestNode + 6f;
        if(bowlingBall) transform.parent.GetComponent<BowlingBall>().PlacePins(routeNodes[0], routeNodes[1]);
    }

    void OnDisable() { StopAllCoroutines(); }

    void FixedUpdate() {
        if (!beganShrinking) { // Only move if the destination node has been reached...
            // ...and the Boulder is on the ground.
            grounded = Mathf.Round(transform.position.y) <= height;
            Vector3 forward = rb.rotation * Vector3.forward;
            float forwardSpeed = Vector3.Dot(forward, rb.linearVelocity);
            if (grounded && forwardSpeed < speed) { // Move Boulder towards the destiation node.
                Vector3 direction = (routeNodes[1] - transform.position).normalized;
                rb.AddForce(direction * speed, ForceMode.Acceleration);
                rb.linearVelocity *= 0.95f;
                RollRotation();
                if (snowball && scale > 0.005f) { SnowballShrink(); }
            }

            // Boulder has arrived at the destination node, so begin shrinking.
            if ((rb.position - routeNodes[1]).sqrMagnitude < targetDistance) {
                StartCoroutine(GameManager.instance.GetComponent<ObstacleManager>().ShrinkAndDestroy(gameObject, false, !snowball));
                // Set momentum of Boulder after it stops rolling.
                rb.linearVelocity = (routeNodes[1] - transform.position).normalized * speed; 
                rb.angularVelocity = Vector3.zero;
                beganShrinking = true;
            }
        }
    }

    // Function to give the Boulder it's "roll" rotation.
    private void RollRotation() {
        Vector3 moveDirection = (routeNodes[1] - transform.position).normalized;
        Vector3 axis = Vector3.Cross(moveDirection, Vector3.up);
        transform.Rotate(axis, -200f * Time.deltaTime, Space.World);
    }

    // Function to shrink the Snowball a small amoung every frame.
    private void SnowballShrink() {
        scale -= 0.0025f;
        transform.localScale = new Vector3(scale, scale, scale);
        speed += 0.15f;
        rb.mass -= 0.015f;
    }
}
