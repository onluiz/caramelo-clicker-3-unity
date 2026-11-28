using System;
using UnityEngine;

// "Padaria para Pets", drawn in code like the street lamp and the stall (see ProceduralStall.cs for DesignArt): a cosy
// shop with a scalloped tile roof, a bone-shaped sign under a chef's hat, a striped awning over a glowing window with a
// glass display of cookies, a chalkboard, a paw flag and a welcome mat. Layout is in
// design units (256 x 256, y up from the ground), drawn at 2 texture pixels per unit, like the old PNG's proportions.
public static partial class ProceduralArt
{
    const float BakeryS = 256f;
    const int BakeryPx = 2;
    static Sprite bakery;

    // 5x7 pixel letters for the sign.
    static readonly string[] FontRows =
    {
        "P ####. #...# #...# ####. #.... #.... #....",
        "A .###. #...# #...# ##### #...# #...# #...#",
        "D ####. #...# #...# #...# #...# #...# ####.",
        "R ####. #...# #...# ####. #.#.. #..#. #...#",
        "I ##### ..#.. ..#.. ..#.. ..#.. ..#.. #####",
        "O .###. #...# #...# #...# #...# #...# .###.",
        "S .#### #.... #.... .###. ....# ....# ####.",
        "E ##### #.... #.... ####. #.... #.... #####",
        "T ##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#..",
    };

    static string[] Glyph(char c)
    {
        foreach (var row in FontRows)
            if (row[0] == c) return row.Substring(2).Split(' ');
        return null;
    }

    // Writes `text` with its top edge at `top`, centred on `cx`; u = size of one font pixel.
    static void BakeryText(DesignArt A, string text, float cx, float top, float u, Color c)
    {
        float width = (text.Length * 6 - 1) * u;
        float x = cx - width * 0.5f;
        foreach (char ch in text)
        {
            var g = Glyph(ch);
            if (g != null)
                for (int r = 0; r < 7; r++)
                    for (int col = 0; col < 5; col++)
                        if (g[r][col] == '#')
                            A.Box(x + col * u, top - (r + 1) * u, x + (col + 1) * u, top - r * u, u * 0.25f, c, false);
            x += 6 * u;
        }
    }

    static Func<Vector2, float> ConvexFn(Vector2[] pts)
    {
        return p =>
        {
            float d = float.MinValue;
            for (int i = 0; i < pts.Length; i++)
            {
                var a = pts[i];
                var e = pts[(i + 1) % pts.Length] - a;
                d = Mathf.Max(d, Vector2.Dot(p - a, new Vector2(e.y, -e.x).normalized));
            }
            return d;
        };
    }

    static void Heart(DesignArt A, float cx, float cy, float s, Color c)
    {
        A.Circle(cx - 0.5f * s, cy + 0.35f * s, 0.58f * s, c, true, 0.6f);
        A.Circle(cx + 0.5f * s, cy + 0.35f * s, 0.58f * s, c, true, 0.6f);
        A.Poly(new[] { new Vector2(cx - 1.02f * s, cy + 0.2f * s), new Vector2(cx, cy - 1.1f * s), new Vector2(cx + 1.02f * s, cy + 0.2f * s) }, c, true, 0.6f);
        A.Circle(cx - 0.5f * s, cy + 0.35f * s, 0.5f * s, c, false);
        A.Circle(cx + 0.5f * s, cy + 0.35f * s, 0.5f * s, c, false);
    }

    static void Cupcake(DesignArt A, float cx, float cy, Color cup, Color frosting, Color cherry)
    {
        A.Poly(new[] { new Vector2(cx - 3.2f, cy - 3f), new Vector2(cx + 3.2f, cy - 3f), new Vector2(cx + 4f, cy + 1f), new Vector2(cx - 4f, cy + 1f) }, cup, true, 0.6f);
        A.Circle(cx, cy + 3f, 4.2f, frosting, true, 0.6f);
        A.Circle(cx, cy + 7f, 1.3f, cherry, false);
    }

