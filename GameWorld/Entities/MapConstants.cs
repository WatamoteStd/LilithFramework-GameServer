
using System.Numerics;

namespace GameWorld.Entities;

public static class MapConstants
{
    
    public static readonly Vector3 LIGHT_MID_T1_POS = new Vector3(-20, 0, 20);
    public static readonly Vector3 LIGHT_MID_T2_POS = new Vector3(-52, 0, 53);
    public static readonly Vector3 LIGHT_MID_T3_POS = new Vector3(-85, 0, 120);

    public static readonly Vector3 DARK_MID_T1_POS = new Vector3(26, 0, -17);
    public static readonly Vector3 DARK_MID_T2_POS = new Vector3(43, 0, -66);
    public static readonly Vector3 DARK_MID_T3_POS = new Vector3(103, 0, -130);

    // SIDE LANE TOWERS
    // Same order as the mid ones: T1 is the outer tower, T3 stands near the own
    // gate. The numbers are the lane waypoints 7, 5 and 3 (about 160, 125 and
    // 75 metres from the gate) pushed 12 m towards the map centre, so a tower
    // stands beside the road and not on it. Nothing else reads these values, so
    // hand placed coordinates can simply replace them.

    public static readonly Vector3 LIGHT_TOP_T1_POS = new Vector3(37.4f, 0, 166.3f);
    public static readonly Vector3 LIGHT_TOP_T2_POS = new Vector3(-9.3f, 0, 166.0f);
    public static readonly Vector3 LIGHT_TOP_T3_POS = new Vector3(-56.2f, 0, 166.6f);

    public static readonly Vector3 DARK_TOP_T1_POS = new Vector3(163.9f, 0, 41.6f);
    public static readonly Vector3 DARK_TOP_T2_POS = new Vector3(164.9f, 0, -2.2f);
    public static readonly Vector3 DARK_TOP_T3_POS = new Vector3(163.0f, 0, -44.1f);

    public static readonly Vector3 LIGHT_BOTTOM_T1_POS = new Vector3(-163.9f, 0, -41.6f);
    public static readonly Vector3 LIGHT_BOTTOM_T2_POS = new Vector3(-164.9f, 0, 2.2f);
    public static readonly Vector3 LIGHT_BOTTOM_T3_POS = new Vector3(-163.0f, 0, 44.1f);

    public static readonly Vector3 DARK_BOTTOM_T1_POS = new Vector3(-37.4f, 0, -166.3f);
    public static readonly Vector3 DARK_BOTTOM_T2_POS = new Vector3(9.3f, 0, -166.0f);
    public static readonly Vector3 DARK_BOTTOM_T3_POS = new Vector3(56.2f, 0, -166.6f);


    public static readonly Vector3 LIGHT_SPAWN = new Vector3(-170, 0, 170);
    public static readonly Vector3 DARK_SPAWN = new Vector3(170, 0, -170);
    

    public static readonly Vector3 DARK_THRONE = new Vector3(158, 0, -158);
    public static readonly Vector3 LIGHT_THRONE = new Vector3(-158, 0, 158);


    // CREEPS
    // Source of truth is Client/Assets/Map/layout.json, written by
    // Tools/Map/make_map_masks.py from Tools/Map/map_lanes.py. Those polylines
    // are the same ones the ground is cut along and path_weight.png is painted
    // from, so the road under a creep and the road in the mask cannot drift.
    //
    // Resampled to a point every 25 metres, control points kept. Index 0 is the
    // gate where the lane leaves the base plaza, the last point is the enemy
    // gate. The DARK arrays are the LIGHT ones reversed: one lane, two
    // directions, no second copy to keep in sync.
    //
    // Y stays 0: the server is 2D on XZ, the client samples the height field.

