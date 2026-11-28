using System;
using UnityEngine;

// Caramelo, drawn in code like the street lamp: every animation frame is rasterized from signed-distance shapes
// (torso, head, ears, tail, four two-bone legs) the first time it is shown, so the game ships no sprite sheet for him.
// Frames are 120x120 "cells" (DogRig.CellPx) drawn at 2 texture pixels per cell unit; the paws rest 28 units below the
// cell centre (DogRig.FeetBelow). The frame layout (sit, seated loop, walk, run, sprint, happy walk) lives in DogRig.
public static partial class ProceduralArt
{
    const int DogRes = 240;
    const float DogScale = 0.72f;   // dog units (paws at y = 0, facing +x) -> cell units
    const float DogShiftX = 5f;     // centres the dog, tail tip to nose, in the cell
    static readonly Sprite[] dogFrames = new Sprite[DogRig.FrameCount];

    static readonly Color DogCoat = new Color(0.851f, 0.545f, 0.235f);
    static readonly Color DogShade = new Color(0.710f, 0.435f, 0.169f);
    static readonly Color DogCream = new Color(0.969f, 0.898f, 0.765f);
    static readonly Color DogDark = new Color(0.169f, 0.102f, 0.063f);
    static readonly Color DogOutline = new Color(0.361f, 0.188f, 0.071f);
    static readonly Color DogTongue = new Color(0.910f, 0.400f, 0.478f);
    const float DogOutlineW = 0.85f * DogScale / 60f;

    // Per gait (walk, run, sprint): stride half-length and paw lift, ear swing, tail direction and wag.
    static readonly float[] DogAmp = { 9f, 13f, 17f };
    static readonly float[] DogLift = { 5f, 10f, 13f };
    static readonly float[] DogEarBase = { 14f, 40f, 75f };
    static readonly float[] DogEarFlap = { 6f, 14f, 10f };
    static readonly float[] DogTailBase = { 150f, 162f, 178f };
    static readonly float[] DogTailWag = { 12f, 8f, 5f };

    public static Sprite DogFrame(int index)
    {
        index = Mathf.Clamp(index, 0, DogRig.FrameCount - 1);
        if (dogFrames[index] == null) dogFrames[index] = BuildDogFrame(index);
        return dogFrames[index];
    }

    static Vector2 DogToSprite(Vector2 l)
    {
        return new Vector2((l.x - DogShiftX) * DogScale / 60f, (l.y * DogScale - 28f) / 60f);
    }

    // Paints one part given in dog units, with a dark outline unless `outline` is off. `pts` bound the part (plus `pad`).
    static void DogFill(Painter P, Func<Vector2, float> sdf, Color col, bool outline, float pad, Vector2[] pts)
    {
        var lo = pts[0];
        var hi = pts[0];
        for (int i = 1; i < pts.Length; i++)
        {
            lo = Vector2.Min(lo, pts[i]);
            hi = Vector2.Max(hi, pts[i]);
        }
        lo -= new Vector2(pad, pad);
        hi += new Vector2(pad, pad);
        Func<Vector2, float> f = p => sdf(new Vector2(p.x * 60f / DogScale + DogShiftX, (p.y * 60f + 28f) / DogScale)) * (DogScale / 60f);
        var plo = DogToSprite(lo);
        var phi = DogToSprite(hi);
        if (outline) P.Fill(f, DogOutline, DogOutlineW, plo, phi);
        P.Fill(f, col, 0f, plo, phi);
    }

