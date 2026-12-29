using UnityEngine;

/// <summary>Phase 7 - place categories shown on the in-game town map (colour-coded chips + legend).</summary>
public enum MapCategory { Shop = 0, Home = 1, Supply = 2, Public = 3, Fun = 4 }

/// <summary>Phase 7 - an axis-aligned rectangle in Blender town coordinates (X east, Y north, metres).</summary>
public struct MapRect
{
    public float x0, x1, y0, y1;
    public MapRect(float x0, float x1, float y0, float y1) { this.x0 = x0; this.x1 = x1; this.y0 = y0; this.y1 = y1; }
    public float CenterX { get { return (x0 + x1) * 0.5f; } }
    public float CenterY { get { return (y0 + y1) * 0.5f; } }
}

/// <summary>Phase 7 - one labelled place on the town map (plot bounds + where the label chip sits).</summary>
public class MapPlace
{
    public string id;
    public string label;      // uppercase chip text on the map
    public string title;      // sidebar "You are here" name
    public string tagline;    // sidebar one-liner
    public MapCategory category;
    public MapRect rect;      // Blender coords (X east, Y north)
    public Vector2 labelAt;   // Blender coords of the chip centre
    public int fontSize;      // chip font size in 1920x1080 reference px
}

/// <summary>Phase 7 - a road name label printed over the road on the map (Blender coords).</summary>
public class MapRoad
{
    public string label;
    public float x, y;
    public bool vertical;     // true -> rotated 90 deg (reads bottom-to-top)
    public int fontSize;
}

/// <summary>
/// Phase 7 - static town map data, derived from the actual town builder layout
/// (Blender/scripts/town_config.py, town_apartments.py, town_rowhouses.py, IndianTown_meta.json)
/// and the north-up orthographic render (Blender/scripts/render_town_map.py -> Resources/Map/town_map.png).
///
/// The render covers Blender X in [-161.87 .. +161.87] m and Y in [-101.87 .. +101.87] m (1214 x 764 px, 3.75 px/m),
/// north (+Blender Y) up, east (+Blender X) to the right.
/// The Unity scene mirrors the town: Unity x = -Blender X, Unity z = -Blender Y (see TownImportSetup.ToUnity),
/// so Unity +x points WEST and Unity -z points NORTH. Use UnityToNorm() to place the live player marker.
/// </summary>
public static class TownMapData
{
    public const float HalfX = 161.8667f;          // metres, Blender X half-extent of the map image
    public const float HalfY = 101.8667f;          // metres, Blender Y half-extent of the map image
    public const float WorldWidth = HalfX * 2f;    // 323.73 m
    public const float WorldHeight = HalfY * 2f;   // 203.73 m
    public const string TextureResource = "Map/town_map";
    public const int TexWidth = 1214;
    public const int TexHeight = 764;

    // ------------------------------------------------------------ categories (palette matches the HUD / map render)
    public static readonly string[] CategoryNames = { "Shops & Market", "Homes & Apartments", "Supply & Work", "Public & Transport", "Fun & Parks" };
    static readonly Color[] CategoryCols =
    {
        new Color(1.00f, 0.58f, 0.16f, 1f),   // Shop   - orange
        new Color(0.34f, 0.84f, 0.54f, 1f),   // Home   - green
        new Color(0.34f, 0.72f, 1.00f, 1f),   // Supply - sky blue
        new Color(1.00f, 0.82f, 0.31f, 1f),   // Public - gold
        new Color(0.77f, 0.55f, 1.00f, 1f),   // Fun    - violet
    };
    public static Color CategoryColor(MapCategory c) { return CategoryCols[Mathf.Clamp((int)c, 0, CategoryCols.Length - 1)]; }
    public static Color PlayerColor { get { return new Color(1.00f, 0.50f, 0.08f, 1f); } }
    public static Color RoadTextColor { get { return new Color(0.76f, 0.83f, 0.94f, 0.96f); } }

