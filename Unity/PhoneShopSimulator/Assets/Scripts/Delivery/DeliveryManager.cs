using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Phase 6 - the supplier delivery pipeline. The ORDERS tab of the Shop Computer places a stock
/// order; a delivery van drives in from the east street and parks at the warehouse shutter, the
/// warehouse worker unloads cardboard boxes and stacks them inside the shutter, and the ordered
/// stock is added to the shop. One van runs at a time (extra orders queue up, max 3 pending).
/// The pending queue survives save/load (ShopState.pendingOrders / SaveData.orders).
/// </summary>
public class DeliveryManager : MonoBehaviour
{
    public static DeliveryManager Instance { get; private set; }

    [Header("Refs (wired by Phase6Setup)")]
    public ShopManager manager;
    public GameHUD hud;
    public CustomerDirector customers;   // HUD toast notifications
    public GameObject vanPrefab;         // scaled/materialised van carrying DeliveryVan (+wheels)
    public Transform vanSpawn;           // far east on the street
    public Transform vanApproach;        // slow-down point in front of the warehouse
    public Transform vanStop;            // parked at the shutter, facing it
    public Transform vanExit;            // drives off east and despawns
    public Transform workerIdle;         // where the warehouse worker waits
    public Transform boxStack;           // inside the shutter, where boxes get stacked

    [Header("Tuning")]
    public string workerModelId = DeliveryCatalog.WorkerModelId;
    public float vanSpeed = 7f;
    public float workerSpeed = 1.8f;
    public float timeScale = 1f;         // tests raise this to fast-forward the pipeline
    public int maxBoxesInWorld = 18;
    public float carryHeight = 0.92f;
    public float carryForward = 0.34f;

    public DeliveryOrder Active { get; private set; }
    public int QueuedCount { get { return queue.Count; } }
    public int PlacedTotal { get; private set; }
    public int DeliveredTotal { get; private set; }
    public GameObject VanInstance { get; private set; }
    public GameObject WorkerNpc { get; private set; }
    public NpcRigAnimator WorkerRig { get; private set; }
    public int BoxesInWorld { get { return boxes.Count; } }
    public Vector3 FirstBoxPos { get { return boxes.Count > 0 ? boxes[0].transform.position : Vector3.zero; } }

    readonly List<DeliveryOrder> queue = new List<DeliveryOrder>();
    readonly List<GameObject> boxes = new List<GameObject>();
    Material boxMat, boxMatAlt, tapeMat;
    bool pipelineRunning;
    int orderSerial;
    int boxSerial;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (manager == null) manager = ShopManager.Instance;
        if (customers == null) customers = FindFirstObjectByType<CustomerDirector>();
        SpawnWorker();

        // resume orders that were pending when the game was saved (cash was already paid)
        var st = manager != null ? manager.State : null;
        int resumed = 0;
        if (st != null && st.pendingOrders != null)
        {
            for (int i = 0; i < st.pendingOrders.Count; i++)
            {
                var o = st.pendingOrders[i];
                if (o == null || ShopCatalog.Find(o.productId) == null) continue;
                orderSerial = Mathf.Max(orderSerial, ParseSerial(o.code));
                o.status = "Placed";
                o.progress01 = 0f;
                queue.Add(o);
                resumed++;
            }
        }
        if (queue.Count > 0) StartCoroutine(Pipeline());
        Debug.Log("DELIVERY_START resumed=" + resumed + " workerReady=" + (WorkerRig != null && WorkerRig.RigReady) +
                  " prefab=" + (vanPrefab != null));
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------ placing orders
    public bool PlaceOrder(string productId, int qty, out string error)
    {
        error = "";
        if (manager == null || manager.State == null) { error = "Shop not ready"; return false; }
        var p = ShopCatalog.Find(productId);
        if (p == null) { error = "Unknown product"; return false; }
        if (qty < 1 || qty > 100) { error = "Order quantity must be between 1 and 100"; return false; }
        if (queue.Count >= DeliveryCatalog.MaxQueued) { error = "Delivery van busy - at most " + DeliveryCatalog.MaxQueued + " orders can wait"; return false; }
        int fee = DeliveryCatalog.DeliveryFee;
        int total = p.cost * qty + fee;
        if (manager.State.cash < total)
        {
            error = "Not enough cash: need " + Money.Format(total) + " for " + p.DisplayName + " x" + qty + " (incl. " + Money.Format(fee) + " delivery)";
            return false;
        }

        manager.State.cash -= total;
        PlacedTotal++;
        orderSerial++;
        var o = new DeliveryOrder
        {
            code = "ORD-" + orderSerial.ToString("00000"),
            productId = productId,
            productName = p.DisplayName,
            qty = qty,
            unitCost = p.cost,
            fee = fee,
            totalPaid = total,
            boxes = DeliveryCatalog.BoxCountFor(qty),
            day = manager.State.day,
            status = "Placed",
            progress01 = 0f,
        };
        queue.Add(o);
        SyncPending();
        manager.SaveNow();
        manager.RaiseChanged();
        Toast("Order placed: " + o.productName + " x" + qty + " - the van is on its way to your warehouse");
        if (!pipelineRunning) StartCoroutine(Pipeline());
        error = "";
        return true;
    }

