using UnityEngine;
using Sdf = CarDominoLoop.Editor.UIKitSdf;

namespace CarDominoLoop.Editor
{
    public static class UIKitIconPainter
    {
        // =========================== CONSTANTS ===========================

        public const int ICON_SIZE = 256;

        private const float STROKE = 22f;
        private const float THIN_STROKE = 14f;
        private const float SLASH_GAP = 30f;
        private const float GEAR_TEETH = 8f;
        private const float NO_SHAPE = 1e5f;

        // ========================= READONLY FIELDS ======================

        private static readonly Vector2 Center = new Vector2(128f, 128f);
        private static readonly Vector2 SlashStart = new Vector2(58f, 58f);
        private static readonly Vector2 SlashEnd = new Vector2(198f, 198f);

        // ========================= STATIC METHODS ========================

        public static bool CanPaint(UIIconType type)
        {
            return GlyphDistance(type, Center) < NO_SHAPE;
        }

        public static float GlyphDistance(UIIconType type, Vector2 point)
        {
            switch (type)
            {
                case UIIconType.Close:
                    return Close(point);
                case UIIconType.Play:
                    return Play(point);
                case UIIconType.Restart:
                    return Restart(point);
                case UIIconType.Settings:
                    return Gear(point);
                case UIIconType.SoundOn:
                    return Sdf.Union(Speaker(point), SoundWaves(point));
                case UIIconType.SoundOff:
                    return Sdf.Union(Speaker(point), SmallCross(point, new Vector2(184f, 128f)));
                case UIIconType.MusicOn:
                    return MusicNote(point);
                case UIIconType.MusicOff:
                    return WithSlash(MusicNote(point), point);
                case UIIconType.HapticsOn:
                    return Haptics(point);
                case UIIconType.HapticsOff:
                    return WithSlash(Haptics(point), point);
                case UIIconType.Lock:
                    return Lock(point);
                case UIIconType.AdVideo:
                    return AdVideo(point);
                case UIIconType.AirLift:
                    return AirLift(point);
                case UIIconType.AddSlot:
                    return AddSlot(point);
                case UIIconType.Eject:
                    return Eject(point);
                case UIIconType.Check:
                    return Check(point);
                default:
                    return NO_SHAPE;
            }
        }

        // ========================= PRIVATE METHODS =======================

        private static float Close(Vector2 point)
        {
            return Sdf.Union(
                Sdf.Capsule(point, new Vector2(72f, 72f), new Vector2(184f, 184f), STROKE + 4f),
                Sdf.Capsule(point, new Vector2(72f, 184f), new Vector2(184f, 72f), STROKE + 4f));
        }

        private static float Play(Vector2 point)
        {
            Vector2[] triangle = { new Vector2(102f, 80f), new Vector2(186f, 128f), new Vector2(102f, 176f) };
            return Sdf.Polygon(point, triangle) - 12f;
        }

        private static float Restart(Vector2 point)
        {
            const float radius = 68f;
            const float startAngle = 75f;
            const float sweep = 285f;
            float arc = Sdf.Arc(point, Center, radius, STROKE + 2f, startAngle, sweep);

            float endAngle = startAngle + sweep;
            Vector2 end = Sdf.PointOnCircle(Center, radius, endAngle);
            Vector2 normal = (end - Center).normalized;
            Vector2 tangent = new Vector2(-normal.y, normal.x);
            Vector2[] head =
            {
                end + tangent * 34f,
                end - tangent * 6f + normal * 30f,
                end - tangent * 6f - normal * 30f
            };
            return Sdf.Union(arc, Sdf.Polygon(point, head) - 4f);
        }

        private static float Gear(Vector2 point)
        {
            float gear = Sdf.Circle(point, Center, 64f);
            for (int i = 0; i < GEAR_TEETH; i++)
            {
                float angle = i * 360f / GEAR_TEETH;
                Vector2 toothCenter = Sdf.PointOnCircle(Center, 76f, angle);
                gear = Sdf.Union(gear, Sdf.RotatedRoundBox(point, toothCenter, new Vector2(20f, 17f), 7f, angle));
            }

            return Sdf.Subtract(gear, Sdf.Circle(point, Center, 26f));
        }

        private static float Speaker(Vector2 point)
        {
            float box = Sdf.RoundBox(point, new Vector2(66f, 128f), new Vector2(22f, 28f), 8f);
            Vector2[] cone = { new Vector2(80f, 100f), new Vector2(134f, 56f), new Vector2(134f, 200f), new Vector2(80f, 156f) };
            return Sdf.Union(box, Sdf.Polygon(point, cone) - 6f);
        }

        private static float SoundWaves(Vector2 point)
        {
            Vector2 waveCenter = new Vector2(134f, 128f);
            return Sdf.Union(
                Sdf.Arc(point, waveCenter, 36f, THIN_STROKE + 2f, -45f, 90f),
                Sdf.Arc(point, waveCenter, 68f, THIN_STROKE + 2f, -50f, 100f));
        }

        private static float SmallCross(Vector2 point, Vector2 crossCenter)
        {
            Vector2 diagonal = new Vector2(24f, 24f);
            Vector2 antiDiagonal = new Vector2(24f, -24f);
            return Sdf.Union(
                Sdf.Capsule(point, crossCenter - diagonal, crossCenter + diagonal, THIN_STROKE + 4f),
                Sdf.Capsule(point, crossCenter - antiDiagonal, crossCenter + antiDiagonal, THIN_STROKE + 4f));
        }

