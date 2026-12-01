using BetterLyrics.WinUI3.Extensions;
using BetterLyrics.WinUI3.Shaders;
using ComputeSharp.D2D1.WinUI;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI;
using System;
using System.Numerics;
using Windows.Foundation;
using Windows.UI;

namespace BetterLyrics.WinUI3.Renderer;

public partial class FluidBackgroundRenderer : EffectRendererBase, IDisposable
{
    private readonly float _rnd1 = 0;
    private readonly float _rnd2 = 0;
    private readonly float _rnd3 = 0;

    private float3 _c1 = float3.Zero, _c2 = float3.Zero, _c3 = float3.Zero, _c4 = float3.Zero;

    // Smooth background gradients need fewer pixels than glyphs and HDR highlights.
    private const double MaxShaderPixels = 480_000;
    private CanvasRenderTarget? _cachedRenderTarget;
    private FluidBackgroundEffect _cachedConstants;
    private PixelShaderEffect<FluidBackgroundEffect>? _fluidEffect;
    private float _timeAccumulator;

    public bool IsEnabled { get; set; } = false;
    public double Opacity { get; set; } = 1.0;
    public bool EnableLightWave { get; set; } = true;
    public bool UseHSVBlending { get; set; } = false;
    public bool EnableDithering { get; set; } = true;
    public bool IsStatic { get; set; } = false;
    public float Speed { get; set; } = 1.0f;

    public void Dispose()
    {
        _fluidEffect?.Dispose();
        _fluidEffect = null;

        _cachedRenderTarget?.Dispose();
        _cachedRenderTarget = null;
    }

    public void LoadResources()
    {
        Dispose();
        _fluidEffect = new PixelShaderEffect<FluidBackgroundEffect>();
    }

    public void Update(TimeSpan deltaTime, Color c1, Color c2, Color c3, Color c4,
        float bassEnergy, int breathingIntensity)
    {
        if (_fluidEffect == null || !IsEnabled) return;

        var v1 = c1.ToVector3RGB();
        var v2 = c2.ToVector3RGB();
        var v3 = c3.ToVector3RGB();
        var v4 = c4.ToVector3RGB();

        _c1 = new float3(v1.X, v1.Y, v1.Z);
        _c2 = new float3(v2.X, v2.Y, v2.Z);
        _c3 = new float3(v3.X, v3.Y, v3.Z);
        _c4 = new float3(v4.X, v4.Y, v4.Z);

        UpdateBreathing(bassEnergy, breathingIntensity);

        if (!IsStatic) _timeAccumulator += (float)deltaTime.TotalSeconds * Speed;
    }

    public void Draw(ICanvasAnimatedControl control, CanvasDrawingSession ds, bool isBreathingEffectEnabled)
    {
        if (_fluidEffect == null || !IsEnabled || Opacity <= 0) return;

        var size = control.Size;
        var width = control.ConvertDipsToPixels((float)size.Width, CanvasDpiRounding.Round);
        var height = control.ConvertDipsToPixels((float)size.Height, CanvasDpiRounding.Round);
        if (width <= 0 || height <= 0) return;

        var scale = Math.Min(1, Math.Sqrt(MaxShaderPixels / ((double)width * height)));
        var center = new Vector2((float)size.Width / 2, (float)size.Height / 2);
        ApplyBreathingTransform(ds, center, isBreathingEffectEnabled);

        if (IsStatic || scale < 1)
        {
            var textureWidth = Math.Max(1, (int)(width * scale));
            var textureHeight = Math.Max(1, (int)(height * scale));
            var constants = GetShaderConstants(textureWidth, textureHeight);
            var resize = _cachedRenderTarget == null ||
                _cachedRenderTarget.SizeInPixels.Width != textureWidth ||
                _cachedRenderTarget.SizeInPixels.Height != textureHeight;
            if (resize)
            {
                _cachedRenderTarget?.Dispose();
                _cachedRenderTarget = new CanvasRenderTarget(control, textureWidth, textureHeight, 96);
            }

            if (resize || !_cachedConstants.Equals(constants))
            {
                _fluidEffect.ConstantBuffer = constants;
                using var cache = _cachedRenderTarget!.CreateDrawingSession();
                cache.Blend = CanvasBlend.Copy;
                cache.DrawImage(_fluidEffect);
                _cachedConstants = constants;
            }

            ds.DrawImage(_cachedRenderTarget!, new Rect(0, 0, size.Width, size.Height),
                new Rect(0, 0, textureWidth, textureHeight), (float)Opacity, CanvasImageInterpolation.Linear);
        }
        else
        {
            _cachedRenderTarget?.Dispose();
            _cachedRenderTarget = null;
            _fluidEffect.ConstantBuffer = GetShaderConstants(width, height);

            if (Opacity >= 1.0)
                ds.DrawImage(_fluidEffect);
            else
            {
                using var opacityEffect = new OpacityEffect { Source = _fluidEffect, Opacity = (float)Opacity };
                ds.DrawImage(opacityEffect);
            }
        }

        ResetTransform(ds, isBreathingEffectEnabled);
    }

    private FluidBackgroundEffect GetShaderConstants(float width, float height) =>
        new(
            new float2(width, height),
            _timeAccumulator,
            _c1, _c2, _c3, _c4,
            _rnd1, _rnd2, _rnd3,
            UseHSVBlending,
            EnableLightWave,
            EnableDithering
        );
}