    // ------------------------------------------------------------ pipeline
    IEnumerator Pipeline()
    {
        pipelineRunning = true;
        while (queue.Count > 0)
        {
            Active = queue[0];
            queue.RemoveAt(0);
            yield return RunOneDelivery(Active);
            Active = null;
            SyncPending();
            if (manager != null) { manager.SaveNow(); manager.RaiseChanged(); }
        }
        pipelineRunning = false;
    }

    IEnumerator RunOneDelivery(DeliveryOrder o)
    {
        if (vanPrefab == null || vanSpawn == null || vanStop == null)
        {
            // config missing - still deliver the stock so the player never loses paid cash
            FinishOrder(o);
            yield break;
        }

        var van = Instantiate(vanPrefab, vanSpawn.position, vanSpawn.rotation);
        VanInstance = van;
        var dv = van.GetComponent<DeliveryVan>();
        if (dv == null) dv = van.AddComponent<DeliveryVan>();
        dv.speed = vanSpeed;
        dv.SetRoute(new[] { vanApproach != null ? vanApproach.position : vanStop.position, vanStop.position }, vanStop.eulerAngles.y);

        o.status = "Arriving";
        o.progress01 = 0.10f;
        Toast("Delivery van arriving: " + o.productName + " x" + o.qty + " (Day " + o.day + ", " + o.code + ")");

        float t = 0f;
        while (!dv.Arrived && t < 90f) { t += Time.deltaTime; yield return null; }
        if (!dv.Arrived)
        {
            van.transform.position = vanStop.position;
            van.transform.rotation = Quaternion.Euler(0f, vanStop.eulerAngles.y, 0f);
        }

        o.status = "Unloading";
        o.progress01 = 0.40f;

        // worker walks to the rear of the parked van
        Vector3 vanPos = vanStop.position;
        Vector3 rear = vanPos - vanStop.forward * 2.9f + vanStop.right * 0.9f;
        if (WorkerNpc != null) yield return WorkerWalkTo(rear, vanPos);

        // unload one cardboard box at a time: pick at the van, carry to the stack inside the shutter
        for (int i = 0; i < o.boxes; i++)
        {
            if (WorkerNpc == null) break;
            var box = NewBox();
            box.transform.position = rear + vanStop.forward * 0.4f + Vector3.up * 0.20f;
            box.transform.rotation = Quaternion.Euler(0f, vanStop.eulerAngles.y, 0f);
            if (WorkerRig != null) WorkerRig.PlayGesture(1.0f);
            yield return ScaledWait(0.7f);
            yield return WorkerCarryTo(box, StackSlot(i));
            o.progress01 = 0.40f + 0.50f * (i + 1) / Mathf.Max(1, o.boxes);
        }

        FinishOrder(o);
        Toast("Delivered: " + o.productName + " x" + o.qty + " stocked in your warehouse");

        // worker returns to his post beside the shutter
        if (WorkerNpc != null && workerIdle != null) yield return WorkerWalkTo(workerIdle.position, vanStop.position);

        // van drives off east and despawns
        if (dv != null && vanExit != null)
        {
            dv.SetRoute(new[] { vanApproach != null ? vanApproach.position : vanExit.position, vanExit.position }, vanExit.eulerAngles.y);
            float t2 = 0f;
            while (!dv.Arrived && t2 < 90f) { t2 += Time.deltaTime; yield return null; }
        }
        Destroy(van);
        VanInstance = null;
    }

    void FinishOrder(DeliveryOrder o)
    {
        var st = manager != null ? manager.State : null;
        if (st != null)
        {
            var it = st.Item(o.productId);
            if (it != null) it.stock += o.qty;
        }
        o.status = "Delivered";
        o.progress01 = 1f;
        DeliveredTotal++;
        if (manager != null) { manager.SaveNow(); manager.RaiseChanged(); }
        Debug.Log("DELIVERY_DONE code=" + o.code + " product=" + o.productId + " qty=" + o.qty);
    }

