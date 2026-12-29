using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GolfBall : MonoBehaviour {

    [SerializeField] private GameObject golfClub; 
    private Rigidbody rb;
    private bool hit = false;

    void Awake() {
        rb = GetComponent<Rigidbody>();
    }
    void OnEnable() {
        hit = false;
        rb.isKinematic = true;
        transform.localScale = Vector3.one * 0.1f;
        transform.localPosition = Vector3.zero + (Vector3.up * -34f);
    }

    void FixedUpdate() {
        if (transform.localScale.x < 1f && !hit) {
            transform.localScale += Vector3.one * 0.1f;
        }
    }

    void OnTriggerEnter(Collider other) {
        if (other.gameObject == golfClub) { 
            rb.isKinematic = false;
            hit = true;
            StartCoroutine(GameManager.obstacleManager.ShrinkAndDestroy(gameObject, false, true));
        }
    }

}