    static Sprite BuildDogFrame(int index)
    {
        const float tau = Mathf.PI * 2f;
        float sit = 0f, ph = 0f, idleT = 0f;
        int gait = -1;
        bool happy = false, blink = false;
        if (index < DogRig.SeatedStart)
        {
            sit = (index + 1f) / DogRig.SitFrames;
        }
        else if (index < DogRig.WalkStart)
        {
            int k = index - DogRig.SeatedStart;
            sit = 1f;
            idleT = k / (float)DogRig.SeatedCount;
            blink = k == 5;
        }
        else
        {
            int k = index - DogRig.WalkStart;
            gait = k / DogRig.GaitCount;
            ph = k % DogRig.GaitCount / (float)DogRig.GaitCount;
            if (gait == 3) { gait = 0; happy = true; }
        }

        float bob = 0f, pitch = 0f;
        if (gait == 0) bob = 1.2f * Mathf.Abs(Mathf.Sin(tau * ph));
        else if (gait == 1) { bob = 2.5f + 2.5f * Mathf.Sin(tau * ph + 0.8f); pitch = 3f * Mathf.Sin(tau * ph + 2f); }
        else if (gait == 2) { bob = 3f + 3.5f * Mathf.Sin(tau * ph + 0.8f); pitch = 6f * Mathf.Sin(tau * ph + 2f); }
        float breath = gait < 0 ? 0.5f * sit * Mathf.Sin(tau * idleT) : 0f;

        // Torso: a capsule from the rump (pivot) to the chest. Sitting lowers the rump and tips the chest up.
        var pv = new Vector2(-14f, Mathf.Lerp(26f + bob, 11f, sit));
        float th = Mathf.Lerp(pitch, 48f, sit) * Mathf.Deg2Rad;
        var chest = pv + new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * (gait == 2 ? 31f : 28f);
        float tr = 11.5f + breath;
        var rearHip = pv + new Vector2(3f, -3f);
        var frontHip = chest + new Vector2(-3f, -4f);

        var headOff = Vector2.Lerp(new Vector2(12f, gait == 2 ? 7f : 10f), new Vector2(10f, 12f), sit);
        var hc = chest + headOff;
        if (gait == 0) hc.y += 0.8f * Mathf.Sin(tau * ph * 2f);
        else if (gait < 0) hc.y += breath * 0.8f;

        var P = new Painter(DogRes);
        void Part(Func<Vector2, float> sdf, Color col, float pad, params Vector2[] pts) { DogFill(P, sdf, col, true, pad, pts); }
        void Detail(Func<Vector2, float> sdf, Color col, float pad, params Vector2[] pts) { DogFill(P, sdf, col, false, pad, pts); }

        // Legs: foot paths are ellipses (planted while the foot moves back, lifted while it swings forward), solved with
        // a two-bone chain. Trot for the walk, gallop for the run and sprint.
        float amp = gait >= 0 ? DogAmp[gait] : 0f, lift = gait >= 0 ? DogLift[gait] : 0f;
        float offNearFront = 0f, offFarFront, offNearRear, offFarRear;
        if (gait >= 1) { offFarFront = 0.07f; offNearRear = 0.45f; offFarRear = 0.52f; }
        else { offFarFront = 0.5f; offNearRear = 0.5f; offFarRear = 0f; }

        void Leg(Vector2 hip, float off, bool front, bool near)
        {
            Vector2 foot;
            if (gait < 0) foot = new Vector2(hip.x, 0f);
            else
            {
                float a = tau * (ph + off);
                foot = new Vector2(hip.x + amp * Mathf.Cos(a), lift * Mathf.Max(0f, -Mathf.Sin(a)));
            }
            foot = Vector2.Lerp(foot, front ? new Vector2(hip.x + 4f, 0f) : new Vector2(3f, 0f), sit);

            float d = Mathf.Max((foot - hip).magnitude, 1f);
            float l = Mathf.Max(13f, d * 0.5f + 0.2f);
            float h = Mathf.Sqrt(Mathf.Max(l * l - d * d * 0.25f, 0f));
            var dv = (foot - hip) / d;
            var perp = new Vector2(-dv.y, dv.x);
            var mid = hip + dv * (d * 0.5f) + perp * (front ? -h : h); // elbows bend back, knees bend forward
            float r1 = front ? 4.4f : 5.4f;
            var col = near ? DogCoat : DogShade;
            Part(p => Mathf.Min(Sdf.Capsule(p, hip, mid, r1), Sdf.Capsule(p, mid, foot, 3.2f)), col, 8f, hip, mid, foot);
            var paw = foot + new Vector2(1.6f, 1.8f);
            Part(p => Sdf.Ellipse(p, paw, 4.8f, 3.1f), DogCream, 6f, paw);
        }

        // Far ear peeks over the head; far legs go behind the body.
        float earK = gait == 0 ? 2f : 1f;
        float earA = (gait < 0 ? 12f + 5f * sit * Mathf.Sin(tau * idleT * 2f) : DogEarBase[gait] + DogEarFlap[gait] * Mathf.Sin(tau * ph * earK + 0.5f)) * Mathf.Deg2Rad;
        var earDir = new Vector2(-Mathf.Sin(earA), -Mathf.Cos(earA));
        var farEarA = hc + new Vector2(1.5f, 8f);
        var farEarB = farEarA + earDir * 8f;
        Part(p => Sdf.Capsule(p, farEarA, farEarB, 3.6f), DogShade, 8f, farEarA, farEarB);

        Leg(rearHip, offFarRear, false, false);
        Leg(frontHip, offFarFront, true, false);

        // Tail: two segments curling up, with a cream tip.
        float tailBase = gait < 0 ? 150f : DogTailBase[gait];
        if (happy) tailBase = 140f;
        float wag = gait < 0 ? 22f * sit * Mathf.Sin(tau * idleT) : (happy ? 24f : DogTailWag[gait]) * Mathf.Sin(tau * ph * 2f + 1f);
        float a1 = (Mathf.Lerp(tailBase, 212f, sit) + wag) * Mathf.Deg2Rad;
        float a2 = a1 - 32f * Mathf.Deg2Rad;
        var t0 = pv + new Vector2(-5f, 3f);
        var t1 = t0 + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 11f;
        var t2 = t1 + new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * 10f;
        Func<Vector2, float> tail = p => Mathf.Min(Sdf.Capsule(p, t0, t1, 3.7f), Sdf.Capsule(p, t1, t2, 3f));
        Part(tail, DogCoat, 8f, t0, t1, t2);
        Detail(p => Mathf.Max(Sdf.Circle(p, t2, 4.4f), tail(p)), DogCream, 8f, t2);

        // Torso, neck and chest.
        Func<Vector2, float> torso = p => Mathf.Min(Sdf.Capsule(p, pv, chest, tr), Sdf.Capsule(p, chest, hc, 7.5f));
        Part(torso, DogCoat, 14f, pv, chest, hc);
        var chestSpot = chest + new Vector2(2f, -3.5f);
        Detail(p => Mathf.Max(Sdf.Circle(p, chestSpot, 7f), torso(p)), DogCream, 9f, chestSpot);

        // Folded hind leg when sitting.
        if (sit > 0.4f)
        {
            var haunch = pv + new Vector2(1f, -1f);
            Part(p => Sdf.Ellipse(p, haunch, 10.5f * sit, 9f * sit), DogCoat, 12f, haunch);
        }

        Leg(rearHip, offNearRear, false, true);
        Leg(frontHip, offNearFront, true, true);

        // Head: skull plus snout, cream muzzle, nose, eye and the floppy near ear. The tongue hangs out when he is happy.
        if (happy || gait == 2)
        {
            var tg = hc + new Vector2(11.5f, -7.5f);
            Part(p => Sdf.Ellipse(p, tg, 3f, 4.2f), DogTongue, 8f, tg);
        }
        var snout = hc + new Vector2(9.5f, -2.5f);
        Func<Vector2, float> head = p => Mathf.Min(Sdf.Circle(p, hc, 10.5f), Sdf.Ellipse(p, snout, 7.5f, 5.6f));
        Part(head, DogCoat, 14f, hc);
        var muzzle = hc + new Vector2(10.5f, -3.6f);
        Detail(p => Mathf.Max(Sdf.Ellipse(p, muzzle, 6.8f, 4.4f), head(p)), DogCream, 12f, hc);
        var nose = hc + new Vector2(16.2f, -0.8f);
        Detail(p => Sdf.Circle(p, nose, 2.5f), DogDark, 6f, nose);

        var eye = hc + new Vector2(4.8f, 3f);
        if (blink)
        {
            var e0 = eye + new Vector2(-1.5f, 0f);
            var e1 = eye + new Vector2(1.5f, 0f);
            Detail(p => Sdf.Capsule(p, e0, e1, 0.6f), DogDark, 4f, e0, e1);
        }
        else
        {
            Detail(p => Sdf.Circle(p, eye, 2.1f), DogDark, 4f, eye);
            var glint = eye + new Vector2(0.7f, 0.8f);
            Detail(p => Sdf.Circle(p, glint, 0.75f), Color.white, 3f, glint);
        }

        var earA0 = hc + new Vector2(-4.5f, 6.5f);
        var earB0 = earA0 + earDir * 9.5f;
        Part(p => Sdf.Capsule(p, earA0, earB0, 4.3f), DogShade, 9f, earA0, earB0);

        return P.ToSprite();
    }
}
