using System.ComponentModel;
using CalAI.Mobile.ViewModels;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Graphics;

namespace CalAI.Mobile.Views;

public partial class HomePage : ContentPage
{
    private HomeViewModel? viewModel;

    public HomePage()
        : this(App.Services?.GetService<HomeViewModel>() ?? new HomeViewModel())
    {
    }

    public HomePage(HomeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is HomeViewModel vm && vm.RefreshCommand is IAsyncRelayCommand refreshCommand)
        {
            await refreshCommand.ExecuteAsync(null);
        }
    }

    protected override void OnBindingContextChanged()
    {
        if (viewModel is not null)
        {
            viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        base.OnBindingContextChanged();

        viewModel = BindingContext as HomeViewModel;

        if (viewModel is not null)
        {
            viewModel.PropertyChanged += OnViewModelPropertyChanged;
            CalorieRingView.Drawable = new CalorieRingDrawable(viewModel);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(HomeViewModel.CalorieProgress) or nameof(HomeViewModel.TodayCalories))
        {
            CalorieRingView.Invalidate();
        }
    }

    private sealed class CalorieRingDrawable(HomeViewModel viewModel) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var stroke = 11f;
            var inset = stroke / 2f + 2f;
            var rect = new RectF(
                dirtyRect.X + inset,
                dirtyRect.Y + inset,
                dirtyRect.Width - inset * 2,
                dirtyRect.Height - inset * 2);

            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeSize = stroke;
            canvas.StrokeColor = Color.FromArgb("#F0F1F8");
            canvas.DrawArc(rect, 0, 360, true, false);

            var progress = Math.Clamp(viewModel.CalorieProgress, 0, 1);
            if (progress <= 0)
            {
                return;
            }

            canvas.StrokeColor = progress >= 1
                ? Color.FromArgb("#F0A044")
                : Color.FromArgb("#1F1B28");
            canvas.DrawArc(rect, -90, -90 + 360f * progress, true, false);
        }
    }
}
