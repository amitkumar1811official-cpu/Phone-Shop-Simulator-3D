using System.Collections.Generic;
using UnityEngine;

public enum CustomerPhase { Entering, ToBrowse, Browsing, ToCounter, Waiting, Bargaining, Paying, Leaving, Done }

/// <summary>
/// Phase 4 - one walking, browsing, queueing shopper (driven by CustomerDirector.Tick, not its own Update).
/// Visuals: rigged NPC-pack model (Resources/Customers/NPC_XX) animated procedurally by NpcRigAnimator.
/// </summary>
public class CustomerAgent : MonoBehaviour
{
    public CustomerDef def;
    public CustomerRequest request;
    public CustomerPhase Phase { get; private set; }
    public int queueIndex = -1;
    public bool AtSlot { get; private set; }
    public float patienceLeft;
    public float patienceTotal;
    public float waitTime;
    public float BrowseTimeLeft { get; private set; }
    public float cashierTimer = -1f;
    public string LastReply { get; private set; }
    public int BrowseCount { get; private set; }
    public int SpawnSerial { get; private set; }
    public float TravelDistance { get; private set; }
    public string CurrentSpotLabel { get; private set; }
    public int CurrentSpotIndex { get; private set; }
    public int PendingSpotIndex { get { return pendingSpot; } }
    public int BrowseTarget = 1;      // how many displays this shopper visits before queueing

    public bool IsAtFrontCounter { get { return queueIndex == 0 && AtSlot && (Phase == CustomerPhase.Waiting || Phase == CustomerPhase.Bargaining); } }
    public bool IsFrontWaiting { get { return queueIndex == 0 && AtSlot && Phase == CustomerPhase.Waiting; } }
    public bool InShop { get { return Phase != CustomerPhase.Done && Phase != CustomerPhase.Leaving && Phase != CustomerPhase.Entering; } }
    public bool IsQueued { get { return queueIndex >= 0 && (Phase == CustomerPhase.ToCounter || Phase == CustomerPhase.Waiting || Phase == CustomerPhase.Bargaining); } }

    CustomerDirector director;
    NpcRigAnimator rig;
    readonly List<Vector3> route = new List<Vector3>();
    int routeIndex;
    int pendingSpot = -1;
    float browseDur, browseYaw, payTimer;

    public void Setup(CustomerDirector dir, CustomerDef customerDef, CustomerRequest req, NpcRigAnimator animator, int serial)
    {
        director = dir;
        def = customerDef;
        request = req;
        rig = animator;
        SpawnSerial = serial;
        CurrentSpotIndex = -1;
        CashierTimerReset();
        // Phase 5: Air-Conditioned Showroom upgrade stretches patience by 25% (x1 without it)
        float patMult = (director != null && director.manager != null && director.manager.State != null) ? UpgradeCatalog.PatienceMult(director.manager.State) : 1f;
        patienceTotal = def.patience * patMult;
        patienceLeft = patienceTotal;
        gameObject.name = "Customer_" + def.modelId + "_" + serial;
    }

    // ------------------------------------------------------------ commands (director / bargain UI)
    public void BeginEnter(Vector3 spawnPos, float spawnYaw)
    {
        transform.position = spawnPos;
        transform.rotation = Quaternion.Euler(0f, spawnYaw, 0f);
        route.Clear();
        route.Add(CustomerPlaces.DoorOutside);
        route.Add(CustomerPlaces.DoorInside);
        routeIndex = 0;
        Phase = CustomerPhase.Entering;
    }

    public void WalkToBrowse(int spotIndex, List<Vector3> points, float browseDuration)
    {
        pendingSpot = spotIndex;
        browseDur = browseDuration;
        SetRoute(points);
        Phase = CustomerPhase.ToBrowse;
    }

    public void QueueToCounter(int index, List<Vector3> path)
    {
        queueIndex = index;
        AtSlot = false;
        SetRoute(path);
        Phase = CustomerPhase.ToCounter;
    }

    public void SetQueueIndex(int index)
    {
        queueIndex = index;
        if (index != 0) AtSlot = false;
    }

