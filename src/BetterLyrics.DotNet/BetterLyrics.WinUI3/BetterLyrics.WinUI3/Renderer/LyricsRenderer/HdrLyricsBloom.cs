using BetterLyrics.WinUI3.Models.Lyrics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using System;
using System.Collections.Generic;
using System.Numerics;
using Windows.Foundation;
using Windows.UI;

namespace BetterLyrics.WinUI3.Renderer.LyricsRenderer;

/// <summary>
/// A single pair of scratch surfaces per window. Only already-sung parts of glowing
/// glyphs contribute to the mask. Never sample the cover or the final HDR frame.
/// </summary>
internal sealed class HdrLyricsBloom : IDisposable
{
    private readonly List<(Rect Source, Rect Destination, float Strength)> _parts = [];
    private CanvasRenderTarget? _mask;
    private CanvasRenderTarget? _soft;
    private GaussianBlurEffect? _blur;
    private ColorMatrixEffect? _tint;
    private Color _color;
    private float _gain;
    private Rect _bounds;

    public void BeginRegion() => _parts.Clear();

    public void Add(Rect source, Rect destination, float strength)
    {
        if (source.Width <= 0 || source.Height <= 0 || destination.Width <= 0 || destination.Height <= 0 ||
            !(strength > 0)) return;

        if (_parts.Count == 0) _bounds = destination;
        else _bounds.Union(destination);
        _parts.Add((source, destination, strength));
    }

    public void Draw(CanvasDrawingSession output, CanvasCommandList glyphs, float gain, Color color, float radius)
    {
        if (_parts.Count == 0 || color.A == 0 || (color.R | color.G | color.B) == 0) return;

        // Blur at half the actual HDR render DPI, including Lite's adaptive resolution.
        // Bound the allocation for very long, horizontally scrolling lines.
        var padding = Math.Ceiling(radius * 3);
        var width = Math.Ceiling(_bounds.Width + 2 * padding);
        var height = Math.Ceiling(_bounds.Height + 2 * padding);
        if (!double.IsFinite(width) || !double.IsFinite(height)) return;
        var scale = output.Dpi / 192d;
        while (scale * Math.Max(width, height) > 2048 || scale * scale * width * height > 262144)
        {
            scale *= 0.5;
            if (scale < 0.0625) return;
        }
        var dpi = (float)(96 * scale);
        EnsureTargets(output.Device, dpi, width, height, gain, color);

        var left = _bounds.X - padding;
        var top = _bounds.Y - padding;
        using (var mask = _mask!.CreateDrawingSession())
        {
            mask.Clear(Microsoft.UI.Colors.Transparent);
            mask.Transform = Matrix3x2.CreateTranslation((float)-left, (float)-top);
            foreach (var part in _parts)
                mask.DrawImage(glyphs, part.Destination, part.Source, part.Strength);
        }

        _blur!.BlurAmount = radius;
        using (var soft = _soft!.CreateDrawingSession())
        {
            soft.Clear(Microsoft.UI.Colors.Transparent);
            soft.DrawImage(_blur);
        }

        // Tint after blurring. Only the alpha mask passes through the low resolution buffers.
        output.DrawImage(_tint, new Rect(left, top, width, height), new Rect(0, 0, width, height),
            0.26f * color.A / 255f);
    }

    private void EnsureTargets(CanvasDevice device, float dpi, double width, double height, float gain, Color color)
    {
        if (_mask == null || !ReferenceEquals(device, _mask.Device) || Math.Abs(_mask.Dpi - dpi) > 0.01f ||
            _mask.Size.Width < width || _mask.Size.Height < height)
        {
            Dispose();
            // Round upwards in blocks so advancing by one character normally reuses the targets.
            var w = (float)(Math.Ceiling(width * dpi / 96 / 128) * 128 * 96 / dpi);
            var h = (float)(Math.Ceiling(height * dpi / 96 / 64) * 64 * 96 / dpi);
            _mask = new CanvasRenderTarget(device, w, h, dpi);
            _soft = new CanvasRenderTarget(device, w, h, dpi);
            _blur = new GaussianBlurEffect
            {
                Source = _mask, BorderMode = EffectBorderMode.Soft, Optimization = EffectOptimization.Speed
            };
        }

        if (_tint == null || _gain != gain || !_color.Equals(color))
        {
            _tint?.Dispose();
            _tint = RenderLyricsChar.CreateHdrTintEffect(_soft!, gain, color);
            _color = color;
            _gain = gain;
        }
    }

    public void Dispose()
    {
        _tint?.Dispose();
        _tint = null;
        _blur?.Dispose();
        _blur = null;
        _mask?.Dispose();
        _mask = null;
        _soft?.Dispose();
        _soft = null;
    }
}
