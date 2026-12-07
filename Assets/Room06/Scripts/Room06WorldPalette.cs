using UnityEngine;

[System.Serializable]
public sealed class Room06WorldPalette : ScriptableObject
{
    public Material stone, plain, timber, bronze, silver, blade, shieldMaterial;
    public GameObject hunterBadge, sword, shield;
    public Material floorPaving, wallAshlar, carvedStone, mossStone, cathedralStone, cathedralGlass, chandelierIron;
    public Material columnOneMaterial, columnTwoMaterial, columnThreeMaterial, bookMaterial, carvedDoorMaterial;
    public GameObject columnOne, columnTwo, columnThree, statue, ivy, archBay, altarModel, chandelier, windowBay, roseWindow, buttress, openBook;
    public Mesh doorLeft, doorRight;
    public Shader atmosphereShader;
}
