using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 4 - hand-authored walking lanes &amp; markers inside/around the hero Phone Shop (Unity world coordinates).
/// Derived from Blender/scripts/town_hero_shop.py: Unity = (-x, z, -y).
/// Real surface heights: shop floor / apron top y = 0.20, sidewalk top y = 0.18.
/// The lanes keep clear of the billing counter (x -53.13..-51.98, z -16.8..-12.2), the window display plinth
/// (x -54.28..-44.63, z -12.45..-11.39), the two centre islands (x -47.4..-42.6, z -17.88..-16.73 and
/// z -22.18..-21.03), the partition wall (z &lt; -24.3), the water dispenser (-48.4, -23.65) and the plant (-47.8, -23.65).
/// </summary>
public static class CustomerPlaces
{
    public const float FloorY = 0.20f;
    public const float SidewalkY = 0.18f;

    // ---- doorway / street
    public static readonly Vector3 DoorOutside = new Vector3(-41.0f, SidewalkY, -8.9f);
    public static readonly Vector3 DoorInside = new Vector3(-41.0f, FloorY, -12.6f);
    public static readonly Vector3[] StreetSpawns =
    {
        new Vector3(-47.2f, SidewalkY, -8.4f),
        new Vector3(-35.0f, SidewalkY, -8.4f),
    };
    public static readonly float[] StreetSpawnYaws = { 90f, 270f };   // face toward the door at x = -41
    public static readonly Vector3 ExitLeft = new Vector3(-47.6f, SidewalkY, -8.4f);
    public static readonly Vector3 ExitRight = new Vector3(-34.4f, SidewalkY, -8.4f);

    // ---- billing counter (customer side); the shop computer zone at (-51.25, 1.0, -14.4) r 1.9 stays free for the player
    public static readonly Vector3[] CounterSlots =
    {
        new Vector3(-50.9f, FloorY, -16.0f),
        new Vector3(-49.85f, FloorY, -16.0f),
        new Vector3(-48.8f, FloorY, -16.0f),
    };
    public const float CounterYaw = 270f;          // facing -X (the counter / cashier)
    public static readonly Vector3 ServeCenter = new Vector3(-50.9f, 1.0f, -16.0f);
    public const float ServeRadius = 1.15f;

    // ---- queue routing hubs (corridor between the two islands, clear of both islands and the counter)
    public static readonly Vector3 CounterHub = new Vector3(-49.3f, FloorY, -19.2f);
    public static readonly Vector3 BackHub = new Vector3(-41.6f, FloorY, -19.6f);
    public static readonly Vector3 CounterNorth = new Vector3(-49.0f, FloorY, -15.7f);   // west of island 1, north of the queue line

    // ---- staff positions
    public static readonly Vector3 CashierPos = new Vector3(-54.1f, FloorY, -14.5f);
    public const float CashierYaw = 90f;           // facing +X (toward customers)
    public static readonly Vector3 HelperPos = new Vector3(-45.9f, FloorY, -23.05f);
    public const float HelperYaw = 0f;             // facing +Z (showroom, in front of the stockroom doorway)
    public static readonly Vector3 ShopCenter = new Vector3(-45f, 0f, -20f);
    public const float SpawnGateDistance = 38f;    // auto-spawn only when the player is in/near the bazaar around the shop

    public class BrowseSpot
    {
        public string label;
        public Vector3 pos;
        public float yaw;
        public Vector3[] approach;   // waypoints between DoorInside and pos (both exclusive)
        public bool viaCounterHub;   // route to the billing counter passes the corridor hub first
        public bool viaBackHub;      // route to the billing counter passes BackHub first
    }

