using System;

namespace CarDominoLoop
{
    public enum CarColorType
    {
        Pink = 0,
        Orange = 1,
        Blue = 2,
        Green = 3,
        Red = 4,
        Purple = 5,
        Yellow = 6,
        Cyan = 7,
        Mystery = 8
    }

    public static class CarColorTypeExtensions
    {
        // ========================= STATIC METHODS ========================

        public static bool TryParseColor(string colorKey, out CarColorType colorType)
        {
            colorType = CarColorType.Blue;
            if (string.IsNullOrWhiteSpace(colorKey))
            {
                return false;
            }

            return Enum.TryParse(colorKey.Trim(), true, out colorType);
        }
    }
}
