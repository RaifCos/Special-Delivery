using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class Wind : MonoBehaviour {
    
    [Header("Wind")]
    [SerializeField] private float windForce;
    private readonly List<Rigidbody> objectsInWind = new();
    private ParticleSystem windPS;

    void Awake() => windPS = GetComponent<ParticleSystem>();

    void OnEnable() {
        transform.SetPositionAndRotation (
            GameManager.obstacleManager.GetNearestNode(1, -1f).transform.position,
            Quaternion.Euler(0f, Random.Range(0f, 360f), 30f)
        );
        windPS.Play();
    }

    void FixedUpdate() {
        if (!windPS.isPlaying) {
            gameObject.SetActive(false);
            return;
        }

        // Remove any objects that have been destroyed while in range. 
        objectsInWind.RemoveAll(rb => rb == null || !rb.gameObject.activeInHierarchy);

        foreach (Rigidbody rb in objectsInWind) {
            rb.AddForce(transform.right * windForce, ForceMode.Acceleration);
        }
    }

    private void OnTriggerEnter(Collider other) {
        // Check if the object has a Rigidbody to move or isn't already in the Wind.
        Rigidbody rb = other.GetComponent<Rigidbody>();
        if (rb != null && !objectsInWind.Contains(rb)) {
            objectsInWind.Add(rb); // Add to list of objects in the Wind.
        }
    }

    private void OnTriggerExit(Collider other) {
        // Remove the exiting object from the Wind list.
        Rigidbody rb = other.GetComponent<Rigidbody>();
        if (rb != null && objectsInWind.Contains(rb)) {
            objectsInWind.Remove(rb); // Remove from list of objects in the Wind.
        }
    }

}
