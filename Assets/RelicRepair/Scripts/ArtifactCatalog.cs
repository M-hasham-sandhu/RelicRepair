using UnityEngine;

namespace RelicRepair
{
    internal static class ArtifactCatalog
    {
        internal const int CompletionPercent = 95;

        internal enum Shape { Plaque, Coin, Tile, Tablet, Vase, Bowl, Mask, Pendant, Key, Shield, Compass, Crown }

        internal readonly struct Artifact
        {
            public readonly string Name;
            public readonly string Collection;
            public readonly Shape Outline;
            public readonly Color Tint;
            
            public readonly int Brush;

            public Artifact(string name, string collection, Shape outline, uint rgb, int brush)
            {
                Name = name;
                Collection = collection;
                Outline = outline;
                Tint = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

                Brush = brush;
            }
        }

        internal static readonly Artifact[] Levels =
        {
            new("Gatehouse Plaque", "City Archive", Shape.Plaque, 0x429B91, 10),
            new("Market Coin", "City Archive", Shape.Coin, 0xB89458, 10),
            new("Mosaic Tile", "City Archive", Shape.Tile, 0x476B9F, 9),
            new("Clay Tablet", "City Archive", Shape.Tablet, 0xA9684E, 9),
            new("Indigo Vase", "Craft Gallery", Shape.Vase, 0x4663AE, 9),
            new("Glazed Bowl", "Craft Gallery", Shape.Bowl, 0x5D9583, 8),
            new("Festival Mask", "Craft Gallery", Shape.Mask, 0xA95260, 8),
            new("Amber Pendant", "Craft Gallery", Shape.Pendant, 0xB5833E, 8),
            new("Curator's Key", "Treasury", Shape.Key, 0x9B8452, 8),
            new("Ceremonial Shield", "Treasury", Shape.Shield, 0x5D718F, 7),
            new("Mariner's Compass", "Treasury", Shape.Compass, 0x497F7B, 7),
            new("The Copper Crown", "Treasury", Shape.Crown, 0xAA6950, 7)
        };

        internal static bool Contains(Shape shape, float x, float y)
        {
            float a = Mathf.Abs(x);
            float b = Mathf.Abs(y);
            float r = x * x + y * y;
            switch (shape)
            {
                case Shape.Plaque: return a < .84f && b < .64f && a + b < 1.38f;
                case Shape.Coin: return r < .68f;
                case Shape.Tile: return a + b < 1.02f;
                case Shape.Tablet: return a < .60f && b < .86f && a + b < 1.35f;
                case Shape.Vase:
                    return (y > .33f && y < .82f && a < .27f)
                        || (y > -.78f && y < .54f && x * x / .45f + (y + .18f) * (y + .18f) / .49f < 1);
                case Shape.Bowl: return y < .28f && y > -.68f && x * x + (y - .28f) * (y - .28f) < .79f;
                case Shape.Mask:
                    return x * x / .46f + y * y / .72f < 1
                        && (Mathf.Abs(a - .29f) > .15f || Mathf.Abs(y - .19f) > .10f);
                case Shape.Pendant: return r < .51f || (a < .16f && y > .6f && y < .90f);
                case Shape.Key:
                    float bow = x * x + (y - .52f) * (y - .52f);
                    return (bow < .105f && bow > .026f)
                        || (a < .12f && y > -.83f && y < .24f)
                        || (x >= 0 && x < .34f && y > -.78f && y < -.39f && Mathf.Abs(y + .59f) > .05f);
                case Shape.Shield: return y > -.85f && y < .72f && a < .75f * Mathf.Clamp01((y + .85f) * 1.45f);
                case Shape.Compass: return r < .57f || (a < .23f && y > .65f && y < .87f);
                case Shape.Crown:
                    return a < .85f && y > -.63f && (y < .02f || y < .78f - 2.2f * Mathf.Abs((a + .24f) % .48f - .24f));
                default: return false;
            }
        }

        internal static Color32 Finish(Artifact artifact, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float angle = Mathf.Atan2(y, x);
            bool engraved;
            switch (artifact.Outline)
            {
                case Shape.Coin: engraved = Mathf.Abs(r - .66f) < .04f || Mathf.Cos(angle * 12) > .84f && r > .42f; break;
                case Shape.Tile: engraved = Mathf.Cos(x * 22) * Mathf.Cos(y * 22) > .55f; break;
                case Shape.Tablet: engraved = Mathf.Sin(y * 42) > .43f && Mathf.Cos(x * 26 + y * 8) > -.25f; break;
                case Shape.Vase: engraved = Mathf.Cos(y * 28) > .65f && Mathf.Abs(y) > .25f; break;
                case Shape.Compass: engraved = Mathf.Abs(r - .58f) < .03f || Mathf.Cos(angle * 4) > .96f; break;
                case Shape.Crown: engraved = Mathf.Abs(y + .36f) < .06f || Mathf.Cos(x * 18) > .9f && Mathf.Abs(y) < .18f; break;
                default: engraved = Mathf.Abs(r - .40f) < .035f || Mathf.Abs(r - .50f) < .018f; break;
            }

            bool edge = !Contains(artifact.Outline, x + .045f, y) || !Contains(artifact.Outline, x - .045f, y)
                     || !Contains(artifact.Outline, x, y + .045f) || !Contains(artifact.Outline, x, y - .045f);
            Color tone = edge || engraved ? new Color(.92f, .74f, .42f) : artifact.Tint;
            Color shaded = Color.Lerp(tone * .72f, tone, Mathf.Clamp01(.50f + y * .38f + Mathf.PerlinNoise(x * 9, y * 9) * .34f));
            shaded.a = 1;
            return shaded;
        }
    }
}

