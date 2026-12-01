using UnityEngine;

public static class InspectRooms
{
    public static object Check()
    {
        var map = GameObject.Find("MansionMap");
        var fNorth = GameObject.Find("MansionMap/Floor2/F2_QuartoFilha_North");
        var fSouth = GameObject.Find("MansionMap/Floor2/F2_QuartoFilha_South");
        var fEast = GameObject.Find("MansionMap/Floor2/F2_QuartoFilha_East");
        var fWest = GameObject.Find("MansionMap/Floor2/F2_Ext_West");
        var lavSouth = GameObject.Find("MansionMap/Floor1/F1_Lavanderia_South");
        var lavEast = GameObject.Find("MansionMap/Floor1/F1_Lavanderia_Biblioteca");
        var lavWest = GameObject.Find("MansionMap/Floor1/F1_Cozinha_Lavanderia");
        var lavNorth = GameObject.Find("MansionMap/Floor1/F1_Ext_North");

        return new
        {
            mapPos = map != null ? map.transform.position.ToString("F2") : "null",
            mapScale = map != null ? map.transform.localScale.ToString("F2") : "null",
            filhaNorthZ = fNorth != null ? fNorth.transform.position.z : 0f,
            filhaSouthZ = fSouth != null ? fSouth.transform.position.z : 0f,
            filhaEastX = fEast != null ? fEast.transform.position.x : 0f,
            filhaWestX = fWest != null ? fWest.transform.position.x : 0f,
            lavSouthZ = lavSouth != null ? lavSouth.transform.position.z : 0f,
            lavNorthZ = lavNorth != null ? lavNorth.transform.position.z : 0f,
            lavWestX = lavWest != null ? lavWest.transform.position.x : 0f,
            lavEastX = lavEast != null ? lavEast.transform.position.x : 0f
        };
    }
}