    // ------------------------------------------------------------ places (Blender coords: x0,x1 east; y0,y1 north)
    public static readonly MapPlace[] Places =
    {
        new MapPlace { id = "phone_shop", label = "PHONE SHOP", title = "Phone Shop", tagline = "Your phone shop — on Main Bazaar Road, north side.", category = MapCategory.Shop,
            rect = new MapRect(34f, 56f, 11f, 30f), labelAt = new Vector2(39.5f, 20.5f), fontSize = 14 },
        new MapPlace { id = "my_home", label = "MY HOME", title = "My Home", tagline = "Your house with the front yard — west of Station Road.", category = MapCategory.Home,
            rect = new MapRect(-70.4f, -45.6f, 37.7f, 59.4f), labelAt = new Vector2(-58f, 48.5f), fontSize = 15 },
        new MapPlace { id = "warehouse", label = "WAREHOUSE", title = "Warehouse", tagline = "Your stock room — supplier vans unload at the shutter.", category = MapCategory.Supply,
            rect = new MapRect(-132f, -102f, -42f, -14f), labelAt = new Vector2(-117f, -28f), fontSize = 15 },
        new MapPlace { id = "bazaar", label = "BAZAAR / MARKET ROW", title = "Bazaar / Market Row", tagline = "Main market row of shops — north of Main Bazaar Road.", category = MapCategory.Shop,
            rect = new MapRect(-79f, 9.6f, 12.5f, 29.5f), labelAt = new Vector2(-34.7f, 21f), fontSize = 15 },
        new MapPlace { id = "south_row", label = "SOUTH ROW SHOPS", title = "South Row Shops", tagline = "Shops facing the mall — south of Main Bazaar Road.", category = MapCategory.Shop,
            rect = new MapRect(-79f, 9.6f, -28f, -12f), labelAt = new Vector2(-34.7f, -20f), fontSize = 15 },
        new MapPlace { id = "mall", label = "MALL", title = "Mall", tagline = "Town shopping mall — south-east of the bazaar.", category = MapCategory.Shop,
            rect = new MapRect(34f, 66f, -52f, -16f), labelAt = new Vector2(50f, -34f), fontSize = 16 },
        new MapPlace { id = "parking", label = "PARKING", title = "Mall Parking", tagline = "Mall parking lot — beside the mall, towards East Road.", category = MapCategory.Public,
            rect = new MapRect(68f, 90f, -62f, -14f), labelAt = new Vector2(79f, -38f), fontSize = 13 },
        new MapPlace { id = "park", label = "PARK", title = "Park", tagline = "Town park with fountain, benches and trees.", category = MapCategory.Fun,
            rect = new MapRect(-72f, -34f, -62f, -32f), labelAt = new Vector2(-53f, -49f), fontSize = 15 },
        new MapPlace { id = "auto_stand", label = "AUTO STAND", title = "Auto Stand", tagline = "Auto rickshaw & taxi stand — near the park.", category = MapCategory.Public,
            rect = new MapRect(-28f, -6f, -45f, -30f), labelAt = new Vector2(-17f, -37.5f), fontSize = 14 },
        new MapPlace { id = "bus_stand", label = "BUS STAND", title = "Bus Stand", tagline = "City bus stand — east side, just off Main Bazaar Road.", category = MapCategory.Public,
            rect = new MapRect(105f, 140f, -25f, -10f), labelAt = new Vector2(122.5f, -17.5f), fontSize = 15 },
        new MapPlace { id = "mandi", label = "MANDI", title = "Mandi", tagline = "Sabzi & grain mandi — south-east corner of town.", category = MapCategory.Supply,
            rect = new MapRect(105.5f, 143f, -62.5f, -27.5f), labelAt = new Vector2(124.25f, -45f), fontSize = 15 },
        new MapPlace { id = "hospital", label = "HOSPITAL", title = "Hospital", tagline = "City hospital — north-east corner of town.", category = MapCategory.Public,
            rect = new MapRect(106f, 142f, 42f, 68f), labelAt = new Vector2(124f, 55f), fontSize = 15 },
        new MapPlace { id = "school", label = "SCHOOL", title = "School", tagline = "School & playground — between the hospital and bus stand.", category = MapCategory.Public,
            rect = new MapRect(106f, 142f, 14f, 38f), labelAt = new Vector2(124f, 26f), fontSize = 15 },
        new MapPlace { id = "gokul", label = "GOKUL HEIGHTS", title = "Gokul Heights", tagline = "Apartment tower — north-west corner of town.", category = MapCategory.Home,
            rect = new MapRect(-142f, -98f, 40f, 68f), labelAt = new Vector2(-120f, 54f), fontSize = 14 },
        new MapPlace { id = "shanti", label = "SHANTI RESIDENCY", title = "Shanti Residency", tagline = "Apartment tower — west side, near Station Road.", category = MapCategory.Home,
            rect = new MapRect(-140f, -98f, 13f, 31.5f), labelAt = new Vector2(-119f, 22.25f), fontSize = 14 },
        new MapPlace { id = "ganpati", label = "GANPATI RESIDENCY", title = "Ganpati Residency", tagline = "Apartment tower — south-west corner of town.", category = MapCategory.Home,
            rect = new MapRect(-142f, -98f, -64f, -44f), labelAt = new Vector2(-120f, -54f), fontSize = 14 },
        new MapPlace { id = "sai", label = "SAI RESIDENCY", title = "Sai Residency", tagline = "Apartment tower — east of the phone shop, across Market Road.", category = MapCategory.Home,
            rect = new MapRect(59.5f, 88f, 12.5f, 30.5f), labelAt = new Vector2(77.5f, 21.5f), fontSize = 12 },
        new MapPlace { id = "balaji", label = "BALAJI HOMES", title = "Balaji Homes", tagline = "Apartment tower — north of the phone shop.", category = MapCategory.Home,
            rect = new MapRect(27f, 50f, 38.5f, 62f), labelAt = new Vector2(39.5f, 50.25f), fontSize = 13 },
        new MapPlace { id = "krishna", label = "KRISHNA APTS", title = "Krishna Apartments", tagline = "Apartment tower — north-east, beside Balaji Homes.", category = MapCategory.Home,
            rect = new MapRect(55f, 88f, 38.5f, 68f), labelAt = new Vector2(74.5f, 53.25f), fontSize = 13 },
        new MapPlace { id = "row_houses", label = "ROW HOUSES", title = "Row Houses", tagline = "Residential row houses — north of Gali No. 4, near North Ring Road.", category = MapCategory.Home,
            rect = new MapRect(-44f, 26f, 56.4f, 68.2f), labelAt = new Vector2(-9f, 62.3f), fontSize = 13 },
    };

