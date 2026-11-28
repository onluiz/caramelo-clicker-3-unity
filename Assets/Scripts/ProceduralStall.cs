using System;
using UnityEngine;

// The "O Início" stall, drawn in code like the street lamp: three sprites (bare, stocked and patched, repaired with a
// bone sign), each rasterized once on first use. They keep the proportions of the old 160x137 pixel-art PNGs, so the
// town layout and the goods that sit on the bare stall's counter (stall-treats, stall-feed) line up as before.
// Layout is in "design units" (160 wide, 137 tall, y up from the ground), drawn at 3 texture pixels per unit.
public static partial class ProceduralArt
{
    const float StallW = 160f, StallH = 137f;
    const int StallPx = 3;
    static Sprite stallBare, stallStocked, stallRepaired;

    public static bool IsProp(string file)
    {
        return file == "dog-stall" || file == "stall-bad-full" || file == "stall-good-full" || file == "padaria";
    }

    // Returns the sprite (pivot at the bottom centre) of a prop drawn in code, or null for the PNG props. Domain reload is
    // off in the Editor, so a static sprite can be destroyed between Play sessions: Unity's own null check catches that
    // (a plain `??` would hand back the dead sprite and the stall would never show up).
    public static Sprite Prop(string file)
    {
        switch (file)
        {
            case "dog-stall":
                if (stallBare == null) stallBare = BuildStall(0);
                return stallBare;
            case "stall-bad-full":
                if (stallStocked == null) stallStocked = BuildStall(1);
                return stallStocked;
            case "stall-good-full":
                if (stallRepaired == null) stallRepaired = BuildStall(2);
                return stallRepaired;
            case "padaria":
                if (bakery == null) bakery = BuildBakery();
                return bakery;
            default: return null;
        }
    }

    // Paints shapes given in design units on a Painter, with a dark outline.
    sealed class DesignArt
    {
        readonly Painter P;
        readonly int w, h;
        readonly float s, unit;
        public static readonly Color Outline = new Color(0.239f, 0.125f, 0.063f);

        public DesignArt(float widthUnits, float heightUnits, int pxPerUnit)
        {
            s = pxPerUnit;
            w = Mathf.RoundToInt(widthUnits * s);
            h = Mathf.RoundToInt(heightUnits * s);
            unit = h * 0.5f;
            P = new Painter(w, h);
        }

        Vector2 ToDesign(Vector2 p) { return new Vector2((p.x * unit + w * 0.5f) / s, (p.y * unit + h * 0.5f) / s); }
        Vector2 ToSprite(Vector2 d) { return new Vector2((d.x * s - w * 0.5f) / unit, (d.y * s - h * 0.5f) / unit); }

        public void Shape(Func<Vector2, float> sdf, Vector2 lo, Vector2 hi, Color fill, bool outline = true, float ow = 0.9f)
        {
            Func<Vector2, float> f = p => sdf(ToDesign(p)) * s / unit;
            var pad = new Vector2(ow + 1f, ow + 1f);
            var plo = ToSprite(lo - pad);
            var phi = ToSprite(hi + pad);
            if (outline) P.Fill(f, Outline, ow * s / unit, plo, phi);
            P.Fill(f, fill, 0f, plo, phi);
        }

        public void Box(float x0, float y0, float x1, float y1, float round, Color c, bool outline = true, float ow = 0.9f)
        {
            var center = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
            var half = new Vector2((x1 - x0) * 0.5f, (y1 - y0) * 0.5f);
            float r = Mathf.Min(round, Mathf.Min(half.x, half.y));
            Shape(p => Sdf.Box(p, center, half, r), new Vector2(x0, y0), new Vector2(x1, y1), c, outline, ow);
        }

        public void Circle(float cx, float cy, float r, Color c, bool outline = true, float ow = 0.9f)
        {
            var center = new Vector2(cx, cy);
            Shape(p => Sdf.Circle(p, center, r), center - new Vector2(r, r), center + new Vector2(r, r), c, outline, ow);
        }

        public void Capsule(Vector2 a, Vector2 b, float r, Color c, bool outline = true, float ow = 0.9f)
        {
            var d = new Vector2(r, r);
            Shape(p => Sdf.Capsule(p, a, b, r), Vector2.Min(a, b) - d, Vector2.Max(a, b) + d, c, outline, ow);
        }

        public void Ring(float cx, float cy, float r, float thickness, Color c)
        {
            var center = new Vector2(cx, cy);
            float e = r + thickness;
            Shape(p => Sdf.Ring(p, center, r, thickness), center - new Vector2(e, e), center + new Vector2(e, e), c, false);
        }

