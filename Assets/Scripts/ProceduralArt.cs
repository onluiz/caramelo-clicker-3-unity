using System;
using UnityEngine;

// All sprites are drawn at startup from signed distance functions, so the game ships with no image files.
public static partial class ProceduralArt
{
    static Sprite goldenBone, blob, rounded, gradient, gear, musicOn, musicOff;
    static readonly Sprite[] icons = new Sprite[12];

    public static Color Hex(string html)
    {
        ColorUtility.TryParseHtmlString(html, out var c);
        return c;
    }

    static class Sdf
    {
        public static float Circle(Vector2 p, Vector2 c, float r) { return (p - c).magnitude - r; }

        public static float Ellipse(Vector2 p, Vector2 c, float rx, float ry)
        {
            var q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
            return (q.magnitude - 1f) * Mathf.Min(rx, ry);
        }

        public static float Box(Vector2 p, Vector2 c, Vector2 half, float round = 0f)
        {
            var d = new Vector2(Mathf.Abs(p.x - c.x) - half.x + round, Mathf.Abs(p.y - c.y) - half.y + round);
            return Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
        }

        public static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        public static float Ring(Vector2 p, Vector2 c, float r, float thickness)
        {
            return Mathf.Abs((p - c).magnitude - r) - thickness;
        }

        public static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float s = Mathf.Sign((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
            return Mathf.Max(Edge(p, a, b, s), Mathf.Max(Edge(p, b, c, s), Edge(p, c, a, s)));
        }

        static float Edge(Vector2 p, Vector2 a, Vector2 b, float s)
        {
            var e = b - a;
            var n = new Vector2(e.y, -e.x).normalized * s;
            return Vector2.Dot(p - a, n);
        }
    }

    class Painter
    {
        // Shapes are described in units where the sprite height spans -1..1 (width scales with the aspect ratio).
        readonly int width, height;
        readonly Color[] px;

        public Painter(int size) : this(size, size) { }

        public Painter(int width, int height)
        {
            this.width = width;
            this.height = height;
            px = new Color[width * height];
        }

        // Composites one anti-aliased shape over what is already painted. `grow` inflates the shape (used for outlines).
        public void Fill(Func<Vector2, float> sdf, Color col, float grow = 0f)
        {
            FillRect(sdf, col, grow, 0, 0, width - 1, height - 1);
        }

        // Same, but only visits the pixels inside lo..hi (sprite units), which must cover the shape and its `grow`.
        public void Fill(Func<Vector2, float> sdf, Color col, float grow, Vector2 lo, Vector2 hi)
        {
            float unit = height * 0.5f;
            FillRect(sdf, col, grow,
                Mathf.Max(0, Mathf.FloorToInt(lo.x * unit + width * 0.5f)),
                Mathf.Max(0, Mathf.FloorToInt(lo.y * unit + height * 0.5f)),
                Mathf.Min(width - 1, Mathf.CeilToInt(hi.x * unit + width * 0.5f)),
                Mathf.Min(height - 1, Mathf.CeilToInt(hi.y * unit + height * 0.5f)));
        }

        void FillRect(Func<Vector2, float> sdf, Color col, float grow, int x0, int y0, int x1, int y1)
        {
            float unit = height * 0.5f;
            float pixel = 1f / unit;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2((x + 0.5f - width * 0.5f) / unit, (y + 0.5f - height * 0.5f) / unit);
                    float a = Mathf.Clamp01(0.5f - (sdf(p) - grow) / pixel) * col.a;
                    if (a <= 0f) continue;

                    int i = y * width + x;
                    var dst = px[i];
                    float outA = a + dst.a * (1f - a);
                    float k = dst.a * (1f - a);
                    px[i] = new Color(
                        (col.r * a + dst.r * k) / outA,
                        (col.g * a + dst.g * k) / outA,
                        (col.b * a + dst.b * k) / outA,
                        outA);
                }
            }
        }

        public void Shape(Func<Vector2, float> sdf, Color fill, Color outline, float outlineWidth)
        {
            Fill(sdf, outline, outlineWidth);
            Fill(sdf, fill);
        }