    // ------------------------------------------------------------ worker helpers
    void SpawnWorker()
    {
        if (workerIdle == null) return;
        var root = new GameObject("DeliveryWorker_" + workerModelId);
        root.transform.SetParent(transform, false);
        root.transform.position = workerIdle.position;
        root.transform.rotation = Quaternion.Euler(0f, workerIdle.eulerAngles.y, 0f);
        root.SetActive(false);
        NpcFactory.Create(workerModelId, root.transform);
        WorkerRig = root.AddComponent<NpcRigAnimator>();
        WorkerRig.CacheRig();
        root.SetActive(true);
        WorkerNpc = root;
        Debug.Log("DELIVERY_WORKER_SPAWN model=" + workerModelId + " bones=" + WorkerRig.BoneCount +
                  " rigReady=" + WorkerRig.RigReady + " pos=" + V(root.transform.position));
    }

    IEnumerator WorkerWalkTo(Vector3 target, Vector3 facePoint)
    {
        yield return WalkBody(target, null);
        if (WorkerNpc != null)
            WorkerNpc.transform.rotation = Quaternion.Euler(0f, YawTo(WorkerNpc.transform.position, facePoint), 0f);
    }

    IEnumerator WorkerCarryTo(GameObject box, Vector3 slot)
    {
        if (WorkerNpc == null || box == null) yield break;
        yield return WalkBody(slot, box);
        box.transform.position = slot + Vector3.up * 0.19f;
        float jitter = (boxSerial * 7) % 21 - 10f;
        box.transform.rotation = Quaternion.Euler(0f, boxStack.eulerAngles.y + jitter, 0f);
        boxes.Add(box);
        while (boxes.Count > maxBoxesInWorld)
        {
            var old = boxes[0];
            boxes.RemoveAt(0);
            if (old != null) Destroy(old);
        }
    }

    IEnumerator WalkBody(Vector3 target, GameObject carry)
    {
        if (WorkerNpc == null) yield break;
        Vector3 from = WorkerNpc.transform.position;
        float dist = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(target.x, target.z));
        float speed = workerSpeed * Mathf.Max(0.5f, timeScale);
        float dur = Mathf.Max(0.30f, dist / speed);
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            Vector3 pos = Vector3.Lerp(from, target, k);
            pos.y = target.y;
            WorkerNpc.transform.position = pos;
            Vector2 d2 = new Vector2(target.x - from.x, target.z - from.z);
            if (d2.sqrMagnitude > 0.0025f)
            {
                float yaw = Mathf.Atan2(d2.x, d2.y) * Mathf.Rad2Deg;
                WorkerNpc.transform.rotation = Quaternion.Slerp(WorkerNpc.transform.rotation, Quaternion.Euler(0f, yaw, 0f), Time.deltaTime * 8f);
            }
            if (WorkerRig != null) WorkerRig.SetMotion(workerSpeed);
            if (carry != null) CarryPose(carry);
            yield return null;
        }
        WorkerNpc.transform.position = new Vector3(target.x, target.y, target.z);
        if (WorkerRig != null) WorkerRig.SetMotion(0f);
    }

    void CarryPose(GameObject box)
    {
        if (box == null || WorkerNpc == null) return;
        Vector3 f = WorkerNpc.transform.forward;
        box.transform.position = WorkerNpc.transform.position + f * carryForward + Vector3.up * carryHeight;
        box.transform.rotation = Quaternion.Euler(0f, WorkerNpc.transform.eulerAngles.y, 0f);
    }

    IEnumerator ScaledWait(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.deltaTime * timeScale; yield return null; }
    }

    // ------------------------------------------------------------ boxes
    GameObject NewBox()
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "DeliveryBox_" + (++boxSerial);
        var col = box.GetComponent<Collider>();
        if (col != null) Destroy(col);
        if (boxMat == null) boxMat = MakeBoxMat("P6_Cardboard", new Color(0.55f, 0.35f, 0.19f), 0.10f);
        if (boxMatAlt == null) boxMatAlt = MakeBoxMat("P6_CardboardB", new Color(0.63f, 0.42f, 0.24f), 0.14f);
        var r = box.GetComponent<Renderer>();
        r.sharedMaterial = (boxSerial % 2 == 1) ? boxMat : boxMatAlt;
        r.shadowCastingMode = ShadowCastingMode.On;
        r.receiveShadows = true;
        box.transform.localScale = new Vector3(0.55f, 0.38f, 0.42f);

        // packing tape: a strip across the top and down the upper half of the front/back faces
        // (children live in the unit-cube local space of the box, so their scale is relative)
        if (tapeMat == null) tapeMat = MakeBoxMat("P6_PackingTape", new Color(0.80f, 0.69f, 0.47f), 0.30f);
        AddBoxBand(box.transform, "TapeTop", new Vector3(0f, 0.506f, 0f), new Vector3(0.16f, 0.022f, 1.01f), tapeMat);
        AddBoxBand(box.transform, "TapeFront", new Vector3(0f, 0.252f, 0.507f), new Vector3(0.16f, 0.5f, 0.024f), tapeMat);
        AddBoxBand(box.transform, "TapeBack", new Vector3(0f, 0.252f, -0.507f), new Vector3(0.16f, 0.5f, 0.024f), tapeMat);
        return box;
    }

    static void AddBoxBand(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
    {
        var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
        band.name = name;
        var c = band.GetComponent<Collider>();
        if (c != null) { c.enabled = false; Destroy(c); }
        band.transform.SetParent(parent, false);
        band.transform.localPosition = localPos;
        band.transform.localScale = localScale;
        var br = band.GetComponent<Renderer>();
        br.sharedMaterial = mat;
        br.shadowCastingMode = ShadowCastingMode.Off;
        br.receiveShadows = false;
    }

    static Material MakeBoxMat(string name, Color c, float smooth)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(sh);
        m.name = name;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        return m;
    }

    Vector3 StackSlot(int i)
    {
        const int perRow = 3;
        int col = i % perRow, row = i / perRow;
        return boxStack.position + boxStack.right * ((col - 1) * 0.68f) + boxStack.forward * (row * 0.62f);
    }

    // ------------------------------------------------------------ misc
    void SyncPending()
    {
        var st = manager != null ? manager.State : null;
        if (st == null) return;
        st.pendingOrders.Clear();
        if (Active != null) st.pendingOrders.Add(Active);
        for (int i = 0; i < queue.Count; i++) st.pendingOrders.Add(queue[i]);
    }

    static int ParseSerial(string code)
    {
        if (string.IsNullOrEmpty(code)) return 0;
        int idx = code.LastIndexOf('-');
        int n;
        return int.TryParse(idx >= 0 ? code.Substring(idx + 1) : code, out n) ? n : 0;
    }

    static float YawTo(Vector3 from, Vector3 to)
    {
        float y = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        if (y < 0f) y += 360f;
        return y;
    }

    static string V(Vector3 p) { return string.Format("({0:F2},{1:F2},{2:F2})", p.x, p.y, p.z); }

    void Toast(string msg)
    {
        Debug.Log("DELIVERY_TOAST " + msg);
        if (customers != null) customers.ShowToast(msg, 3.2f);
    }
}

