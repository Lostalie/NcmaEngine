using System.Numerics;
using Ncma.Rendering;
using Ncma.Text;

namespace Ncma.Ui.Rendering;

public sealed class UiImageAsset
{
    private readonly byte[] _rgba;
    public Guid Id { get; } public uint Width { get; } public uint Height { get; }
    public UiImageAsset(Guid id, uint width, uint height, ReadOnlySpan<byte> rgba)
    {
        if (id == Guid.Empty || width == 0 || height == 0 || width > 4096 || height > 4096 || (ulong)width * height * 4 != (ulong)rgba.Length) throw new ArgumentException("UI image identity/RGBA budget.");
        Id = id; Width = width; Height = height; _rgba = rgba.ToArray();
    }
    internal ReadOnlySpan<byte> Rgba => _rgba;
    public byte[] CopyRgba() => (byte[])_rgba.Clone();
}

// Shared Editor/Player UI composition. The host prepares it OUTSIDE simulation/render submission.
// Assets are immutable copied data resolved by trusted UUID adapters, never paths from UI/Agent.
// Static Prepare is O(1), no document serialization/shaping/upload. Dynamic changes prepare a new
// display list while retaining the old candidate until validation/resource preparation succeeds.
public sealed class UiCanvas : IDisposable, IUiTextMetrics
{
    private sealed record Run(PreparedText Text, UiGpuImage Image, float Width, float Height, float Scale, float Size);
    private readonly UiDefinition _definition; private readonly RendererSession _renderer; private readonly TextService? _text;
    private readonly UiElement[] _textElements;
    private readonly Dictionary<Guid,UiColor> _colors;
    private readonly UiDisplayListBuilder _builder;
    private readonly HashSet<Guid> _emptyText = [];
    private readonly Dictionary<Guid, PreparedFont> _fonts = [];
    private readonly Dictionary<Guid, UiGpuImage> _images = [];
    private readonly Dictionary<Guid, Run> _runs = [];
    // Explicit retention on failed GPU/resource close; Dispose can be retried, no unload after failure.
    private readonly List<IDisposable> _retained = [];
    private readonly UiGpuImage _white;
    private UiGpuList? _list; private UiViewport? _preparedViewport; private ulong _preparedRevision = ulong.MaxValue;
    private bool _disposed;
    public UiRuntime Runtime { get; }
    public ulong Preparations { get; private set; }
    public Vector2? InputCaretPixels { get; private set; }
    private UiCanvas(UiDocument document, RendererSession renderer, TextService? text,UiRuntime? retainedRuntime=null)
    {
        ArgumentNullException.ThrowIfNull(document); _definition = document.Capture(); _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer)); _text = text;
        _textElements=_definition.Elements.Where(e=>e.Kind is UiKind.Text or UiKind.Button or UiKind.TextInput).ToArray();
        _colors=_definition.Tokens.ToDictionary(t=>t.Id,t=>t.Color);
        _builder=new(renderer);
        renderer.PrepareDefaultUiShaders();
        Runtime = retainedRuntime??new(document, this); _ = Runtime.Stamp;
        _white = renderer.CreateUiImage(1, 1, new byte[] { 255, 255, 255, 255 });
    }
    public static UiCanvas Create(UiDocument document, RendererSession renderer, TextService? text,
        IReadOnlyDictionary<Guid, FontAsset>? fonts = null, IReadOnlyDictionary<Guid, UiImageAsset>? images = null)
        =>CreateCore(document,renderer,text,fonts,images,null);
    // Only the existing SceneUiPresentation owner may reattach its runtime after closing the
    // old canvas. Ordinary callers cannot attach one mutable runtime to competing GPU canvases.
    internal static UiCanvas Recreate(UiRuntime runtime,RendererSession renderer,TextService? text,
        IReadOnlyDictionary<Guid,FontAsset> fonts,IReadOnlyDictionary<Guid,UiImageAsset> images)
        =>CreateCore(new(runtime.CaptureDefinition()),renderer,text,fonts,images,runtime);
    private static UiCanvas CreateCore(UiDocument document,RendererSession renderer,TextService? text,
        IReadOnlyDictionary<Guid,FontAsset>? fonts,IReadOnlyDictionary<Guid,UiImageAsset>? images,UiRuntime? runtime)
    {
        var canvas = new UiCanvas(document, renderer, text,runtime);
        try { canvas.LoadAssets(fonts, images); return canvas; }
        catch (Exception creation) when (creation is not OutOfMemoryException) {
            try { canvas.Dispose(); }
            catch (Exception close) when (close is not OutOfMemoryException) { throw new UiCanvasRecoveryException(canvas, creation, close); }
            throw;
        }
    }
    private void LoadAssets(IReadOnlyDictionary<Guid, FontAsset>? fonts, IReadOnlyDictionary<Guid, UiImageAsset>? images)
    {
            foreach (Guid id in _definition.Elements.Select(e => e.Font).Where(id => id != Guid.Empty).Distinct()) {
                if (_text is null || fonts is null || !fonts.TryGetValue(id, out var font) || font.Id != id) throw new ArgumentException("Prepared explicit font assets required.");
                _fonts.Add(id, _text.CreateFont(font));
            }
            foreach (Guid id in _definition.Elements.Select(e => e.Image).Where(id => id != Guid.Empty).Distinct()) {
                if (images is null || !images.TryGetValue(id, out var image) || image.Id != id) throw new ArgumentException("Prepared explicit image assets required.");
                _images.Add(id, _renderer.CreateUiImage(image.Width, image.Height, image.Rgba));
            }
    }
    public Vector2 Measure(UiElement element, float availableWidth)
    {
        if (element.Text.Length == 0) return new(0, element.FontSize);
        if (!_runs.TryGetValue(element.Id, out var run) || run.Text.Text != element.Text || run.Text.FontId != element.Font || run.Size != element.FontSize) throw new InvalidOperationException("Matching prepared text required.");
        return new(run.Text.Metrics.ContentWidth, run.Text.Metrics.ContentHeight);
    }
    private static (float Width,float Height) TextSize(UiElement e, string content, float width, float height, float scale)
    {
        var pad = e.Layout.Padding;
        width = Math.Max(1, width - pad.Left - pad.Right);
        height = Math.Max(1, height - pad.Top - pad.Bottom);
        // Keep single-line edits visible near the caret, without growing the layout slot.
        if (e.Kind == UiKind.TextInput && !content.Contains('\n'))
            width = Math.Max(width, Math.Min(MathF.Floor(4096 / scale), (content.Length + 1) * e.FontSize * 1.25f));
        return (width,height);
    }

    private static UiLayoutBox Inset(UiLayoutBox box, float left, float top, float width, float height) =>
        box with { Rect = new(0,0,width,height), Transform = Matrix3x2.CreateTranslation(left,top) * box.Transform };

    public void Prepare(UiViewport viewport)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); _ = Runtime.Stamp; viewport.Validate();
        if (_preparedViewport == viewport && _preparedRevision == Runtime.PresentationRevision) return;
        _preparedRevision = ulong.MaxValue; // A failed new preparation cannot submit an old list as current UI.
        foreach (var e in _textElements) {
            string content = Runtime.DisplayText(e.Id);
            if (content.Length == 0) {
                if(_runs.Remove(e.Id,out var old)){_retained.Add(old.Image);_retained.Add(old.Text);}
                if(!_emptyText.Contains(e.Id)){Runtime.PreparedText(e.Id,this);_emptyText.Add(e.Id);}
                continue;
            }
            _emptyText.Remove(e.Id);
            // Keep final wrapped metrics on paint-only updates. Replacing them with
            // provisional viewport-wide metrics would reshape twice on every focus/value change.
            // A failed preparation may have replaced only some runs at another DPI
            // without publishing that viewport. Validate the run itself as well.
            if(_preparedViewport==viewport&&_runs.TryGetValue(e.Id,out var current)&&current.Text.Text==content&&current.Scale==viewport.Scale&&current.Size==e.FontSize)continue;
            float w = e.Layout.WidthMode == UiSizing.Fixed ? Math.Max(1, e.Layout.Width) : Math.Clamp(viewport.Width / viewport.Scale, 1, Math.Min(e.Layout.MaxWidth, 4096 / viewport.Scale));
            float h = e.Layout.HeightMode == UiSizing.Fixed ? Math.Max(1, e.Layout.Height) : Math.Clamp(viewport.Height / viewport.Scale, 1, Math.Min(e.Layout.MaxHeight, 4096 / viewport.Scale));
            (w,h) = TextSize(e, content, w, h, viewport.Scale);
            if(PrepareRun(e, content, w, h, viewport.Scale))Runtime.PreparedText(e.Id, this);
        }
        // Final sized wrapping is resolved in a bounded second pass. A later incompatible intrinsic
        // dependency fails explicitly rather than entering an unbounded layout/shaping loop.
        // Borrow only within this synchronous preparation. PreparedText invalidates
        // layout but never mutates its returned array; reacquire after the text pass.
        var boxes = Runtime.Layout(viewport);
        foreach (var box in boxes) {
            var e = Runtime.Element(box.Id);
            if (!_runs.TryGetValue(e.Id, out var run)) continue;
            var size = TextSize(e,run.Text.Text,box.Rect.Width,box.Rect.Height,viewport.Scale);
            if (e.Layout.WidthMode == UiSizing.Fill && run.Width != size.Width ||
                e.Layout.HeightMode == UiSizing.Fill && run.Height != size.Height) {
                PrepareRun(e,run.Text.Text,size.Width,size.Height,viewport.Scale);
                Runtime.PreparedText(e.Id,this);
            }
        }
        InputCaretPixels = null;
        boxes = Runtime.Layout(viewport); var builder = _builder;builder.Reset();
        foreach (var box in boxes) {
            var e = Runtime.Element(box.Id); var fill = Resolve(e.Style.FillToken, e.Style.Fill); var foreground = Resolve(e.Style.ForegroundToken, e.Style.Foreground);
            if (!box.Enabled && e.Kind is UiKind.Button or UiKind.Slider or UiKind.TextInput)
            {
                fill = fill with { A = fill.A * .55f };
                foreground = foreground with { A = foreground.A * .54f };
            }
            if (fill.A > 0) builder.Quad(box, _white, fill, viewport.Scale, e.Style.CornerRadius);
            if (e.Kind == UiKind.Image) {
                if (e.Image == Guid.Empty || !_images.TryGetValue(e.Image, out var image)) throw new ArgumentException("Missing UI image asset.");
                builder.Quad(box, image, UiColor.White, viewport.Scale, e.Style.CornerRadius);
            }
            if (e.Kind == UiKind.Slider) {
                float value = Runtime.Widget(e.Id).Value;
                if (value > 0) builder.Quad(box with { Rect = box.Rect with { Width = box.Rect.Width * value } }, _white, foreground, viewport.Scale, e.Style.CornerRadius);
            }
            bool editing = Runtime.Focus == e.Id && e.Kind == UiKind.TextInput;
            var pad = e.Layout.Padding;
            float width = Math.Max(0,box.Rect.Width-pad.Left-pad.Right);
            float height = Math.Max(0,box.Rect.Height-pad.Top-pad.Bottom);
            float caret = 0, scroll = 0;
            if (_runs.TryGetValue(e.Id, out var text)) {
                if (editing)
                {
                    var widget = Runtime.Widget(e.Id);
                    int end = widget.Caret + widget.Composition.Length;
                    if (end == text.Text.Text.Length) caret = text.Text.Metrics.ContentWidth;
                    else if (end > 0)
                    {
                        using var prefix = _text!.Prepare(_fonts[e.Font], text.Text.Text[..end], e.FontSize,
                            text.Width, text.Height, viewport.Scale, wrap: false);
                        caret = prefix.Metrics.ContentWidth;
                    }
                    scroll = Math.Clamp(caret + 2 - width, 0, Math.Max(0,text.Width - width));
                }
                float w = Math.Min(width, text.Width), h = Math.Min(height, text.Height);
                builder.Quad(Inset(box,pad.Left,pad.Top,w,h), text.Image, foreground, viewport.Scale, 0,
                    new(scroll / text.Width, 0, w / text.Width, h / text.Height));
            }
            if (editing)
            {
                float x = pad.Left + Math.Clamp(caret - scroll,0,Math.Max(0,width-2));
                float h = Math.Min(height,e.FontSize * 1.45f);
                builder.Quad(Inset(box,x,pad.Top,Math.Min(width,1.5f),h),_white,foreground,viewport.Scale);
                InputCaretPixels = Vector2.Transform(new(x,pad.Top + h), box.Transform) * viewport.Scale;
            }
            if (Runtime.Focus == e.Id) {
                // The renderer uses the local transform for position. Rect supplies the extent only.
                float w = box.Rect.Width, h = box.Rect.Height;
                float thickness = Math.Min(2,Math.Min(w,h)/2);
                builder.Quad(Inset(box,0,0,w,thickness),_white,foreground,viewport.Scale);
                builder.Quad(Inset(box,0,h-thickness,w,thickness),_white,foreground,viewport.Scale);
                builder.Quad(Inset(box,0,thickness,thickness,h-2*thickness),_white,foreground,viewport.Scale);
                builder.Quad(Inset(box,w-thickness,thickness,thickness,h-2*thickness),_white,foreground,viewport.Scale);
            }
        }
        if (builder.VertexCount == 0) builder.Quad(new(Guid.NewGuid(), new(0, 0, 1, 1), Matrix3x2.Identity, new(0, 0, 1, 1), 1, true, -1), _white, UiColor.Transparent);
        UiGpuList candidate = builder.Build(); UiGpuList? previous = _list;
        try { previous?.Dispose(); } catch { _retained.Add(candidate); throw; }
        _list = candidate; _preparedViewport = viewport; _preparedRevision = Runtime.PresentationRevision; Preparations++;
        while (_retained.Count != 0) { _retained[0].Dispose(); _retained.RemoveAt(0); }
    }
    private bool PrepareRun(UiElement e, string content, float width, float height, float scale)
    {
        if (_runs.TryGetValue(e.Id, out var old) && old.Text.Text == content && old.Width == width && old.Height == height && old.Scale == scale && old.Size == e.FontSize) return false;
        if (_text is null || !_fonts.TryGetValue(e.Font, out var font)) throw new ArgumentException("Text has no explicit prepared font asset.");
        var text = _text.Prepare(font, content, e.FontSize, width, height, scale,
            wrap: e.Kind != UiKind.TextInput || content.Contains('\n'));
        UiGpuImage image;
        try { image = _renderer.CreateUiImage(text.Metrics.Width, text.Metrics.Height, text.CopyRgba()); }
        catch { text.Dispose(); throw; }
        if (old is not null) { _retained.Add(old.Image); _retained.Add(old.Text); }
        _runs[e.Id] = new(text, image, width, height, scale, e.FontSize);
        return true;
    }
    private UiColor Resolve(Guid token, UiColor fallback) => token == Guid.Empty ? fallback : _colors[token];
    public void Submit(ulong frame, Vector4 clear, bool overlay = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_list is null || _preparedRevision != Runtime.PresentationRevision) throw new InvalidOperationException("Prepare changed UI before rendering.");
        _renderer.SubmitUi(_list, frame, clear, overlay);
    }
    public void Produce(UiRenderTarget target,ulong frame,ulong contentRevision,Vector4 clear)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if(_list is null||_preparedRevision!=Runtime.PresentationRevision)throw new InvalidOperationException("Prepare changed UI before rendering.");
        _renderer.SubmitUiTarget(target,_list,frame,contentRevision,clear);
    }
    public void Dispose()
    {
        if (_disposed) return; _ = Runtime.Stamp;
        _list?.Dispose(); _list = null;
        // Stop at the first failure. All remaining owners stay reachable for explicit retry.
        while (_retained.Count != 0) { _retained[0].Dispose(); _retained.RemoveAt(0); }
        foreach (var id in _runs.Keys.ToArray()) { var r = _runs[id]; r.Image.Dispose(); r.Text.Dispose(); _runs.Remove(id); }
        foreach (var id in _images.Keys.ToArray()) { _images[id].Dispose(); _images.Remove(id); }
        foreach (var id in _fonts.Keys.ToArray()) { _fonts[id].Dispose(); _fonts.Remove(id); }
        _white.Dispose(); _disposed = true;
    }
}

public sealed class UiCanvasRecoveryException(UiCanvas owner, Exception creation, Exception close)
    : AggregateException("UI initialization close failed; retain the owner and retry Dispose before plugin unload.", creation, close)
{ public UiCanvas Owner { get; } = owner; }
