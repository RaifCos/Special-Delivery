using System.Collections;
using UnityEngine;

public class WreckingBall : MonoBehaviour {
    private static WaitForSeconds _waitTime;
    [SerializeField] private float waitTime = 20f; 
    [SerializeField] private float height; 
    [SerializeField] private GameObject golfball;

    void OnEnable() {
        transform.localScale = Vector3.one; 

        Transform trans = GameManager.obstacleManager.GetMiddleNode();
        transform.SetPositionAndRotation(trans.position, trans.rotation);
        transform.position += Vector3.up * height;

        float zRotation = Random.value < 0.5f ? 170f : -170f;
        transform.GetChild(0).rotation = Quaternion.Euler(0f, 0f, zRotation);

        if (golfball != null) { golfball.SetActive(true); }

        _waitTime = new(waitTime);
        StartCoroutine(BallCountdown());
    }

    void OnDisable() { StopAllCoroutines(); }

    private IEnumerator BallCountdown() {
        yield return _waitTime;
        StartCoroutine(GameManager.obstacleManager.ShrinkAndDestroy(gameObject, false, true));
    }

}