        // Convex polygon, corners counter-clockwise.
        public void Poly(Vector2[] pts, Color c, bool outline = true, float ow = 0.9f)
        {
            var lo = pts[0];
            var hi = pts[0];
            for (int i = 1; i < pts.Length; i++) { lo = Vector2.Min(lo, pts[i]); hi = Vector2.Max(hi, pts[i]); }
            Shape(p =>
            {
                float d = float.MinValue;
                for (int i = 0; i < pts.Length; i++)
                {
                    var a = pts[i];
                    var e = pts[(i + 1) % pts.Length] - a;
                    var n = new Vector2(e.y, -e.x).normalized;
                    d = Mathf.Max(d, Vector2.Dot(p - a, n));
                }
                return d;
            }, lo, hi, c, outline, ow);
        }

        // A bone lying at an angle: a shaft with two knobs at each end.
        public void Bone(float cx, float cy, float degrees, float length, float r, Color c, float ow = 0.6f)
        {
            float a = degrees * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var perp = new Vector2(-dir.y, dir.x);
            var center = new Vector2(cx, cy);
            var e0 = center - dir * (length * 0.5f - r);
            var e1 = center + dir * (length * 0.5f - r);
            float k = r * 0.62f;
            Func<Vector2, float> sdf = p =>
            {
                float d = Sdf.Capsule(p, e0, e1, r * 0.55f);
                d = Mathf.Min(d, Sdf.Circle(p, e0 + perp * k, r * 0.75f));
                d = Mathf.Min(d, Sdf.Circle(p, e0 - perp * k, r * 0.75f));
                d = Mathf.Min(d, Sdf.Circle(p, e1 + perp * k, r * 0.75f));
                d = Mathf.Min(d, Sdf.Circle(p, e1 - perp * k, r * 0.75f));
                return d;
            };
            float ext = length * 0.5f + r;
            Shape(sdf, center - new Vector2(ext, ext), center + new Vector2(ext, ext), c, true, ow);
        }

        // Paw print: a pad and four toes, k = overall size.
        public void Paw(float cx, float cy, float k, Color c)
        {
            var pad = new Vector2(cx, cy - 0.2f * k);
            Shape(p => Sdf.Ellipse(p, pad, 1.15f * k, 0.9f * k), pad - new Vector2(2f * k, 2f * k), pad + new Vector2(2f * k, 2f * k), c, false);
            Circle(cx - 1.35f * k, cy + 0.9f * k, 0.48f * k, c, false);
            Circle(cx - 0.47f * k, cy + 1.75f * k, 0.48f * k, c, false);
            Circle(cx + 0.47f * k, cy + 1.75f * k, 0.48f * k, c, false);
            Circle(cx + 1.35f * k, cy + 0.9f * k, 0.48f * k, c, false);
        }

        public Sprite Done() { return P.ToSprite(100f, default, 0f); }
    }

