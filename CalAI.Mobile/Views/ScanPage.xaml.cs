using System.ComponentModel;
using CalAI.Mobile.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CalAI.Mobile.Views;

public partial class ScanPage : ContentPage
{
    private readonly ScanViewModel viewModel;
    private bool isPulseAnimationRunning;
    private bool isGlowAnimationRunning;

    public ScanPage()
        : this(App.Services?.GetService<ScanViewModel>() ?? new ScanViewModel())
    {
    }

    public ScanPage(ScanViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UpdateResultLayout(viewModel.HasScanResult);
    }

    protected override void OnDisappearing()
    {
        isPulseAnimationRunning = false;
        isGlowAnimationRunning = false;
        base.OnDisappearing();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (e.PropertyName == nameof(ScanViewModel.IsAnalyzing))
            {
                if (viewModel.IsAnalyzing)
                {
                    StartPulseAnimation();
                    StartImageGlowAnimation();
                }
                else
                {
                    isPulseAnimationRunning = false;
                    isGlowAnimationRunning = false;
                    await ImageGlowBorder.FadeTo(1, 120);
                    ImageGlowBorder.StrokeThickness = 2;
                }
            }

            if (e.PropertyName == nameof(ScanViewModel.HasScanResult)
                || e.PropertyName == nameof(ScanViewModel.ScanResult))
            {
                UpdateResultLayout(viewModel.HasScanResult);
            }
        });
    }

    private void UpdateResultLayout(bool show)
    {
        ResultCard.CancelAnimations();
        ResultCard.TranslationY = 0;
        ResultCard.Opacity = 1;
        UpdatePreviewSpan(show);

        if (show)
        {
            ResultCard.IsVisible = true;
            return;
        }

        ResultCard.IsVisible = false;
    }

    private void UpdatePreviewSpan(bool hasScanResult)
    {
        Grid.SetRowSpan(PreviewArea, hasScanResult ? 1 : 2);
    }

    private void StartPulseAnimation()
    {
        if (isPulseAnimationRunning)
        {
            return;
        }

        isPulseAnimationRunning = true;
        _ = RunPulseAnimationAsync();
    }

    private async Task RunPulseAnimationAsync()
    {
        while (isPulseAnimationRunning)
        {
            PulseRing.Scale = 0.82;
            PulseRing.Opacity = 1;
            await Task.WhenAll(
                PulseRing.ScaleTo(1.42, 920, Easing.CubicOut),
                PulseRing.FadeTo(0.18, 920, Easing.CubicOut));
        }

        PulseRing.Scale = 1;
        PulseRing.Opacity = 1;
    }

    private void StartImageGlowAnimation()
    {
        if (isGlowAnimationRunning || !viewModel.HasCapturedImage)
        {
            return;
        }

        isGlowAnimationRunning = true;
        _ = RunImageGlowAnimationAsync();
    }

    private async Task RunImageGlowAnimationAsync()
    {
        while (isGlowAnimationRunning)
        {
            ImageGlowBorder.StrokeThickness = 4;
            await ImageGlowBorder.FadeTo(0.72, 520, Easing.SinInOut);
            ImageGlowBorder.StrokeThickness = 2;
            await ImageGlowBorder.FadeTo(1, 520, Easing.SinInOut);
        }
    }

    private async void OnGalleryClicked(object sender, EventArgs e)
    {
        await viewModel.PickFromGalleryAsync();
    }
}