    public void BeginBargaining()
    {
        if (Phase == CustomerPhase.Waiting || Phase == CustomerPhase.Bargaining)
        {
            Phase = CustomerPhase.Bargaining;
            if (rig != null) rig.SetTalking(true);
        }
    }

    /// <summary>Closes the bargain panel without a deal - the customer keeps waiting at the counter.</summary>
    public void EndBargaining()
    {
        if (rig != null) rig.SetTalking(false);
        if (Phase == CustomerPhase.Bargaining) Phase = CustomerPhase.Waiting;
    }

    public void BeginPaying(float seconds, string reply)
    {
        Phase = CustomerPhase.Paying;
        payTimer = seconds;
        cashierTimer = -1f;
        if (!string.IsNullOrEmpty(reply)) LastReply = reply;
        if (rig != null) { rig.SetTalking(false); rig.PlayGesture(seconds); }
    }

    public void BeginLeave(List<Vector3> path, string reply)
    {
        if (!string.IsNullOrEmpty(reply)) LastReply = reply;
        Phase = CustomerPhase.Leaving;
        AtSlot = false;
        queueIndex = -1;
        cashierTimer = -1f;
        if (rig != null) rig.SetTalking(false);
        if (path != null && path.Count > 0) SetRoute(path);
        else { Phase = CustomerPhase.Done; if (director != null) director.RemoveCustomer(this); }
    }

    public void MarkDone() { Phase = CustomerPhase.Done; queueIndex = -1; AtSlot = false; }

    void SetRoute(IList<Vector3> pts)
    {
        route.Clear();
        if (pts != null) for (int i = 0; i < pts.Count; i++) route.Add(pts[i]);
        routeIndex = 0;
    }

    // ------------------------------------------------------------ per-frame simulation
    public void Tick(float dt)
    {
        float speed = 0f;
        switch (Phase)
        {
            case CustomerPhase.Entering:
                if (MoveAlongRoute(dt, director.walkSpeed, ref speed)) director.OnCustomerInside(this);
                break;
            case CustomerPhase.ToBrowse:
                if (MoveAlongRoute(dt, director.walkSpeed, ref speed)) BeginBrowsing();
                break;
            case CustomerPhase.Browsing:
                FaceYaw(browseYaw, dt, 5f);
                BrowseTimeLeft -= dt;
                if (BrowseTimeLeft <= 0f) director.OnBrowseFinished(this);
                break;
            case CustomerPhase.ToCounter:
                if (MoveAlongRoute(dt, director.walkSpeed, ref speed)) { Phase = CustomerPhase.Waiting; AtSlot = false; }
                break;
            case CustomerPhase.Waiting:
                TickWaiting(dt, ref speed);
                break;
            case CustomerPhase.Bargaining:
                FaceYaw(CustomerPlaces.CounterYaw, dt, 6f);
                AtSlot = queueIndex == 0;
                break;
            case CustomerPhase.Paying:
                FaceYaw(CustomerPlaces.CounterYaw, dt, 5f);
                payTimer -= dt;
                if (payTimer <= 0f) director.SendToExit(this);
                break;
            case CustomerPhase.Leaving:
                if (MoveAlongRoute(dt, director.leaveSpeed, ref speed)) director.RemoveCustomer(this);
                break;
        }
        if (rig != null) rig.SetMotion(speed);
    }

    void TickWaiting(float dt, ref float speed)
    {
        if (queueIndex < 0) return;
        if (queueIndex > 0)
        {
            if (queueIndex >= CustomerPlaces.CounterSlots.Length) queueIndex = CustomerPlaces.CounterSlots.Length - 1;
            bool arrived = MoveToPoint(dt, CustomerPlaces.CounterSlots[queueIndex], director.walkSpeed, ref speed, 0.08f);
            if (arrived) FaceYaw(CustomerPlaces.CounterYaw, dt, 4f);
            AtSlot = false;
            return;
        }
        if (!AtSlot)
        {
            bool arrived = MoveToPoint(dt, CustomerPlaces.CounterSlots[0], director.walkSpeed, ref speed, 0.08f);
            if (arrived)
            {
                AtSlot = true;
                transform.position = CustomerPlaces.CounterSlots[0];
                transform.rotation = Quaternion.Euler(0f, CustomerPlaces.CounterYaw, 0f);
                if (rig != null) rig.SetTalking(false);
                if (director != null) director.OnFrontArrived(this);
            }
            return;
        }
        FaceYaw(CustomerPlaces.CounterYaw, dt, 5f);
        if (director != null && director.IsBargainingWith(this)) return;   // patience pauses while talking
        waitTime += dt;
        patienceLeft -= dt;
        if (patienceLeft <= 0f) director.CustomerWalkout(this, "tired");
    }