    static Sprite BuildBakery()
    {
        var A = new DesignArt(BakeryS, BakeryS, BakeryPx);
        var dark = DesignArt.Outline;
        var plaster = new Color(0.965f, 0.870f, 0.670f);
        var wood = new Color(0.545f, 0.330f, 0.157f);
        var woodDark = new Color(0.357f, 0.200f, 0.094f);
        var woodLight = new Color(0.710f, 0.478f, 0.243f);
        var stone = new Color(0.780f, 0.700f, 0.580f);
        var cream = new Color(0.969f, 0.922f, 0.827f);
        var orange = new Color(0.930f, 0.500f, 0.180f);
        var orangeDark = new Color(0.800f, 0.380f, 0.120f);
        var glow = new Color(1.000f, 0.780f, 0.360f);
        var pink = new Color(0.950f, 0.620f, 0.680f);
        var red = new Color(0.840f, 0.250f, 0.220f);
        var brown = new Color(0.450f, 0.240f, 0.100f);
        var pawBrown = new Color(0.550f, 0.330f, 0.180f);

        // Shop body: plaster with timber beams, on a stone plinth.
        A.Box(30f, 14f, 190f, 150f, 0f, plaster);
        A.Box(30f, 14f, 38f, 150f, 0f, wood);
        A.Box(182f, 14f, 190f, 150f, 0f, wood);
        A.Box(30f, 138f, 190f, 150f, 0f, wood);
        A.Box(20f, 0f, 196f, 16f, 2f, stone);
        for (float x = 36f; x < 196f; x += 22f) A.Box(x, 0f, x + 0.8f, 16f, 0f, dark, false);
        A.Box(20f, 8f, 196f, 8.8f, 0f, dark, false);

        // Scalloped orange tile roof (rows drawn top to bottom so each row overlaps the one above).
        var roofPts = new[] { new Vector2(16f, 146f), new Vector2(204f, 146f), new Vector2(192f, 198f), new Vector2(28f, 198f) };
        var roofClip = ConvexFn(roofPts);
        A.Poly(roofPts, orangeDark, true);
        float[] rowY = { 188f, 174f, 160f, 148f };
        for (int row = 0; row < rowY.Length; row++)
        {
            float y = rowY[row];
            for (int i = -1; i < 12; i++)
            {
                float x = 22f + i * 18f + (row % 2 == 1 ? 9f : 0f);
                var center = new Vector2(x, y);
                A.Shape(p => Mathf.Max(Sdf.Circle(p, center, 11f), roofClip(p)), center - new Vector2(12f, 12f), center + new Vector2(12f, 12f), (i + row) % 3 == 0 ? orangeDark : orange, true, 0.7f);
            }
        }
        A.Box(24f, 196f, 196f, 203f, 2f, woodDark);

        // Arched door on the left, with a paw window.
        A.Box(36f, 14f, 80f, 21f, 1f, stone);
        var doorTop = new Vector2(58f, 96f);
        A.Shape(p => Mathf.Min(Sdf.Box(p, new Vector2(58f, 57f), new Vector2(18f, 43f), 0f), Sdf.Circle(p, doorTop, 18f)),
            new Vector2(38f, 20f), new Vector2(78f, 116f), wood);
        for (float x = 49f; x < 68f; x += 9.5f) A.Box(x, 22f, x + 0.7f, 100f, 0f, woodDark, false);
        A.Circle(58f, 82f, 9f, glow, true, 0.8f);
        A.Paw(58f, 80.5f, 2.6f, pawBrown);
        A.Circle(70f, 52f, 2.2f, new Color(0.95f, 0.78f, 0.25f), true, 0.5f);

        // Paw flag on a bracket.
        A.Capsule(new Vector2(30f, 142f), new Vector2(8f, 142f), 1.4f, woodDark);
        A.Box(8f, 102f, 30f, 140f, 2f, orange);
        A.Paw(19f, 118f, 3.6f, cream);

        // Window: glowing shop interior with shelves and jars.
        A.Box(82f, 22f, 166f, 112f, 2f, glow);
        A.Box(86f, 92f, 162f, 96f, 1f, woodLight);
        A.Box(86f, 72f, 162f, 76f, 1f, woodLight);
        for (int i = 0; i < 6; i++)
        {
            float x = 91f + i * 12.5f;
            A.Box(x, 96f, x + 9f, 106f, 1.5f, i % 2 == 0 ? pink : cream, true, 0.6f);
            A.Box(x, 106f, x + 9f, 109f, 0.5f, red, true, 0.6f);
        }
        for (int i = 0; i < 4; i++)
        {
            float x = 96f + i * 17f;
            A.Box(x, 76f, x + 10f, 86f, 1.5f, i % 2 == 0 ? cream : pink, true, 0.6f);
        }

        // Display counter: wood base, cookies and cupcakes behind glass.
        A.Box(80f, 14f, 168f, 34f, 2f, wood);
        A.Box(80f, 24f, 168f, 24.8f, 0f, woodDark, false);
        A.Bone(96f, 47f, 10f, 14f, 2.6f, new Color(0.96f, 0.84f, 0.58f));
        A.Bone(110f, 47f, -8f, 14f, 2.6f, new Color(0.96f, 0.84f, 0.58f));
        Heart(A, 124f, 47f, 5f, pink);
        Heart(A, 136f, 47f, 5f, new Color(0.93f, 0.50f, 0.58f));
        Cupcake(A, 148f, 44f, brown, pink, red);
        Cupcake(A, 158f, 44f, brown, cream, red);
        A.Box(84f, 34f, 164f, 62f, 3f, new Color(0.82f, 0.93f, 0.96f, 0.35f), false); // glass: no filled outline, it would hide the cookies
        A.Box(84f, 34f, 164f, 35f, 0f, dark, false);
        A.Box(84f, 61f, 164f, 62f, 0f, dark, false);
        A.Box(84f, 34f, 85f, 62f, 0f, dark, false);
        A.Box(163f, 34f, 164f, 62f, 0f, dark, false);
        A.Box(88f, 56f, 120f, 58f, 1f, new Color(1f, 1f, 1f, 0.55f), false);

        // Striped awning over the window.
        float[] xb = new float[9], xt = new float[9];
        for (int i = 0; i < 9; i++) { xb[i] = 80f + 11f * i; xt[i] = 86f + 9.5f * i; }
        for (int i = 0; i < 8; i++) A.Circle((xb[i] + xb[i + 1]) * 0.5f, 112f, 5.5f, i % 2 == 0 ? orange : cream);
        for (int i = 0; i < 8; i++)
            A.Poly(new[] { new Vector2(xb[i], 112f), new Vector2(xb[i + 1], 112f), new Vector2(xt[i + 1], 134f), new Vector2(xt[i], 134f) }, i % 2 == 0 ? orange : cream, false);
        for (int i = 0; i <= 8; i++) A.Capsule(new Vector2(xb[i], 112f), new Vector2(xt[i], 134f), 0.4f, dark, false);
        A.Box(78f, 134f, 170f, 141f, 2f, woodDark);

        // Chalkboard beside the window.
        A.Capsule(new Vector2(174f, 16f), new Vector2(166f, 1f), 1.6f, woodDark);
        A.Capsule(new Vector2(198f, 16f), new Vector2(206f, 1f), 1.6f, woodDark);
        A.Box(170f, 14f, 202f, 88f, 2f, woodLight);
        A.Box(174f, 18f, 198f, 84f, 1f, new Color(0.20f, 0.23f, 0.22f), false);
        var chalk = new Color(0.93f, 0.95f, 0.90f);
        A.Bone(186f, 68f, 0f, 18f, 3.4f, chalk, 0.5f);
        A.Box(176f, 56f, 196f, 56.8f, 0f, chalk, false);
        Cupcake(A, 186f, 38f, chalk, chalk, chalk);
        A.Box(176f, 24f, 196f, 24.8f, 0f, chalk, false);

        // Welcome mat.
        A.Box(84f, 0f, 164f, 7f, 2f, orange);
        A.Box(88f, 1.6f, 160f, 5.4f, 1f, cream, false);
        A.Paw(124f, 3.2f, 1.1f, pawBrown);

        // Bone-shaped sign with its name, under a chef's hat.
        var signKnobs = new[] { new Vector2(56f, 196f), new Vector2(56f, 224f), new Vector2(164f, 196f), new Vector2(164f, 224f) };
        A.Shape(p =>
        {
            float d = Sdf.Box(p, new Vector2(110f, 210f), new Vector2(54f, 18f), 8f);
            foreach (var k in signKnobs) d = Mathf.Min(d, Sdf.Circle(p, k, 12f));
            return d;
        }, new Vector2(42f, 182f), new Vector2(178f, 238f), cream, true, 1f);
        BakeryText(A, "PADARIA", 110f, 224f, 1.7f, brown);
        BakeryText(A, "DOS PETS", 110f, 209f, 1.7f, brown);
        A.Circle(101f, 238f, 7f, cream);
        A.Circle(119f, 238f, 7f, cream);
        A.Circle(110f, 242f, 8f, cream);
        A.Box(98f, 228f, 122f, 235f, 2f, cream);

        return A.Done();
    }
}