    // tier 0: bare, with a patched awning; 1: stocked shelves and crates, patch still there; 2: repaired, with a bone sign.
    static Sprite BuildStall(int tier)
    {
        var wood = new Color(0.545f, 0.330f, 0.157f);
        var woodDark = new Color(0.357f, 0.200f, 0.094f);
        var woodLight = new Color(0.710f, 0.478f, 0.243f);
        var cream = new Color(0.969f, 0.922f, 0.827f);
        var orange = new Color(0.910f, 0.450f, 0.120f);
        var red = new Color(0.840f, 0.250f, 0.220f);
        var blue = new Color(0.240f, 0.500f, 0.820f);
        var green = new Color(0.300f, 0.660f, 0.400f);
        var pawBrown = new Color(0.550f, 0.330f, 0.180f);
        var tan = new Color(0.850f, 0.650f, 0.360f);
        var dark = DesignArt.Outline;
        var A = new DesignArt(StallW, StallH, StallPx);

        // Posts, back wall and the counter.
        A.Box(10f, 0f, 22f, 100f, 1.5f, wood);
        A.Box(138f, 0f, 150f, 100f, 1.5f, wood);
        A.Box(21f, 18f, 139f, 100f, 0f, woodDark);
        for (float x = 33f; x < 139f; x += 12f) A.Box(x - 0.4f, 18f, x + 0.4f, 100f, 0f, dark, false);
        A.Box(8f, 4f, 152f, 41f, 2f, wood);
        A.Box(8f, 16f, 152f, 17f, 0f, woodDark, false);
        A.Box(8f, 28f, 152f, 29f, 0f, woodDark, false);
        A.Box(3f, 40f, 157f, 46f, 2f, woodLight);

        if (tier >= 1)
        {
            // Back shelf with food boxes, bags and cans.
            A.Box(22f, 64f, 138f, 69f, 1f, woodLight);
            A.Box(30f, 69f, 50f, 84f, 2f, red);
            A.Circle(40f, 76f, 5f, cream, false);
            A.Circle(35.5f, 81f, 2.3f, pawBrown, false);
            A.Circle(44.5f, 81f, 2.3f, pawBrown, false);
            A.Circle(38.3f, 76.8f, 0.8f, dark, false);
            A.Circle(41.7f, 76.8f, 0.8f, dark, false);
            A.Circle(40f, 74.6f, 1f, dark, false);
            A.Box(54f, 69f, 73f, 82f, 3f, blue);
            A.Paw(63.5f, 73f, 2.6f, cream);
            A.Box(77f, 69f, 96f, 81f, 3f, green);
            A.Box(77f, 72f, 96f, 76f, 0f, cream, false);
            for (int i = 0; i < 3; i++)
            {
                float x0 = 100f + i * 12f;
                A.Box(x0, 69f, x0 + 10f, 78f, 2f, blue);
                A.Box(x0, 72f, x0 + 10f, 75f, 0f, cream, false);
            }

            // Crates on the counter: bones, biscuits and oranges, with a ball on each side of the middle one.
            A.Bone(22f, 57f, 20f, 15f, 2.8f, cream);
            A.Bone(31f, 59f, -15f, 15f, 2.8f, cream);
            A.Bone(40f, 57f, 12f, 15f, 2.8f, cream);
            A.Box(12f, 46f, 48f, 56f, 1.5f, woodLight);
            float[,] biscuits = { { 70f, 58f }, { 79f, 59f }, { 88f, 58f }, { 74.5f, 63.5f }, { 83.5f, 63.5f } };
            for (int i = 0; i < 5; i++) A.Box(biscuits[i, 0] - 4f, biscuits[i, 1] - 4f, biscuits[i, 0] + 4f, biscuits[i, 1] + 4f, 2f, tan, true, 0.6f);
            A.Box(62f, 46f, 98f, 56f, 1.5f, woodLight);
            float[,] fruit = { { 120f, 59f }, { 129f, 60f }, { 138f, 59f }, { 124.5f, 64.5f }, { 133.5f, 65f } };
            for (int i = 0; i < 5; i++) A.Circle(fruit[i, 0], fruit[i, 1], 4.6f, new Color(0.95f, 0.55f, 0.15f), true, 0.6f);
            A.Box(112f, 46f, 148f, 56f, 1.5f, woodLight);
            A.Circle(55f, 51.5f, 5f, red);
            A.Circle(105f, 51.5f, 5f, blue);

            // Leashes hanging from the awning.
            A.Ring(14f, 84f, 8f, 1.3f, blue);
            A.Ring(146f, 84f, 8f, 1.3f, red);
        }

        // Cloth banner on the front of the counter, with a paw print.
        A.Box(54f, 6f, 106f, 40f, 2.5f, cream);
        A.Paw(80f, 19f, 5.2f, pawBrown);

        // Striped awning: scallops first (the stripes cover their upper halves), then the six stripes and their seams.
        float[] xb = { 2f, 28f, 54f, 80f, 106f, 132f, 158f };
        float[] xt = { 20f, 40f, 60f, 80f, 100f, 120f, 140f };
        const float awnB = 98f, awnT = 126f;
        for (int i = 0; i < 6; i++) A.Circle((xb[i] + xb[i + 1]) * 0.5f, awnB, 13f, i % 2 == 0 ? orange : cream);
        for (int i = 0; i < 6; i++)
        {
            var quad = new[] { new Vector2(xb[i], awnB), new Vector2(xb[i + 1], awnB), new Vector2(xt[i + 1], awnT), new Vector2(xt[i], awnT) };
            A.Poly(quad, i % 2 == 0 ? orange : cream, false);
        }
        for (int i = 0; i <= 6; i++) A.Capsule(new Vector2(xb[i], awnB), new Vector2(xt[i], awnT), 0.45f, dark, false);
        A.Box(12f, 125f, 148f, 132f, 2.5f, woodDark);
        A.Box(16f, 132f, 144f, 136f, 2f, wood);

        if (tier < 2)
        {
            // Patch with stitches on the left stripe.
            A.Box(24f, 104f, 42f, 118f, 1f, new Color(0.96f, 0.77f, 0.54f), true, 0.6f);
            foreach (var cx in new[] { 26.5f, 39.5f })
                foreach (var cy in new[] { 106.5f, 115.5f })
                    A.Circle(cx, cy, 0.7f, dark, false);
        }
        else
        {
            // Bone sign over the awning, with a paw on it.
            A.Bone(80f, 112f, 0f, 50f, 8f, cream, 0.9f);
            A.Paw(80f, 110.5f, 3.4f, pawBrown);
        }

        return A.Done();
    }
}