        public Sprite ToSprite(float ppu = 100f, Vector4 border = default, float pivotY = 0.5f)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, pivotY), ppu, 0, SpriteMeshType.FullRect, border);
        }
    }

    static float BoneSdf(Vector2 p)
    {
        float a = 35f * Mathf.Deg2Rad;
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        var q = new Vector2(c * p.x + s * p.y, -s * p.x + c * p.y);
        float d = Sdf.Capsule(q, new Vector2(-0.45f, 0f), new Vector2(0.45f, 0f), 0.15f);
        d = Mathf.Min(d, Sdf.Circle(q, new Vector2(-0.62f, 0.16f), 0.2f));
        d = Mathf.Min(d, Sdf.Circle(q, new Vector2(-0.62f, -0.16f), 0.2f));
        d = Mathf.Min(d, Sdf.Circle(q, new Vector2(0.62f, 0.16f), 0.2f));
        d = Mathf.Min(d, Sdf.Circle(q, new Vector2(0.62f, -0.16f), 0.2f));
        return d;
    }

    public static Sprite GoldenBone()
    {
        if (goldenBone != null) return goldenBone;
        var P = new Painter(128);
        P.Fill(BoneSdf, new Color(1f, 0.85f, 0.2f, 0.35f), 0.14f);
        P.Shape(BoneSdf, Hex("#FFD23F"), Hex("#B8860B"), 0.05f);
        P.Fill(p => Sdf.Ellipse(p, new Vector2(-0.12f, 0.1f), 0.22f, 0.05f), new Color(1f, 1f, 1f, 0.6f));
        return goldenBone = P.ToSprite();
    }

    // Settings cog: a disc with eight teeth and a hole.
    public static Sprite Gear()
    {
        if (gear != null) return gear;
        var P = new Painter(96);
        P.Shape(p =>
        {
            float d = Sdf.Circle(p, Vector2.zero, 0.58f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                var q = new Vector2(c * p.x + sn * p.y, -sn * p.x + c * p.y);
                d = Mathf.Min(d, Sdf.Box(q, new Vector2(0.7f, 0f), new Vector2(0.2f, 0.15f)));
            }
            return Mathf.Max(d, -Sdf.Circle(p, Vector2.zero, 0.26f));
        }, Hex("#EDE3D3"), Hex("#2B1A10"), 0.06f);
        return gear = P.ToSprite();
    }

    // Beamed pair of notes, with a red slash across it when the sound is off.
    public static Sprite MusicNote(bool muted)
    {
        if (muted ? musicOff != null : musicOn != null) return muted ? musicOff : musicOn;
        var P = new Painter(96);
        P.Shape(p =>
        {
            float d = Sdf.Ellipse(p, new Vector2(-0.5f, -0.5f), 0.27f, 0.2f);
            d = Mathf.Min(d, Sdf.Ellipse(p, new Vector2(0.38f, -0.36f), 0.27f, 0.2f));
            d = Mathf.Min(d, Sdf.Capsule(p, new Vector2(-0.3f, -0.45f), new Vector2(-0.3f, 0.6f), 0.07f));
            d = Mathf.Min(d, Sdf.Capsule(p, new Vector2(0.58f, -0.31f), new Vector2(0.58f, 0.74f), 0.07f));
            d = Mathf.Min(d, Sdf.Capsule(p, new Vector2(-0.3f, 0.62f), new Vector2(0.58f, 0.76f), 0.12f));
            return d;
        }, muted ? Hex("#9A8F80") : Hex("#EDE3D3"), Hex("#2B1A10"), 0.06f);
        if (muted)
            P.Shape(p => Sdf.Capsule(p, new Vector2(-0.8f, 0.8f), new Vector2(0.8f, -0.8f), 0.09f), Hex("#E24B3B"), Hex("#2B1A10"), 0.05f);
        var sprite = P.ToSprite();
        if (muted) musicOff = sprite; else musicOn = sprite;
        return sprite;
    }

    public static Sprite Blob()
    {
        if (blob != null) return blob;
        var P = new Painter(64);
        P.Fill(p => Sdf.Circle(p, Vector2.zero, 0.95f), Color.white);
        return blob = P.ToSprite();
    }

    public static Sprite RoundedRect()
    {
        if (rounded != null) return rounded;
        var P = new Painter(64);
        P.Fill(p => Sdf.Box(p, Vector2.zero, new Vector2(0.97f, 0.97f), 0.5f), Color.white);
        return rounded = P.ToSprite(100f, new Vector4(20, 20, 20, 20));
    }

    // Street lamp, rasterized once at 1 px per UI px: a wooden post with a lantern. The lit sprite holds only the glass,
    // to be faded in over the unlit one. Both share the same size, so they line up exactly.
    public const int LampW = 128, LampH = 481;
    static Sprite lampOff, lampOn;

    public static Sprite StreetLamp(bool lit)
    {
        if (lampOff == null) BuildStreetLamp();
        return lit ? lampOn : lampOff;
    }

    static void BuildStreetLamp()
    {
        float unit = LampH * 0.5f;
        // A rounded box given like a uGUI piece: horizontally centered, bottom edge at y (px from the bottom).
        Func<Vector2, float> Box(float w, float h, float y)
        {
            float r = Mathf.Min(16f, Mathf.Min(w, h) * 0.4f);
            var c = new Vector2(0f, (y + h * 0.5f - LampH * 0.5f) / unit);
            var half = new Vector2(w * 0.5f / unit, h * 0.5f / unit);
            return p => Sdf.Box(p, c, half, r / unit);
        }

        var wood = new Color(0.45f, 0.27f, 0.12f);
        var dark = new Color(0.30f, 0.17f, 0.08f);
        var cream = new Color(0.97f, 0.93f, 0.82f);
        const float gw = 50f, gh = 76f, gy = 350f;

        var off = new Painter(LampW, LampH);
        off.Fill(Box(84f, 26f, 0f), dark);
        off.Fill(Box(50f, 56f, 14f), wood);
        off.Fill(Box(22f, 300f, 50f), wood);
        off.Fill(Box(36f, 16f, 120f), dark);
        off.Fill(Box(80f, 18f, 338f), dark);
        off.Fill(Box(gw + 22f, gh + 14f, gy - 7f), wood);
        off.Fill(Box(gw, gh, gy), cream);
        off.Fill(Box(96f, 18f, 428f), dark);
        off.Fill(Box(60f, 20f, 442f), wood);
        off.Fill(Box(18f, 18f, 458f), dark);
        lampOff = off.ToSprite();

        var on = new Painter(LampW, LampH);
        on.Fill(Box(gw, gh, gy), new Color(1f, 0.78f, 0.30f));
        on.Fill(Box(gw * 0.55f, gh * 0.7f, gy + gh * 0.15f), new Color(1f, 0.96f, 0.72f));
        lampOn = on.ToSprite();
    }

    // Bonus trash can, rasterized once at 1 px per UI px: a steel bin with a tapered body, ridges, a rim, a lid and a knob.
    public const int CanW = 220, CanH = 278;
    static Sprite trashCan;

    public static Sprite TrashCan()
    {
        if (trashCan != null) return trashCan;
        float unit = CanH * 0.5f;
        // Shapes are given in px from the bottom, horizontally centered.
        Vector2 Px(Vector2 p) { return new Vector2(p.x * unit, p.y * unit + CanH * 0.5f); }
        Func<Vector2, float> Box(float hw, float y0, float y1, float r)
        {
            return p =>
            {
                var q = Px(p);
                var d = new Vector2(Mathf.Abs(q.x) - hw + r, Mathf.Abs(q.y - (y0 + y1) * 0.5f) - (y1 - y0) * 0.5f + r);
                return (Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r) / unit;
            };
        }
        // Body: half width goes from wBot at the bottom to wTop at the top.
        Func<Vector2, float> Body(float wBot, float wTop, float y0, float y1, float r)
        {
            return p =>
            {
                var q = Px(p);
                float t = Mathf.Clamp01((q.y - y0) / (y1 - y0));
                float hw = Mathf.Lerp(wBot, wTop, t);
                var d = new Vector2(Mathf.Abs(q.x) - hw + r, Mathf.Abs(q.y - (y0 + y1) * 0.5f) - (y1 - y0) * 0.5f + r);
                return (Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r) / unit;
            };
        }
        Func<Vector2, float> Groove(float x, float y0, float y1)
        {
            return p =>
            {
                var q = Px(p);
                return Sdf.Capsule(new Vector2(q.x, q.y), new Vector2(x, y0), new Vector2(x, y1), 7f) / unit;
            };
        }

        var steel = new Color(0.60f, 0.66f, 0.72f);
        var steelDark = new Color(0.43f, 0.49f, 0.56f);
        var steelLight = new Color(0.74f, 0.80f, 0.85f);

        var P = new Painter(CanW, CanH);
        P.Fill(Body(74f, 88f, 0f, 214f, 12f), steel);
        P.Fill(Box(84f, 0f, 16f, 8f), steelDark);                                   // foot band
        foreach (float gx in new[] { -34f, 0f, 34f })
            P.Fill(Groove(gx, 34f, 186f), steelDark);
        P.Fill(Box(100f, 204f, 226f, 10f), steelDark);                              // rim
        P.Fill(Box(92f, 222f, 258f, 17f), steelLight);                              // lid
        P.Fill(Box(86f, 222f, 236f, 7f), steel);                                    // lid shade
        P.Fill(Box(30f, 254f, 278f, 11f), steelDark);                               // knob
        return trashCan = P.ToSprite();
    }

    public static Sprite Gradient(Color top, Color bottom)
    {
        if (gradient != null) return gradient;
        const int h = 256;
        var tex = new Texture2D(2, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        for (int y = 0; y < h; y++)
        {
            var c = Color.Lerp(bottom, top, y / (h - 1f));
            tex.SetPixel(0, y, c);
            tex.SetPixel(1, y, c);
        }
        tex.Apply(false, true);
        return gradient = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite Icon(int index)
    {
        if (icons[index] != null) return icons[index];

        var line = Hex("#5A2E12");
        var P = new Painter(96);
        const float w = 0.06f;

        switch (index)
        {
            case 0:
                P.Shape(BoneSdf, Hex("#FFF6E0"), line, w);
                break;
            case 1: // bowl with kibble
                P.Shape(p => Mathf.Max(Sdf.Circle(p, new Vector2(0f, 0.25f), 0.45f), 0.05f - p.y), Hex("#B5722F"), line, 0.03f);
                P.Shape(p => Mathf.Max(Sdf.Ellipse(p, new Vector2(0f, 0.05f), 0.8f, 0.6f), p.y - 0.05f), Hex("#D9534F"), line, w);
                P.Shape(p => Sdf.Box(p, new Vector2(0f, 0.05f), new Vector2(0.85f, 0.07f), 0.07f), Hex("#EE7773"), line, 0.03f);
                break;
            case 2: // leash
                P.Shape(p => Sdf.Ring(p, new Vector2(-0.1f, 0.2f), 0.45f, 0.09f), Hex("#D9534F"), line, 0.04f);
                P.Shape(p => Sdf.Capsule(p, new Vector2(0.2f, -0.15f), new Vector2(0.65f, -0.65f), 0.1f), Hex("#D9534F"), line, 0.04f);
                P.Shape(p => Sdf.Circle(p, new Vector2(0.65f, -0.65f), 0.16f), Hex("#C0C0C0"), line, 0.04f);
                break;
            case 3: // pet shop
                P.Shape(p => Sdf.Box(p, new Vector2(0f, -0.25f), new Vector2(0.62f, 0.45f)), Hex("#FFE0A8"), line, w);
                P.Shape(p => Sdf.Tri(p, new Vector2(-0.82f, 0.18f), new Vector2(0.82f, 0.18f), new Vector2(0f, 0.85f)), Hex("#D9534F"), line, w);
                P.Shape(p => Sdf.Box(p, new Vector2(0f, -0.4f), new Vector2(0.16f, 0.3f)), Hex("#8A5A2B"), line, 0.03f);
                break;
            case 4: // biscuit
                P.Shape(p => Sdf.Circle(p, Vector2.zero, 0.75f), Hex("#E0A95F"), line, w);
                foreach (var c in new[] { new Vector2(-0.3f, 0.3f), new Vector2(0.3f, 0.35f), new Vector2(0.05f, -0.05f), new Vector2(-0.35f, -0.3f), new Vector2(0.38f, -0.25f) })
                {
                    var cc = c;
                    P.Fill(p => Sdf.Circle(p, cc, 0.1f), Hex("#5A2E12"));
                }
                break;
            case 5: // factory
                P.Shape(p => Sdf.Box(p, new Vector2(0.45f, 0.25f), new Vector2(0.13f, 0.4f)), Hex("#9A9A9A"), line, 0.04f);
                P.Shape(p => Sdf.Box(p, new Vector2(0f, -0.3f), new Vector2(0.78f, 0.38f)), Hex("#C8A27A"), line, w);
                P.Fill(p => Sdf.Box(p, new Vector2(-0.4f, -0.25f), new Vector2(0.14f, 0.14f)), Hex("#FFE066"));
                P.Fill(p => Sdf.Box(p, new Vector2(0f, -0.25f), new Vector2(0.14f, 0.14f)), Hex("#FFE066"));
                P.Fill(p => Sdf.Box(p, new Vector2(0.4f, -0.25f), new Vector2(0.14f, 0.14f)), Hex("#FFE066"));
                P.Fill(p => Sdf.Circle(p, new Vector2(0.55f, 0.8f), 0.13f), new Color(0.9f, 0.9f, 0.9f, 0.85f));
                break;
            case 6: // drumstick
                P.Shape(p => Sdf.Capsule(p, new Vector2(0.05f, -0.05f), new Vector2(0.55f, -0.55f), 0.09f), Hex("#FFF6E0"), line, 0.04f);
                P.Shape(p => Sdf.Circle(p, new Vector2(0.62f, -0.5f), 0.12f), Hex("#FFF6E0"), line, 0.04f);
                P.Shape(p => Sdf.Circle(p, new Vector2(0.5f, -0.62f), 0.12f), Hex("#FFF6E0"), line, 0.04f);
                P.Shape(p => Sdf.Ellipse(p, new Vector2(-0.18f, 0.18f), 0.52f, 0.46f), Hex("#B5522B"), line, w);
                P.Fill(p => Sdf.Ellipse(p, new Vector2(-0.3f, 0.32f), 0.2f, 0.1f), new Color(1f, 0.8f, 0.6f, 0.5f));
                break;
            case 7: // star
                P.Shape(p => p.magnitude - (0.5f + 0.2f * Mathf.Cos(5f * (Mathf.Atan2(p.y, p.x) - Mathf.PI / 2f))), Hex("#FFD23F"), line, w);
                break;
            case 8: // portal
                P.Shape(p => Sdf.Circle(p, Vector2.zero, 0.8f), Hex("#5B34B8"), line, w);
                P.Fill(p => Sdf.Circle(p, Vector2.zero, 0.6f), Hex("#8E63F0"));
                P.Fill(p => Sdf.Circle(p, Vector2.zero, 0.4f), Hex("#C7A8FF"));
                P.Fill(p => Sdf.Circle(p, Vector2.zero, 0.2f), Hex("#F4ECFF"));
                break;
            case 10: // black hole
                P.Shape(p => Sdf.Circle(p, Vector2.zero, 0.85f), Hex("#2B1B4D"), line, w);
                P.Fill(p => Sdf.Ring(p, Vector2.zero, 0.58f, 0.08f), Hex("#FF9F43"));
                P.Fill(p => Sdf.Circle(p, Vector2.zero, 0.4f), Hex("#0B0714"));
                break;
            case 11: // dimension
                P.Shape(p => Sdf.Circle(p, Vector2.zero, 0.85f), Hex("#1F8A70"), line, w);
                P.Fill(p => Sdf.Ring(p, Vector2.zero, 0.6f, 0.07f), Hex("#7EE8C8"));
                P.Fill(p => Sdf.Ring(p, Vector2.zero, 0.38f, 0.07f), Hex("#C9FFF0"));
                P.Fill(p => Sdf.Circle(p, Vector2.zero, 0.14f), Hex("#FFFFFF"));
                break;
            default: // paw
                var brown = Hex("#8A4B1F");
                P.Shape(p => Sdf.Ellipse(p, new Vector2(0f, -0.25f), 0.42f, 0.34f), brown, line, 0.04f);
                P.Shape(p => Sdf.Ellipse(p, new Vector2(-0.58f, 0.08f), 0.15f, 0.2f), brown, line, 0.04f);
                P.Shape(p => Sdf.Ellipse(p, new Vector2(-0.22f, 0.45f), 0.16f, 0.21f), brown, line, 0.04f);
                P.Shape(p => Sdf.Ellipse(p, new Vector2(0.22f, 0.45f), 0.16f, 0.21f), brown, line, 0.04f);
                P.Shape(p => Sdf.Ellipse(p, new Vector2(0.58f, 0.08f), 0.15f, 0.2f), brown, line, 0.04f);
                break;
        }

        return icons[index] = P.ToSprite();
    }
}
