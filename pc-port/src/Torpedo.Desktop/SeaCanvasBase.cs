using Torpedo.Core;

namespace Torpedo.Desktop;

internal abstract partial class SeaCanvasBase : Control
{
    public Camera Camera { get; } = new();
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Follow { get; set; } = true;
    public abstract void Recenter();
    public abstract void CenterOn(WorldPoint point);

    internal bool EditorMode;
    internal Action<Graphics>? EditorPaint;
    internal Action<MouseEventArgs>? EditorDown, EditorMove, EditorUp;
}
