using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(ParticleSystem))]

[RequireComponent(typeof(BoxCollider))]
[RequireComponent(typeof(AudioSource))]
public class Manhole : MonoBehaviour {

    [Header("Cooldown")]
    [SerializeField] private float minCooldown;
    [SerializeField] private float maxCooldown;
    private float nextTime = 0;

    [Header("Water Stream")]
    [SerializeField] private float streamForce;
    private bool isRunning = false;
    private BoxCollider waterCollider;
    private ParticleSystem waterPS;
    private AudioSource waterAS;
    private readonly List<Rigidbody> objectsInStream = new();

    [Header("Manhole Cover")]
    [SerializeField] private GameObject manholeCover;
    private Rigidbody manholeRB; 
    private Transform manholeTransform;
    private Vector3 defaultCoverPos;
    
    void Awake() {
        waterPS = GetComponent<ParticleSystem>();
        waterAS = GetComponent<AudioSource>();
        waterCollider = GetComponent<BoxCollider>();
        defaultCoverPos = manholeCover.transform.position;
        manholeRB = manholeCover.GetComponent<Rigidbody>();
        manholeTransform = manholeCover.transform;
    }

    void OnEnable() {
        transform.position = GameManager.obstacleManager.GetAvailableGiantNode().position;
        nextTime = Time.time + Random.Range(minCooldown, maxCooldown);
    }

    void FixedUpdate() {
        if (manholeTransform.localScale.x < 1f) {
            manholeTransform.localScale += Vector3.one * 0.1f;
        }

        if (isRunning) {
            // Push every object currently caught in the stream.
            foreach (Rigidbody rb in objectsInStream) {
                rb.AddForce(Vector3.up * streamForce, ForceMode.Impulse);
            }
        
            // Stop stream once particle system is finished.
            if (!waterPS.isPlaying) { ToggleStream(false); }
        }

        if (!isRunning && Time.time >= nextTime) {
            nextTime = Time.time + Random.Range(minCooldown, maxCooldown);
            ToggleStream(true);
        }
    }

    private void ToggleStream(bool isOn) {
        isRunning = isOn;
        manholeRB.isKinematic = !isOn;
        waterCollider.enabled = isOn;

        if (isOn) { 
            waterPS.Play();
            waterAS.Play();
        } else {
            // Reset Manhole Cover Position.
            manholeTransform.localScale = Vector3.zero;
            manholeTransform.SetPositionAndRotation(defaultCoverPos, Quaternion.Euler(Vector3.zero));

            // Deactivate Stream.
            objectsInStream.Clear();
            
            // Calculate when to start next stream.
            nextTime = Time.time + Random.Range(minCooldown, maxCooldown);
        }
    }

    private void OnTriggerEnter(Collider other) {
        // Check if the object has a Rigidbody to move or isn't already in the stream.
        Rigidbody rb = other.GetComponent<Rigidbody>();
        if (rb != null && !objectsInStream.Contains(rb)) {
            objectsInStream.Add(rb); // Add to list of objects in the stream.
        }
    }

    private void OnTriggerExit(Collider other) {
        // Remove the exiting object from the stream list.
        Rigidbody rb = other.GetComponent<Rigidbody>();
        if (rb != null && objectsInStream.Contains(rb)) {
            objectsInStream.Remove(rb); // Remove from list of objects in the stream.
        }
    }

}