    // 7 browsing spots in the showroom. Each approach lane starts at DoorInside.
    public static readonly BrowseSpot[] Spots =
    {
        new BrowseSpot
        {
            label = "Window display", pos = new Vector3(-45.6f, FloorY, -13.75f), yaw = 0f,
            approach = new[] { new Vector3(-43.4f, FloorY, -13.5f) },
        },
        new BrowseSpot
        {
            label = "Front glass counter", pos = new Vector3(-37.35f, FloorY, -15.8f), yaw = 90f,
            approach = new Vector3[0],
        },
        new BrowseSpot
        {
            label = "Side glass counter", pos = new Vector3(-37.35f, FloorY, -21.0f), yaw = 90f,
            approach = new[] { new Vector3(-39.6f, FloorY, -15.4f) },
            viaCounterHub = true,
        },
        new BrowseSpot
        {
            label = "Centre island 1", pos = new Vector3(-45.0f, FloorY, -19.15f), yaw = 0f,
            approach = new[] { new Vector3(-41.4f, FloorY, -14.3f), new Vector3(-41.4f, FloorY, -19.15f) },
            viaCounterHub = true,
        },
        new BrowseSpot
        {
            label = "Centre island 2", pos = new Vector3(-45.0f, FloorY, -19.95f), yaw = 180f,
            approach = new[] { new Vector3(-41.4f, FloorY, -14.3f), new Vector3(-41.4f, FloorY, -19.95f) },
            viaCounterHub = true,
        },
        new BrowseSpot
        {
            label = "Back shelves", pos = new Vector3(-38.6f, FloorY, -23.1f), yaw = 180f,
            approach = new[] { new Vector3(-40.6f, FloorY, -14.0f), new Vector3(-40.6f, FloorY, -17.6f), new Vector3(-40.2f, FloorY, -22.2f) },
            viaCounterHub = true, viaBackHub = true,
        },
        new BrowseSpot
        {
            label = "Accessory wall", pos = new Vector3(-49.6f, FloorY, -23.0f), yaw = 180f,
            approach = new[] { new Vector3(-41.4f, FloorY, -14.6f), new Vector3(-41.4f, FloorY, -19.9f), new Vector3(-48.2f, FloorY, -19.9f) },
            viaCounterHub = true,
        },
    };

    /// <summary>Walking route from DoorInside to a browsing spot (approach waypoints + the spot itself).</summary>
    public static List<Vector3> BuildBrowsePath(int spotIndex)
    {
        var path = new List<Vector3>();
        if (spotIndex < 0 || spotIndex >= Spots.Length) return path;
        var spot = Spots[spotIndex];
        if (spot.approach != null) for (int i = 0; i < spot.approach.Length; i++) path.Add(spot.approach[i]);
        path.Add(spot.pos);
        return path;
    }

    /// <summary>Route from a browsing spot to a queue slot at the billing counter.</summary>
    public static List<Vector3> BuildPathToSlot(int spotIndex, int slotIndex)
    {
        var path = new List<Vector3>();
        int slot = Mathf.Clamp(slotIndex, 0, CounterSlots.Length - 1);
        if (spotIndex >= 0 && spotIndex < Spots.Length)
        {
            var spot = Spots[spotIndex];
            if (spot.viaBackHub) path.Add(BackHub);
            if (spot.viaCounterHub) path.Add(CounterHub);
        }
        path.Add(CounterSlots[slot]);
        return path;
    }

    /// <summary>Route from anywhere inside the shop to the street (through the door) and off along the sidewalk.</summary>
    public static List<Vector3> BuildExitPath(Vector3 from, bool exitRight)
    {
        var path = new List<Vector3>();
        // back of the showroom (east of the islands) -> step into the clear corridor first
        if (from.z < -20.0f && from.x > -47.6f) path.Add(BackHub);
        // south of the counter line -> corridor hub, then around the north side of island 1
        if (from.z < -16.9f || from.x < -51.6f)
        {
            path.Add(CounterHub);
            path.Add(CounterNorth);
        }
        path.Add(DoorInside);
        path.Add(DoorOutside);
        path.Add(exitRight ? ExitRight : ExitLeft);
        return path;
    }
}