    /// <summary>Queue was full when browsing ended: stay a little longer at the display, then ask the director again.</summary>
    public void ExtendBrowse(float seconds, int newSpot = -1)
    {
        if (newSpot >= 0)
        {
            pendingSpot = newSpot;
            var spot = CustomerPlaces.Spots[newSpot];
            CurrentSpotIndex = newSpot;
            CurrentSpotLabel = spot.label;
            browseYaw = spot.yaw;
            transform.position = spot.pos;
        }
        BrowseTimeLeft = seconds;
        if (Phase != CustomerPhase.Browsing) Phase = CustomerPhase.Browsing;
    }

    public void CashierTimerReset() { cashierTimer = -1f; }

    public void SetReply(string reply) { if (!string.IsNullOrEmpty(reply)) LastReply = reply; }

    void BeginBrowsing()
    {
        if (pendingSpot < 0 || pendingSpot >= CustomerPlaces.Spots.Length) { director.OnBrowseFinished(this); return; }
        var spot = CustomerPlaces.Spots[pendingSpot];
        CurrentSpotIndex = pendingSpot;
        CurrentSpotLabel = spot.label;
        browseYaw = spot.yaw;
        BrowseTimeLeft = browseDur;
        BrowseCount++;
        Phase = CustomerPhase.Browsing;
        transform.position = spot.pos;
    }

    // ------------------------------------------------------------ movement helpers
    bool MoveAlongRoute(float dt, float speed, ref float used)
    {
        if (routeIndex >= route.Count) return true;
        Vector3 target = route[routeIndex];
        float stepDist;
        bool arrived = StepTowards(target, dt, speed, ref used, 0.02f, out stepDist);
        if (arrived)
        {
            routeIndex++;
            if (routeIndex >= route.Count) return true;
        }
        return false;
    }

    bool MoveToPoint(float dt, Vector3 target, float speed, ref float used, float stopDistance)
    {
        float stepDist;
        return StepTowards(target, dt, speed, ref used, stopDistance, out stepDist);
    }

    bool StepTowards(Vector3 target, float dt, float speed, ref float used, float stopDistance, out float stepDist)
    {
        stepDist = 0f;
        Vector3 pos = transform.position;
        Vector3 d = target - pos;
        float dy = d.y;
        d.y = 0f;
        float dist = d.magnitude;
        if (dist <= stopDistance)
        {
            transform.position = new Vector3(target.x, target.y, target.z);
            return true;
        }
        float step = speed * dt;
        if (step >= dist)
        {
            transform.position = target;
            stepDist = dist;
            TravelDistance += dist;
            used = speed;
            return true;
        }
        Vector3 dir = d / dist;
        Vector3 next = pos + dir * step;
        next.y = pos.y + dy * (step / dist);
        transform.position = next;
        Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-9f * dt));
        TravelDistance += step;
        used = speed;
        return false;
    }

    void FaceYaw(float yaw, float dt, float rate)
    {
        Quaternion want = Quaternion.Euler(0f, yaw, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-rate * dt));
    }

    /// <summary>Distance to the front counter slot (tests / director helpers).</summary>
    public float DistanceToSlot(int slot)
    {
        int i = Mathf.Clamp(slot, 0, CustomerPlaces.CounterSlots.Length - 1);
        Vector3 a = transform.position, b = CustomerPlaces.CounterSlots[i];
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
