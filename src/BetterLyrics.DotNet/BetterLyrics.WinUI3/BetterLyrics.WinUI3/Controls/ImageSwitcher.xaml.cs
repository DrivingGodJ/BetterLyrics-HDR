using BetterLyrics.Core.Constants;
using BetterLyrics.Core.Enums;
using BetterLyrics.Core.Helpers;
using BetterLyrics.WinUI3.Extensions;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Numerics;
using System.Threading.Tasks;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace BetterLyrics.WinUI3.Controls;

public sealed partial class ImageSwitcher : UserControl
{
    public static readonly DependencyProperty CornerRadiusAmountProperty =
        DependencyProperty.Register(nameof(CornerRadiusAmount), typeof(int), typeof(ImageSwitcher),
            new PropertyMetadata(0));

    public static readonly DependencyProperty ShadowAmountProperty =
        DependencyProperty.Register(nameof(ShadowAmount), typeof(int), typeof(ImageSwitcher), new PropertyMetadata(0));

    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(nameof(Source), typeof(ImageSource), typeof(ImageSwitcher),
            new PropertyMetadata(null, OnDependencyPropertyChanged));

    public static readonly DependencyProperty StretchProperty =
        DependencyProperty.Register(nameof(Stretch), typeof(Stretch), typeof(ImageSwitcher),
            new PropertyMetadata(Stretch.Uniform));

    public static readonly DependencyProperty SwitchTypeProperty =
        DependencyProperty.Register(nameof(SwitchType), typeof(ImageSwitchType), typeof(ImageSwitcher),
            new PropertyMetadata(ImageSwitchType.Crossfade));

    private byte[]? _coverBytes;
    private byte[]? _displayedCoverBytes;
    private int _decodeHeight;
    private int _coverRequest;
    private bool _updatingCoverSize;
    private bool _usesCoverBytes;
    private XamlRoot? _observedRoot;

    public byte[]? CoverBytes
    {
        get => _coverBytes;
        set
        {
            if (_usesCoverBytes && ReferenceEquals(_coverBytes, value)) return;
            _usesCoverBytes = true;
            _coverBytes = value;
            _decodeHeight = -1;
            RefreshCover();
        }
    }

    public void RefreshCover()
    {
        if (!_usesCoverBytes || !IsLoaded || _observedRoot == null) return;
        _ = LoadCoverAsync();
    }

    private async Task LoadCoverAsync()
    {
        var bytes = _coverBytes;
        if (bytes is not { Length: > 0 })
        {
            ++_coverRequest;
            _displayedCoverBytes = null;
            if (Source is not BitmapImage { UriSource: not null })
                Source = BitmapImageExtensions.AlbumArtPlaceholder();
            return;
        }

        // Measure the slot independently of the bitmap being decoded. A slot whose
        // children are centered can have zero desired height until the first image loads.
        var height = double.IsNaN(Height) ? ActualHeight : Height;
        var size = AlbumArtImageHelper.GetSize(bytes);
        var decodeHeight = AlbumArtImageHelper.GetDecodeHeight(size.Height,
            height > 0 ? height : 256, _observedRoot!.RasterizationScale);
        if (decodeHeight == _decodeHeight && _decodeHeight >= 0) return;
        _decodeHeight = decodeHeight;
        var request = ++_coverRequest;
        var newImage = await BitmapImageExtensions.DecodeCoverAsync(bytes, decodeHeight);
        if (request != _coverRequest || !IsLoaded) return;

        _updatingCoverSize = ReferenceEquals(_displayedCoverBytes, bytes) && Source != null;
        _displayedCoverBytes = bytes;
        try
        {
            Source = newImage;
        }
        finally
        {
            _updatingCoverSize = false;
        }
    }

    private void RootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => RefreshCover();

