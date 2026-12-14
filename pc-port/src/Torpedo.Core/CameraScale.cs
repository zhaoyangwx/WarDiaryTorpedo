namespace Torpedo.Core;

public sealed partial class Camera
{
    public static IReadOnlyList<double> ScaleSteps { get; } =
        Array.AsReadOnly(new[] { .03125, .0625, .125, .25, .5, 1, 2, 4, 8 });
    public bool IsFit { get; private set; }
    private LegacyMap? wrapMap;
    public bool Wrapping => wrapMap != null;
    public string ZoomLabel => IsFit ? "全图" : $"{Zoom:0.#####}×";

    private double FitZoom(double width, double height) =>
        Width > 0 && Height > 0 ? Math.Min(Width / width, Height / (height * .75)) : Zoom;

    public void Constrain(LegacyMap map)
    {
        wrapMap = map.WrapX ? map : null;
        if (Width > 0 && Height > 0 && Zoom <= FitZoom(map.Width, map.Height)) IsFit = true;
        ClampToWorld(map.Width, map.Height);
    }

    // Zero selects a live fit so a resize or a splitter drag preserves the whole chart.
    public void SelectScale(LegacyMap map, double scale, WorldPoint anchor)
    {
        if (scale == 0 || (scale <= FitZoom(map.Width, map.Height)))
        {
            if (!IsFit) Center = new(map.Width / 2d, map.Height / 2d);
            IsFit = true;
        }
        else
            SetZoom(scale, anchor);
        Constrain(map);
    }

    public double NextScale(LegacyMap map, bool closer)
    {
        double fit = FitZoom(map.Width, map.Height);
        if (closer) return ScaleSteps.FirstOrDefault(z => z > Zoom, IsFit ? 0 : Zoom);
        if (IsFit) return 0;
        return ScaleSteps.LastOrDefault(z => z < Zoom && z > fit);
    }

    public WorldPoint MapPoint(WorldPoint screen)
    {
        var point = ScreenToWorld(screen);
        return Wrapping && screen.X >= HorizontalInset && screen.X < Width - HorizontalInset ? new(wrapMap!.NormalizeX(point.X), point.Y) : point;
    }

    public double HorizontalInset => Wrapping ? Math.Max(0, (Width - wrapMap!.Width * Zoom) / 2) : 0;

    // Project the base map without wrapping its origin. At most one extra strip is visible.
    public int ExtraStrip
    {
        get
        {
            if (!Wrapping) return 0;
            double half = Math.Min(Width / Zoom, wrapMap!.Width) / 2;
            return Center.X < half ? -1 : Center.X + half > wrapMap.Width ? 1 : 0;
        }
    }
}