    // ------------------------------------------------------------ road labels (Blender coords)
    public static readonly MapRoad[] Roads =
    {
        new MapRoad { label = "MAIN BAZAAR ROAD", x = -40f, y = 0f, fontSize = 14 },
        new MapRoad { label = "MAIN BAZAAR ROAD", x = 66f, y = 0f, fontSize = 14 },
        new MapRoad { label = "NORTH RING ROAD", x = -35f, y = 76f, fontSize = 14 },
        new MapRoad { label = "NORTH RING ROAD", x = 58f, y = 76f, fontSize = 14 },
        new MapRoad { label = "SOUTH RING ROAD", x = -35f, y = -74f, fontSize = 14 },
        new MapRoad { label = "SOUTH RING ROAD", x = 58f, y = -74f, fontSize = 14 },
        new MapRoad { label = "STATION ROAD", x = -88f, y = 45f, vertical = true, fontSize = 14 },
        new MapRoad { label = "STATION ROAD", x = -88f, y = -45f, vertical = true, fontSize = 14 },
        new MapRoad { label = "MARKET ROAD", x = 18f, y = 45f, vertical = true, fontSize = 14 },
        new MapRoad { label = "MARKET ROAD", x = 18f, y = -45f, vertical = true, fontSize = 14 },
        new MapRoad { label = "EAST ROAD", x = 98f, y = 45f, vertical = true, fontSize = 14 },
        new MapRoad { label = "EAST ROAD", x = 98f, y = -45f, vertical = true, fontSize = 14 },
        new MapRoad { label = "GALI NO. 4", x = -35f, y = 35f, fontSize = 12 },
        new MapRoad { label = "GALI NO. 4", x = 58f, y = 35f, fontSize = 12 },
    };

    // ------------------------------------------------------------ coordinate helpers
    /// <summary>Blender town coords (X east, Y north) -> normalized map position: (0,0)=south-west/bottom-left, (1,1)=north-east/top-right.</summary>
    public static Vector2 BlenderToNorm(float bx, float by)
    {
        return new Vector2(Mathf.InverseLerp(-HalfX, HalfX, bx), Mathf.InverseLerp(-HalfY, HalfY, by));
    }

    /// <summary>Unity scene coords -> normalized map position (x right / east, y up / north from bottom-left).
    /// The scene is mirrored: Unity x = -Blender X (so Unity +x is west), Unity z = -Blender Y (Unity -z is north).</summary>
    public static Vector2 UnityToNorm(float ux, float uz)
    {
        return new Vector2(Mathf.InverseLerp(HalfX, -HalfX, ux), Mathf.InverseLerp(-HalfY, HalfY, -uz));
    }

    /// <summary>Unity scene coords (x,z) -> Blender town coords (east, north).</summary>
    public static Vector2 UnityToBlender(float ux, float uz) { return new Vector2(-ux, -uz); }

    /// <summary>Distance in metres from a Blender point to a plot rectangle (0 when inside).</summary>
    public static float DistanceToRect(MapRect r, float bx, float by)
    {
        float dx = Mathf.Max(0f, Mathf.Max(r.x0 - bx, bx - r.x1));
        float dy = Mathf.Max(0f, Mathf.Max(r.y0 - by, by - r.y1));
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>Closest landmark to a Unity world position (used for the live "You are here" sidebar readout).</summary>
    public static MapPlace NearestPlace(Vector3 unityPos)
    {
        Vector2 b = UnityToBlender(unityPos.x, unityPos.z);
        MapPlace best = Places[0];
        float bestD = float.MaxValue;
        for (int i = 0; i < Places.Length; i++)
        {
            float d = DistanceToRect(Places[i].rect, b.x, b.y);
            if (d < bestD - 0.001f) { bestD = d; best = Places[i]; }
        }
        return best;
    }

    public static MapPlace FindPlace(string id)
    {
        for (int i = 0; i < Places.Length; i++) if (Places[i].id == id) return Places[i];
        return null;
    }
}