    public static readonly Vector3[] LIGHT_TOP_WAYPOINTS = {
        new Vector3(-114.3f, 0, 171.1f),
        new Vector3(-96.2f, 0, 173.4f),
        new Vector3(-78.1f, 0, 175.7f),
        new Vector3(-60.0f, 0, 178.0f),
        new Vector3(-35.0f, 0, 178.0f),
        new Vector3(-10.0f, 0, 178.0f),
        new Vector3(15.0f, 0, 178.0f),
        new Vector3(40.0f, 0, 178.0f),
        new Vector3(63.3f, 0, 175.3f),
        new Vector3(86.7f, 0, 172.7f),
        new Vector3(110.0f, 0, 170.0f),
        new Vector3(124.5f, 0, 157.0f),
        new Vector3(139.0f, 0, 144.0f),
        new Vector3(153.5f, 0, 131.0f),
        new Vector3(168.0f, 0, 118.0f),
        new Vector3(170.5f, 0, 93.5f),
        new Vector3(173.0f, 0, 69.0f),
        new Vector3(175.5f, 0, 44.5f),
        new Vector3(178.0f, 0, 20.0f),
        new Vector3(176.9f, 0, -2.4f),
        new Vector3(175.7f, 0, -24.8f),
        new Vector3(174.6f, 0, -47.2f),
        new Vector3(173.4f, 0, -69.5f),
        new Vector3(172.3f, 0, -91.9f),
        new Vector3(171.1f, 0, -114.3f)
    };

    public static readonly Vector3[] DARK_TOP_WAYPOINTS = {
        new Vector3(171.1f, 0, -114.3f),
        new Vector3(172.3f, 0, -91.9f),
        new Vector3(173.4f, 0, -69.5f),
        new Vector3(174.6f, 0, -47.2f),
        new Vector3(175.7f, 0, -24.8f),
        new Vector3(176.9f, 0, -2.4f),
        new Vector3(178.0f, 0, 20.0f),
        new Vector3(175.5f, 0, 44.5f),
        new Vector3(173.0f, 0, 69.0f),
        new Vector3(170.5f, 0, 93.5f),
        new Vector3(168.0f, 0, 118.0f),
        new Vector3(153.5f, 0, 131.0f),
        new Vector3(139.0f, 0, 144.0f),
        new Vector3(124.5f, 0, 157.0f),
        new Vector3(110.0f, 0, 170.0f),
        new Vector3(86.7f, 0, 172.7f),
        new Vector3(63.3f, 0, 175.3f),
        new Vector3(40.0f, 0, 178.0f),
        new Vector3(15.0f, 0, 178.0f),
        new Vector3(-10.0f, 0, 178.0f),
        new Vector3(-35.0f, 0, 178.0f),
        new Vector3(-60.0f, 0, 178.0f),
        new Vector3(-78.1f, 0, 175.7f),
        new Vector3(-96.2f, 0, 173.4f),
        new Vector3(-114.3f, 0, 171.1f)
    };

    public static readonly Vector3[] LIGHT_MID_WAYPOINTS = {
        new Vector3(-125.3f, 0, 146.4f),
        new Vector3(-111.1f, 0, 129.7f),
        new Vector3(-96.9f, 0, 112.9f),
        new Vector3(-82.7f, 0, 96.2f),
        new Vector3(-68.4f, 0, 79.5f),
        new Vector3(-54.2f, 0, 62.7f),
        new Vector3(-40.0f, 0, 46.0f),
        new Vector3(-26.7f, 0, 30.7f),
        new Vector3(-13.3f, 0, 15.3f),
        new Vector3(0.0f, 0, 0.0f),
        new Vector3(13.3f, 0, -15.3f),
        new Vector3(26.7f, 0, -30.7f),
        new Vector3(40.0f, 0, -46.0f),
        new Vector3(54.2f, 0, -62.7f),
        new Vector3(68.4f, 0, -79.5f),
        new Vector3(82.7f, 0, -96.2f),
        new Vector3(96.9f, 0, -112.9f),
        new Vector3(111.1f, 0, -129.7f),
        new Vector3(125.3f, 0, -146.4f)
    };

