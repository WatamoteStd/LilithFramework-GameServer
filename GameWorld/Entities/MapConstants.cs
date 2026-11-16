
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


    public static readonly Vector3 LIGHT_SPAWN = new Vector3(-170, 0, 170);
    public static readonly Vector3 DARK_SPAWN = new Vector3(170, 0, -170);


    // CREEPS
    public static readonly Vector3[] LIGHT_MID_WAYPOINTS = {
    new Vector3(-142, 0, 155),   
    new Vector3(-120, 0, 140),  
    new Vector3(-94, 0, 107),  
    new Vector3(-60, 0, 68),     
    new Vector3(-20, 0, 25),  
    new Vector3(28, 0, -31),   
    new Vector3(46, 0, -58),
    new Vector3(70, 0, -81),
    new Vector3(102, 0, -122),
    new Vector3(123, 0, -146),
    new Vector3(143, 0, -153)
    };

    public static readonly Vector3[] DARK_MID_WAYPOINTS = {
    new Vector3(143, 0, -153),   
    new Vector3(123, 0, -146),
    new Vector3(102, 0, -122),
    new Vector3(70, 0, -81),
    new Vector3(46, 0, -58),
    new Vector3(28, 0, -31),    
    new Vector3(-20, 0, 25),
    new Vector3(-60, 0, 68),
    new Vector3(-94, 0, 107),
    new Vector3(-120, 0, 140),
    new Vector3(-142, 0, 155)    
};

}