    public ImageSwitcher()
    {
        InitializeComponent();
        SizeChanged += (_, _) => RefreshCover();
        Loaded += (_, _) =>
        {
            if (_observedRoot != null) _observedRoot.Changed -= RootChanged;
            _observedRoot = XamlRoot;
            if (_observedRoot != null) _observedRoot.Changed += RootChanged;
            if (Source == null || _coverBytes != null) RefreshCover();
        };
        Unloaded += (_, _) =>
        {
            ++_coverRequest;
            _decodeHeight = -1;
            if (_observedRoot != null) _observedRoot.Changed -= RootChanged;
            _observedRoot = null;
        };
    }

    public int CornerRadiusAmount
    {
        get => (int)GetValue(CornerRadiusAmountProperty);
        set => SetValue(CornerRadiusAmountProperty, value);
    }

    public int ShadowAmount
    {
        get => (int)GetValue(ShadowAmountProperty);
        set => SetValue(ShadowAmountProperty, value);
    }

    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public ImageSwitchType SwitchType
    {
        get => (ImageSwitchType)GetValue(SwitchTypeProperty);
        set => SetValue(SwitchTypeProperty, value);
    }

    private void UpdateSource()
    {
        if (_updatingCoverSize)
        {
            AlbumArtImage.Source = Source;
            return;
        }

        switch (SwitchType)
        {
            case ImageSwitchType.Crossfade:
                UpdateSourceCrossfade();
                break;
            case ImageSwitchType.Slide:
                UpdateSourceSlide();
                break;
        }
    }

    private void UpdateSourceCrossfade()
    {
        LastAlbumArtImage.Source = AlbumArtImage.Source;
        LastAlbumArtImage.TranslationTransition = null;
        LastAlbumArtImage.OpacityTransition = null;
        LastAlbumArtImage.Translation = new Vector3();
        LastAlbumArtImage.Opacity = 1;
        LastAlbumArtImage.OpacityTransition = new ScalarTransition { Duration = Time.AnimationDuration };

        AlbumArtImage.TranslationTransition = null;
        AlbumArtImage.OpacityTransition = null;
        AlbumArtImage.Translation = new Vector3();
        AlbumArtImage.Opacity = 0;
        AlbumArtImage.OpacityTransition = new ScalarTransition { Duration = Time.AnimationDuration };
        AlbumArtImage.Source = Source;

        LastAlbumArtImage.Opacity = 0;
        AlbumArtImage.Opacity = 1;
    }

    private void UpdateSourceSlide()
    {
        LastAlbumArtImage.Source = AlbumArtImage.Source;
        LastAlbumArtImage.TranslationTransition = null;
        LastAlbumArtImage.OpacityTransition = null;
        LastAlbumArtImage.Translation = new Vector3();
        LastAlbumArtImage.Opacity = 1;
        LastAlbumArtImage.TranslationTransition = new Vector3Transition { Duration = Time.AnimationDuration };
        LastAlbumArtImage.OpacityTransition = new ScalarTransition { Duration = Time.AnimationDuration };

        AlbumArtImage.TranslationTransition = null;
        AlbumArtImage.OpacityTransition = null;
        AlbumArtImage.Translation = new Vector3(-(float)ActualWidth, 0, 0);
        AlbumArtImage.Opacity = 0;
        AlbumArtImage.TranslationTransition = new Vector3Transition { Duration = Time.AnimationDuration };
        AlbumArtImage.OpacityTransition = new ScalarTransition { Duration = Time.AnimationDuration };
        AlbumArtImage.Source = Source;

        LastAlbumArtImage.Opacity = 0;
        AlbumArtImage.Opacity = 1;
        LastAlbumArtImage.Translation = new Vector3(-(float)ActualWidth, 0, 0);
        AlbumArtImage.Translation = new Vector3();
    }

    private static void OnDependencyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ImageSwitcher imageSwitcher)
        {
            if (e.Property == SourceProperty)
            {
                imageSwitcher.UpdateSource();
            }
        }
    }
}