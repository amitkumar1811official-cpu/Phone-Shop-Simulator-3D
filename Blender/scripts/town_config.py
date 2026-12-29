"""Shared layout constants for the Indian town map (Blender: X east, Y north, Z up; metres)."""

ROAD_TOP = 0.020
SIDEWALK_TOP = 0.180
FLOOR_TOP = 0.200
PLOT_TOP = 0.100

# E-W roads (along X)
EW_ROADS = [
    # name, y centre, width, x0, x1, sidewalk_w, kind, z_top
    ("MAIN BAZAAR ROAD", 0.0, 14.0, -150.0, 150.0, 3.0, "main", 0.020),
    ("NORTH RING ROAD", 76.0, 10.0, -150.0, 150.0, 2.0, "ring", 0.022),
    ("SOUTH RING ROAD", -74.0, 10.0, -150.0, 150.0, 2.0, "ring", 0.024),
    ("GALI NO. 4 WEST", 35.0, 5.0, -82.0, 12.0, 0.0, "lane", 0.022),
    ("GALI NO. 4 EAST", 35.0, 5.0, 24.0, 93.0, 0.0, "lane", 0.022),
]
# N-S roads (along Y)
NS_ROADS = [
    # name, x centre, width, y0, y1, sidewalk_w, kind, z_top
    ("STATION ROAD", -88.0, 12.0, -86.0, 88.0, 2.2, "secondary", 0.026),
    ("MARKET ROAD", 18.0, 12.0, -86.0, 88.0, 2.2, "secondary", 0.026),
    ("EAST ROAD", 98.0, 10.0, -86.0, 88.0, 2.0, "secondary", 0.026),
]

# Key rectangles (x0, x1, y0, y1) used for gameplay markers + verification
HERO_SHOP = (34.0, 56.0, 11.0, 30.0)
PLAYER_HOUSE = (-68.0, -48.0, 39.0, 57.0)
PLAYER_YARD = (-70.4, -45.6, 37.7, 59.4)
WAREHOUSE = (-132.0, -102.0, -42.0, -14.0)
MALL = (34.0, 66.0, -52.0, -16.0)

# Road surface rectangles for runtime vehicle/NPC helpers
MAIN_ROAD = (-150.0, 150.0, -7.0, 7.0)
