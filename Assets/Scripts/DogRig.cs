using UnityEngine;
using UnityEngine.UI;

// Plays Caramelo's pixel-art animations. He sits while there is no income, then walks, runs and sprints
// as petiscos/second grow. Fast clicking pushes him up a gear and speeds up the animation.
//
// Frames are drawn in code by ProceduralArt.DogFrame (see ProceduralDog.cs), 120x120 cells like the old sheet:
// sit (0-7), seated loop (8-15), walk (16-27), run (28-39), sprint (40-51), happy walk (52-63).
public class DogRig
{
    const int CellSize = 120;
    public const int SitFrames = 8;                    // standing -> seated: frames 0..7
    public const int SeatedStart = 8, SeatedCount = 8; // looping seated pose
    public const int WalkStart = 16, RunStart = 28, SprintStart = 40, HappyStart = 52;
    public const int GaitCount = 12;                   // frames in each walk/run/sprint cycle
    public const int FrameCount = 64;

    // Pixel-art scale: 3 screen pixels per sprite pixel.
    const float Scale = 3f;
    // The feet sit on row 88 (from the top) of each 120px cell, i.e. 28 rows below the cell centre.
    const float FeetBelowCentre = 28f * Scale;
    public const float GroundY = -280f; // paws offset from the anchor (the ground strip top is at -215)
    // Speed lines trail behind the dog's body (he faces right): from his rump out to LineEndX.
    const float LineStartX = -90f, LineEndX = -330f;
    static float RandomLineY() { return GroundY + Random.Range(40f, 150f); }

    struct Clip
    {
        public int start, count;
        public bool loop;
        public Clip(int start, int count, bool loop) { this.start = start; this.count = count; this.loop = loop; }
    }

    static readonly Clip Sit = new Clip(0, SitFrames, false);
    static readonly Clip Seated = new Clip(SeatedStart, SeatedCount, true);
    static readonly Clip[] GaitClips =
    {
        new Clip(WalkStart, GaitCount, true),
        new Clip(RunStart, GaitCount, true),
        new Clip(SprintStart, GaitCount, true),
    };
    static readonly Clip WalkHappy = new Clip(HappyStart, GaitCount, true); // tail wagging, tongue out: upper half of the walk gait

    // Animation speed (frames/second) inside each gait, and where each gait sits on the effort scale.
    static readonly float[] FpsMin = { 18f, 22f, 26f };
    static readonly float[] FpsMax = { 28f, 30f, 40f };
    static readonly float[] EffortMin = { 0.03f, 1.2f, 2.6f };
    static readonly float[] EffortMax = { 1.2f, 2.6f, 5f };

    const float SeatedFps = 8f;
    const float SitFps = 14f;
    const float ClickDecay = 1.2f;
    const float GaitHysteresis = 0.35f;
    // Ground covered per animation frame: sprinting strides are much longer than walking ones,
    // so the world has to scroll faster than the frame rate alone suggests.
    static readonly float[] StridePerFrame = { 6.5f, 16f, 25f };
    float stridePx = 6.5f;

    readonly RectTransform rootRt, spriteRt;
    readonly Image spriteImage;
    readonly RectTransform[] speedLines = new RectTransform[6];
    readonly Image[] speedLineImages = new Image[6];
    readonly float[] speedLineY = new float[6];

    Clip clip = Seated;
    bool standing;
    float frameTime;
    float fps = SeatedFps;
    float clickEnergy;
    float movingBlend;
    float effortSmooth;
    int gait;
    bool walkHappy;
    int shownFrame = -1;


    // Horizontal speed (px/s) the ground should scroll at so the feet look planted.
    public float StrideSpeed { get; private set; }
    public RectTransform Root => rootRt;
    public float Drop { get { return drop; } set { drop = value; rootRt.anchoredPosition = new Vector2(0f, -value); } } // how far the whole dog is lowered from the usual ground line
    float drop;

    // What the mini dogs copy from him: whether he is moving, his current gait and animation speed, and his frames.
    public bool Running => StrideSpeed > 1f;
    public int Gait => gait;
    public float AnimFps => fps;
    public Sprite Frame(int index) { return ProceduralArt.DogFrame(index); }
    public static void GaitFrames(int g, out int start, out int count)
    {
        start = GaitClips[g].start;
        count = GaitClips[g].count;
    }
    public const float CellPx = CellSize, FeetBelow = 28f; // sprite cell size and rows from its centre down to the paws
    public const float FramesPerSecondSit = SitFps, FramesPerSecondSeated = SeatedFps;

    // The player made him sit: he stays seated, ignoring income and clicks, until this is turned off.
    public bool Sitting { get; set; }

