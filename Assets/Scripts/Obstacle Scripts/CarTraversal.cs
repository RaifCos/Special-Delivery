using UnityEngine;
using System.Collections.Generic;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CarMovement))]
public class CarTraversal : MonoBehaviour {
    [Header("Traversal Variables")]
    [SerializeField] private float distanceThreshold;
    [SerializeField] private float height;

    [Header("Traversal Information")]
    [SerializeField] private int nodeSet;
    [SerializeField] private bool usesBossNodes;
    [SerializeField] private bool ignoreBlockage;
    [SerializeField] private TrafficNode startingNode;

    [Header("Target Following")]
    [SerializeField] private GameObject target;
    [SerializeField] private bool followPlayer;
    [SerializeField] private bool chaseTarget;
    [SerializeField] private float directChaseRange;
    [SerializeField] private float returnToNodeRange;

    private bool isChasing;
    private Vector3 defaultScale;

    private Rigidbody rb;
    private CarMovement cM;
    private TrafficNode currNode, prevNode;
    private LayerMask blockageMask, roadMask;

    void Awake() {
        rb = GetComponent<Rigidbody>();
        cM = GetComponent<CarMovement>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        blockageMask = LayerMask.GetMask("Blockage");
        roadMask = LayerMask.GetMask("Road");
    }

    void Start() {
        defaultScale = transform.localScale;
        if (followPlayer) target = GameManager.gameplayManager.GetPlayer();
        Spawn(startingNode != null ? startingNode : GameManager.obstacleManager.GetStartingNode(nodeSet));
    }