    public static readonly Vector3[] DARK_MID_WAYPOINTS = {
        new Vector3(125.3f, 0, -146.4f),
        new Vector3(111.1f, 0, -129.7f),
        new Vector3(96.9f, 0, -112.9f),
        new Vector3(82.7f, 0, -96.2f),
        new Vector3(68.4f, 0, -79.5f),
        new Vector3(54.2f, 0, -62.7f),
        new Vector3(40.0f, 0, -46.0f),
        new Vector3(26.7f, 0, -30.7f),
        new Vector3(13.3f, 0, -15.3f),
        new Vector3(0.0f, 0, 0.0f),
        new Vector3(-13.3f, 0, 15.3f),
        new Vector3(-26.7f, 0, 30.7f),
        new Vector3(-40.0f, 0, 46.0f),
        new Vector3(-54.2f, 0, 62.7f),
        new Vector3(-68.4f, 0, 79.5f),
        new Vector3(-82.7f, 0, 96.2f),
        new Vector3(-96.9f, 0, 112.9f),
        new Vector3(-111.1f, 0, 129.7f),
        new Vector3(-125.3f, 0, 146.4f)
    };

    public static readonly Vector3[] LIGHT_BOTTOM_WAYPOINTS = {
        new Vector3(-171.1f, 0, 114.3f),
        new Vector3(-172.3f, 0, 91.9f),
        new Vector3(-173.4f, 0, 69.5f),
        new Vector3(-174.6f, 0, 47.2f),
        new Vector3(-175.7f, 0, 24.8f),
        new Vector3(-176.9f, 0, 2.4f),
        new Vector3(-178.0f, 0, -20.0f),
        new Vector3(-175.5f, 0, -44.5f),
        new Vector3(-173.0f, 0, -69.0f),
        new Vector3(-170.5f, 0, -93.5f),
        new Vector3(-168.0f, 0, -118.0f),
        new Vector3(-153.5f, 0, -131.0f),
        new Vector3(-139.0f, 0, -144.0f),
        new Vector3(-124.5f, 0, -157.0f),
        new Vector3(-110.0f, 0, -170.0f),
        new Vector3(-86.7f, 0, -172.7f),
        new Vector3(-63.3f, 0, -175.3f),
        new Vector3(-40.0f, 0, -178.0f),
        new Vector3(-15.0f, 0, -178.0f),
        new Vector3(10.0f, 0, -178.0f),
        new Vector3(35.0f, 0, -178.0f),
        new Vector3(60.0f, 0, -178.0f),
        new Vector3(78.1f, 0, -175.7f),
        new Vector3(96.2f, 0, -173.4f),
        new Vector3(114.3f, 0, -171.1f)
    };

    public static readonly Vector3[] DARK_BOTTOM_WAYPOINTS = {
        new Vector3(114.3f, 0, -171.1f),
        new Vector3(96.2f, 0, -173.4f),
        new Vector3(78.1f, 0, -175.7f),
        new Vector3(60.0f, 0, -178.0f),
        new Vector3(35.0f, 0, -178.0f),
        new Vector3(10.0f, 0, -178.0f),
        new Vector3(-15.0f, 0, -178.0f),
        new Vector3(-40.0f, 0, -178.0f),
        new Vector3(-63.3f, 0, -175.3f),
        new Vector3(-86.7f, 0, -172.7f),
        new Vector3(-110.0f, 0, -170.0f),
        new Vector3(-124.5f, 0, -157.0f),
        new Vector3(-139.0f, 0, -144.0f),
        new Vector3(-153.5f, 0, -131.0f),
        new Vector3(-168.0f, 0, -118.0f),
        new Vector3(-170.5f, 0, -93.5f),
        new Vector3(-173.0f, 0, -69.0f),
        new Vector3(-175.5f, 0, -44.5f),
        new Vector3(-178.0f, 0, -20.0f),
        new Vector3(-176.9f, 0, 2.4f),
        new Vector3(-175.7f, 0, 24.8f),
        new Vector3(-174.6f, 0, 47.2f),
        new Vector3(-173.4f, 0, 69.5f),
        new Vector3(-172.3f, 0, 91.9f),
        new Vector3(-171.1f, 0, 114.3f)
    };

}