/// <summary>Drives the delivery van along a simple waypoint route and spins its wheels.</summary>
public class DeliveryVan : MonoBehaviour
{
    public float speed = 7f;
    public Transform[] wheels;
    public float wheelRadius = 0.34f;

    public bool Arrived { get; private set; }

    Vector3[] route;
    int idx;
    float endYaw;
    bool moving;

    void Awake()
    {
        EnsureWheels();
    }

    /// <summary>
    /// Cross-prefab Transform references are not kept when the van prefab is rebuilt, so collect the
    /// road wheels by node name at runtime (the FBX also has steeringWheel_ply - that one must not spin).
    /// </summary>
    public void EnsureWheels()
    {
        if (wheels != null && wheels.Length > 0) return;
        var found = new List<Transform>();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            string n = r.name.ToLowerInvariant();
            if (n.Contains("wheel") && !n.Contains("steer")) found.Add(r.transform);
        }
        wheels = found.ToArray();
        if (wheelRadius <= 0.05f) wheelRadius = 0.34f;
        Debug.Log("DELIVERY_VAN_WHEELS n=" + wheels.Length + " radius=" + wheelRadius);
    }

    public void SetRoute(Vector3[] points, float finalYaw)
    {
        route = points;
        idx = 0;
        endYaw = finalYaw;
        Arrived = false;
        moving = route != null && route.Length > 0;
        if (!moving) Arrived = true;
    }

    void Update()
    {
        if (!moving || route == null) return;
        Vector3 target = route[idx];
        float step = speed * Time.deltaTime;
        Vector3 next = Vector3.MoveTowards(transform.position, target, step);
        Vector3 dir = next - transform.position;
        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion want = Quaternion.LookRotation(dir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, Time.deltaTime * 5f);
        }
        transform.position = next;
        SpinWheels(step);
        if ((transform.position - target).sqrMagnitude < 0.01f)
        {
            idx++;
            if (idx >= route.Length)
            {
                moving = false;
                Arrived = true;
                transform.rotation = Quaternion.Euler(0f, endYaw, 0f);
            }
        }
    }

    void SpinWheels(float distance)
    {
        if (wheels == null || wheels.Length == 0 || wheelRadius <= 0.01f) return;
        float deg = distance / wheelRadius * Mathf.Rad2Deg;
        // rotate around the van's own right axis in world space, through each wheel's pivot:
        // independent of how the FBX wheel nodes' local axes are oriented
        Vector3 axle = transform.right;
        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i] != null) wheels[i].Rotate(axle, deg, Space.World);
        }
    }
}