    void FixedUpdate() {
        cM.DecreaseCollisionTimer();
        cM.DecreaseStunTimer();

        if (cM.IsStunned) return;

        Vector3 rayOrigin = transform.position + Vector3.up;
        if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit roadHit, height, roadMask)) return;

        if (!ignoreBlockage && Physics.Raycast(rayOrigin, transform.forward, out RaycastHit hit, 10f, blockageMask)) {
            cM.AdjustTopSpeed(hit.distance);
        } else { cM.AdjustTopSpeed(); }

        UpdateChaseState();

        if (isChasing) {
            if (target != null) cM.DriveToward(roadHit.normal, target.transform.position);
        } else if (currNode != null) {
            if (Vector3.Distance(rb.position, currNode.transform.position) > distanceThreshold) {
                cM.DriveToward(roadHit.normal, currNode.transform.position);
            } else { AdvanceToNextNode(); }
        }
    }

    #region Node Functions
    private void AdvanceToNextNode() {
        TrafficNode next = ChooseNextNode(currNode, prevNode);
        prevNode = currNode;
        if (next != null) currNode = next;
    }

    private TrafficNode ChooseNextNode(TrafficNode from, TrafficNode previous) {
        List<Pathway> paths = from.GetPathways;
        if (paths.Count == 0) return from;

        List<TrafficNode> candidates = new();
        foreach (Pathway p in paths) {
            TrafficNode n = p.GetNextNode();
            if ((n != previous || paths.Count == 1) && IsNodeUsable(n)) candidates.Add(n);
        }

        if (candidates.Count == 0) return paths.Count == 1 ? paths[0].GetNextNode() : from.GetNextNode(previous);

        if (candidates.Count > 1 && target != null) {
            TrafficNode step = FindRouteStep(from, previous, FindNearestRoad(target.transform.position));
            if (step != null) return step;
        }

        return candidates[Random.Range(0, candidates.Count)];
    }

    #endregion

    #region Route Planning Functions
    private TrafficNode FindRouteStep(TrafficNode from, TrafficNode previous, (TrafficNode a, TrafficNode b, Vector3 point) goal) {
        var open = new List<(TrafficNode node, TrafficNode prev, TrafficNode first, float cost)> { (from, previous, null, 0f) };
        var visited = new HashSet<(TrafficNode, TrafficNode)>();

        while (open.Count > 0) {
            int cheapest = 0;
            for (int i = 1; i < open.Count; i++) if (open[i].cost < open[cheapest].cost) cheapest = i;
            var s = open[cheapest];
            open.RemoveAt(cheapest);

            if (s.node == null) return s.first;
            if (!visited.Add((s.node, s.prev))) continue;

            var paths = s.node.GetPathways;
            foreach (Pathway p in paths) {
                TrafficNode next = p.GetNextNode();
                if (next == null || (next == s.prev && paths.Count > 1) || !IsNodeUsable(next)) continue;

                TrafficNode first = s.first == null ? next : s.first;
                if ((s.node == goal.a && next == goal.b) || (s.node == goal.b && next == goal.a))
                    open.Add((null, null, first, s.cost + Vector3.Distance(s.node.GetPos(), goal.point)));
                open.Add((next, s.node, first, s.cost + p.GetDistance()));
            }
        }
        return null;
    }

    private (TrafficNode a, TrafficNode b, Vector3 point) FindNearestRoad(Vector3 worldPos) {
        (TrafficNode a, TrafficNode b, Vector3 point) best = default;
        float bestDist = Mathf.Infinity;

        foreach (TrafficNode a in GameManager.obstacleManager.GetNodeSet(nodeSet)) {
            if (a == null || !IsNodeUsable(a)) continue;
            foreach (Pathway p in a.GetPathways) {
                TrafficNode b = p.GetNextNode();
                if (!IsNodeUsable(b)) continue;

                Vector3 ab = b.GetPos() - a.GetPos();
                float t = Mathf.Clamp01(Vector3.Dot(worldPos - a.GetPos(), ab) / ab.sqrMagnitude);
                Vector3 point = a.GetPos() + ab * t;
                float d = Vector3.Distance(worldPos, point);
                if (d < bestDist) { bestDist = d; best = (a, b, point); }
            }
        }
        return best;
    }

    private bool IsNodeUsable(TrafficNode node) => usesBossNodes || !node.IsBossNode();

    #endregion

    #region Chase Functions
    private void UpdateChaseState() {
        if (!chaseTarget || target == null) return;

        float distToTarget = Vector3.Distance(rb.position, target.transform.position);
        if (!isChasing && distToTarget <= directChaseRange) { isChasing = true; }
        else if (isChasing && distToTarget > returnToNodeRange) {
            isChasing = false;
            ReattachToNodeSystem();
        }
    }
    public void ChangeTarget(GameObject input) => target = input;

    #endregion

    #region Recovery Functions
    public void ReattachToNodeSystem() {
        if (currNode != null && IsPathClear(currNode)) return;

        Vector3 heading = rb.linearVelocity.sqrMagnitude > 0.25f ? rb.linearVelocity.normalized : transform.forward;
        TrafficNode best = null;
        float bestScore = Mathf.Infinity;

        foreach (TrafficNode node in GameManager.obstacleManager.GetNodeSet(nodeSet)) {
            if (node == null || node == prevNode || !IsNodeUsable(node) || !IsPathClear(node)) continue;

            Vector3 toNode = node.transform.position - rb.position;
            float score = toNode.magnitude * (Vector3.Dot(heading, toNode) >= 0f ? 1f : 2.5f);
            if (score < bestScore) { bestScore = score; best = node; }
        }

        if (best == null) best = prevNode;
        if (best == null) return;

        prevNode = currNode != null ? currNode : best;
        currNode = best;
    }

    private bool IsPathClear(TrafficNode node) {
        Vector3 toNode = node.transform.position - rb.position;
        return toNode.magnitude < 0.01f
            || !Physics.Raycast(rb.position + Vector3.up, toNode.normalized, toNode.magnitude, blockageMask);
    }

    public IEnumerator CarReset() {
        yield return GameManager.obstacleManager.ShrinkObject(gameObject);
        Spawn(GameManager.obstacleManager.GetStartingNode(nodeSet));
        transform.localScale = defaultScale;
    }

    private void Spawn(TrafficNode start) {
        prevNode = start;
        currNode = start.GetNextNode();
        if (currNode == null) currNode = start;
        rb.position = start.GetPos() + (Vector3.up * 2f);

        Vector3 dir = (currNode.GetPos() - rb.position).normalized;
        if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
    }

    #endregion
}