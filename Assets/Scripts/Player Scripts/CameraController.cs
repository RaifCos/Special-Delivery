using System.Collections;
using UnityEngine;

public class CameraController : MonoBehaviour {

    [Header("Camera Following")]
    [SerializeField] float distance = 20;
    [SerializeField] float height = 2.5f;
    [SerializeField] float smoothTime = 0.4f;
    Vector3 lookTarget, lookTargetVelocity, currentVelocity;

    [Header("Clip Prevention")]
    [SerializeField] LayerMask collisionMask;
    [SerializeField] float collisionRadius = 0.3f;

    [Header("Knockback Recovery")]
    [SerializeField] float minDistance = 6f;
    [SerializeField] float recoverySmoothtime = 0.25f;
    [SerializeField] float recoveryThreshold = 0.5f;
    float yaw, targetYaw, yawVelocity;

    [Header("Cutscenes")]
    [SerializeField] float openingTime = 4f;
    private float openingSmoothTime, actualOpeningTime;
    private bool openingFinsihed = false;

    private void Start() {
        actualOpeningTime = GameManager.instance.GetDifficulty() == 2? 6f: openingTime;
        openingSmoothTime = actualOpeningTime / 3f;
        yaw = targetYaw = GetYaw();
        StartCoroutine(OpeningCamera());
    }

    private void LateUpdate() {
        if (!openingFinsihed) MoveCamera(openingSmoothTime);
        else if (GameManager.gameplayManager.IsPlaying()) MoveCamera(smoothTime);
    }

    private float GetYaw() {
        Vector3 forward = transform.forward;
        return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
    }

    private void MoveCamera(float sT) {
        // Make sure Van is upright. 
        if (transform.up.y > recoveryThreshold) targetYaw = GetYaw();

        // Avoid clipping into the van by orbiting around it.
        yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, recoverySmoothtime);
        Vector3 heading = Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        // Calculate where the camera should ideally be now.
        Vector3 desiredPosition = transform.position - heading * distance + Vector3.up * height;
        Vector3 dirToCamera = (desiredPosition - transform.position).normalized;
        float desiredDistance = Vector3.Distance(transform.position, desiredPosition);

        // Check for any level objects that the camera should avoid clipping into.
        if (Physics.SphereCast(
                transform.position,
                collisionRadius,
                dirToCamera,
                out RaycastHit hit,
                desiredDistance,
                collisionMask))
        { desiredPosition = transform.position + dirToCamera * hit.distance; }

        // Calculate SmoothDamp for moving towards the desired position.
        Vector3 target = Vector3.SmoothDamp(
            Camera.main.transform.position,
            desiredPosition,
            ref currentVelocity,
            sT);

        // Prevent van from colliding with camera.
        if (openingFinsihed) {
            float along = Vector3.Dot(target - transform.position, heading);
            if (along > -minDistance) target -= heading * (along + minDistance);
        }

        // Rotate Camera to look at the van.
        target.y = Mathf.Max(target.y, 4);
        Camera.main.transform.position = target;

        Vector3 lookOffset = Vector3.up * height;
        lookTarget = Vector3.SmoothDamp(
            lookTarget,
            transform.position + lookOffset,
            ref lookTargetVelocity,
            sT);

        Camera.main.transform.LookAt(lookTarget);
    }

    private IEnumerator OpeningCamera() {
        yield return new WaitForSeconds(actualOpeningTime);
        openingFinsihed = true;
        GameManager.gameplayManager.StartGame();
    }
}