        private static float MusicNote(Vector2 point)
        {
            float headLeft = Sdf.Circle(point, new Vector2(88f, 74f), 28f);
            float headRight = Sdf.Circle(point, new Vector2(176f, 92f), 28f);
            float stemLeft = Sdf.RoundBox(point, new Vector2(109f, 138f), new Vector2(8f, 64f), 4f);
            float stemRight = Sdf.RoundBox(point, new Vector2(197f, 156f), new Vector2(8f, 64f), 4f);
            Vector2[] beam = { new Vector2(101f, 178f), new Vector2(205f, 196f), new Vector2(205f, 222f), new Vector2(101f, 204f) };
            float note = Sdf.Union(Sdf.Union(headLeft, headRight), Sdf.Union(stemLeft, stemRight));
            return Sdf.Union(note, Sdf.Polygon(point, beam) - 2f);
        }

        private static float Haptics(Vector2 point)
        {
            float phoneOuter = Sdf.RoundBox(point, Center, new Vector2(40f, 70f), 14f);
            float phoneInner = Sdf.RoundBox(point, Center, new Vector2(26f, 56f), 6f);
            float phone = Sdf.Subtract(phoneOuter, phoneInner);
            float buzz = NO_SHAPE;
            float[] offsets = { 62f, 90f };
            float[] halfLengths = { 32f, 20f };
            for (int i = 0; i < offsets.Length; i++)
            {
                buzz = Sdf.Union(buzz, Sdf.Capsule(point, new Vector2(128f - offsets[i], 128f - halfLengths[i]), new Vector2(128f - offsets[i], 128f + halfLengths[i]), THIN_STROKE));
                buzz = Sdf.Union(buzz, Sdf.Capsule(point, new Vector2(128f + offsets[i], 128f - halfLengths[i]), new Vector2(128f + offsets[i], 128f + halfLengths[i]), THIN_STROKE));
            }

            return Sdf.Union(phone, buzz);
        }

        private static float Lock(Vector2 point)
        {
            float shackle = Sdf.Arc(point, new Vector2(128f, 148f), 40f, STROKE, 0f, 180f);
            float shackleLegs = Sdf.Union(
                Sdf.RoundBox(point, new Vector2(88f, 140f), new Vector2(STROKE * 0.5f, 10f), 2f),
                Sdf.RoundBox(point, new Vector2(168f, 140f), new Vector2(STROKE * 0.5f, 10f), 2f));
            float body = Sdf.RoundBox(point, new Vector2(128f, 98f), new Vector2(68f, 54f), 16f);
            float keyhole = Sdf.Union(
                Sdf.Circle(point, new Vector2(128f, 108f), 14f),
                Sdf.RoundBox(point, new Vector2(128f, 86f), new Vector2(6f, 18f), 4f));
            return Sdf.Union(Sdf.Union(shackle, shackleLegs), Sdf.Subtract(body, keyhole));
        }

        private static float AdVideo(Vector2 point)
        {
            float screen = Sdf.RoundBox(point, Center, new Vector2(96f, 68f), 22f);
            Vector2[] triangle = { new Vector2(110f, 98f), new Vector2(162f, 128f), new Vector2(110f, 158f) };
            return Sdf.Subtract(screen, Sdf.Polygon(point, triangle) - 4f);
        }

        private static float AirLift(Vector2 point)
        {
            Vector2[] arrowHead = { new Vector2(88f, 172f), new Vector2(168f, 172f), new Vector2(128f, 222f) };
            float arrow = Sdf.Union(
                Sdf.Polygon(point, arrowHead) - 5f,
                Sdf.RoundBox(point, new Vector2(128f, 160f), new Vector2(13f, 16f), 3f));
            float carBody = Sdf.RoundBox(point, new Vector2(128f, 86f), new Vector2(66f, 24f), 14f);
            float carCabin = Sdf.RoundBox(point, new Vector2(128f, 112f), new Vector2(40f, 20f), 12f);
            float wheels = Sdf.Union(Sdf.Circle(point, new Vector2(90f, 60f), 16f), Sdf.Circle(point, new Vector2(166f, 60f), 16f));
            float car = Sdf.Union(Sdf.Union(carBody, carCabin), wheels);
            return Sdf.Union(arrow, car);
        }

        private static float AddSlot(Vector2 point)
        {
            float frame = Sdf.Subtract(
                Sdf.RoundBox(point, Center, new Vector2(80f, 80f), 24f),
                Sdf.RoundBox(point, Center, new Vector2(64f, 64f), 12f));
            float plus = Sdf.Union(
                Sdf.Capsule(point, new Vector2(128f, 92f), new Vector2(128f, 164f), STROKE),
                Sdf.Capsule(point, new Vector2(92f, 128f), new Vector2(164f, 128f), STROKE));
            return Sdf.Union(frame, plus);
        }

        private static float Eject(Vector2 point)
        {
            Vector2[] triangle = { new Vector2(64f, 120f), new Vector2(192f, 120f), new Vector2(128f, 196f) };
            float bar = Sdf.RoundBox(point, new Vector2(128f, 76f), new Vector2(64f, 15f), 8f);
            return Sdf.Union(Sdf.Polygon(point, triangle) - 8f, bar);
        }

        private static float Check(Vector2 point)
        {
            Vector2 corner = new Vector2(108f, 88f);
            return Sdf.Union(
                Sdf.Capsule(point, new Vector2(64f, 132f), corner, STROKE + 6f),
                Sdf.Capsule(point, corner, new Vector2(194f, 176f), STROKE + 6f));
        }

        private static float WithSlash(float glyph, Vector2 point)
        {
            float gap = Sdf.Capsule(point, SlashStart, SlashEnd, SLASH_GAP);
            float slash = Sdf.Capsule(point, SlashStart, SlashEnd, THIN_STROKE);
            return Sdf.Union(Sdf.Subtract(glyph, gap), slash);
        }
    }
}
