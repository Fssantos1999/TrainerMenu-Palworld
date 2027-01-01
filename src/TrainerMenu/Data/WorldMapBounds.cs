using System.Numerics;

namespace TrainerMenuExternal;

internal static class WorldMapBounds
{
    // T_WorldMap (Palpagos), calibrated against the same 8192 px texture in PalMap.
    internal const float WorldMinX = -1099401f;
    internal const float WorldMaxX = 349385f;
    internal const float WorldMinY = -724397f;
    internal const float WorldMaxY = 724389f;
    internal const float WorldWidth = WorldMaxX - WorldMinX;
    internal const float WorldHeight = WorldMaxY - WorldMinY;

    public static bool IsValidPosition(Vector3 value) => float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z) &&
        value.X >= WorldMinX && value.X <= WorldMaxX && value.Y >= WorldMinY && value.Y <= WorldMaxY &&
        value.LengthSquared() > 1 && value.LengthSquared() < 1e14f;
}