    public DogRig(Transform parent, Vector2 anchor)
    {
        rootRt = NewRect("Dog", parent);
        rootRt.anchorMin = rootRt.anchorMax = anchor;
        rootRt.sizeDelta = new Vector2(700f, 520f);
        rootRt.anchoredPosition = Vector2.zero;

        var shadowRt = NewRect("Shadow", rootRt);
        shadowRt.anchoredPosition = new Vector2(0f, GroundY - 4f);
        shadowRt.sizeDelta = new Vector2(200f, 22f);
        var shadowImg = shadowRt.gameObject.AddComponent<Image>();
        shadowImg.sprite = ProceduralArt.Blob();
        shadowImg.color = new Color(0.3f, 0.12f, 0f, 0.2f);
        shadowImg.raycastTarget = false;

        for (int i = 0; i < speedLines.Length; i++)
        {
            var rt = NewRect("SpeedLine", rootRt);
            rt.sizeDelta = new Vector2(Random.Range(60f, 110f), 4f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ProceduralArt.RoundedRect();
            img.type = Image.Type.Sliced;
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = false;
            speedLines[i] = rt;
            speedLineImages[i] = img;
            speedLineY[i] = RandomLineY();
            rt.anchoredPosition = new Vector2(Random.Range(LineEndX, LineStartX), speedLineY[i]);
        }

        spriteRt = NewRect("Caramelo", rootRt);
        spriteRt.sizeDelta = new Vector2(CellSize * Scale, CellSize * Scale);
        spriteImage = spriteRt.gameObject.AddComponent<Image>();
        spriteImage.raycastTarget = false;
        spriteImage.preserveAspect = true;
        ShowFrame(Seated.start + Seated.count - 1);
        spriteRt.anchoredPosition = new Vector2(0f, GroundY + FeetBelowCentre);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    void ShowFrame(int index)
    {
        if (index == shownFrame) return;
        shownFrame = index;
        spriteImage.sprite = ProceduralArt.DogFrame(index);
    }

    public void Poke()
    {
        clickEnergy += 1f;
    }

    public void Tick(float dt, double cps)
    {
        if (Sitting) clickEnergy = 0f;
        clickEnergy *= Mathf.Exp(-dt * ClickDecay);
        float clickRate = clickEnergy * ClickDecay;
        float boost = 0.3f * Mathf.Max(0f, clickRate - 1f);

        // Stand up for any income or sustained clicking; sit back down once both are gone.
        if (Sitting) standing = false;
        else if (!standing && (cps > 0.0 || boost > 0.25f)) standing = true;
        else if (standing && cps <= 0.0 && boost < 0.1f) standing = false;

        // Smooth the effort so single clicks speed the stride up gradually instead of flipping clips.
        float baseEffort = Mathf.Log10(1f + (float)cps);
        float rawEffort = baseEffort + boost;
        float follow = rawEffort > effortSmooth ? 2.5f : 1.2f;
        effortSmooth = Mathf.Lerp(effortSmooth, rawEffort, 1f - Mathf.Exp(-dt * follow));
        float effort = effortSmooth;

        // Hysteresis: move up at the threshold, only come back down after dropping below it by a margin.
        while (gait < 2 && effort >= EffortMin[gait + 1]) gait++;
        while (gait > 0 && effort < EffortMin[gait] - GaitHysteresis) gait--;
        if (baseEffort > 0.7f) walkHappy = true;
        else if (baseEffort < 0.5f) walkHappy = false;

        float t = Mathf.InverseLerp(EffortMin[gait], EffortMax[gait], effort);
        float clickSpeed = 1f + 0.06f * Mathf.Min(clickRate, 12f);

        Clip desired;
        float targetFps;
        if (standing)
        {
            // The walk variant depends on income only, so clicking never swaps the walk cycle.
            desired = gait == 0 && walkHappy ? WalkHappy : GaitClips[gait];
            targetFps = Mathf.Lerp(FpsMin[gait], FpsMax[gait], t) * clickSpeed;
        }
        else if (IsMoving(clip))
        {
            desired = Sit; // lie down first, then settle into the looping seated pose
            targetFps = SitFps;
        }
        else
        {
            desired = clip; // keep sitting
            targetFps = clip.loop ? SeatedFps : SitFps;
        }

        if (desired.start != clip.start)
        {
            // Keep the same point in the cycle when changing between moving clips, so gait changes don't pop.
            float progress = clip.count > 0 ? frameTime / clip.count : 0f;
            frameTime = IsMoving(clip) && IsMoving(desired) ? progress * desired.count : 0f;
            clip = desired;
        }

        fps = Mathf.Lerp(fps, targetFps, 1f - Mathf.Exp(-dt * 6f));
        frameTime += fps * dt;

        if (clip.loop)
        {
            frameTime %= clip.count;
        }
        else if (frameTime >= clip.count)
        {
            clip = Seated;
            frameTime = 0f;
        }

        ShowFrame(clip.start + Mathf.Min((int)frameTime, clip.count - 1));

        movingBlend = Mathf.MoveTowards(movingBlend, IsMoving(clip) ? 1f : 0f, dt * 3f);
        stridePx = Mathf.Lerp(stridePx, StridePerFrame[gait], 1f - Mathf.Exp(-dt * 2f));
        StrideSpeed = IsMoving(clip) ? fps * stridePx : 0f;

        spriteRt.anchoredPosition = new Vector2(0f, GroundY + FeetBelowCentre);

        UpdateSpeedLines(dt, gait == 2 && standing ? Mathf.InverseLerp(0f, 0.5f, t + 0.3f) * movingBlend : 0f);
    }

    static bool IsMoving(Clip c)
    {
        return c.start != Sit.start && c.start != Seated.start;
    }

    void UpdateSpeedLines(float dt, float amount)
    {
        for (int i = 0; i < speedLines.Length; i++)
        {
            var rt = speedLines[i];
            var p = rt.anchoredPosition;
            p.x -= (500f + 600f * amount) * dt;
            if (p.x < LineEndX)
            {
                p.x = Random.Range(LineStartX - 30f, LineStartX);
                speedLineY[i] = RandomLineY();
            }
            p.y = speedLineY[i];
            rt.anchoredPosition = p;
            float fade = Mathf.Clamp01((p.x - LineEndX) / 120f);
            speedLineImages[i].color = new Color(1f, 1f, 1f, 0.55f * Mathf.Clamp01(amount) * fade);
        }
    }
}
