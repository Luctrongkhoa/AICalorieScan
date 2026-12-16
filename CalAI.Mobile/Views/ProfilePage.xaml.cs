using System.Collections.Specialized;
using System.ComponentModel;
using CalAI.Mobile.ViewModels;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace CalAI.Mobile.Views;

public partial class ProfilePage : ContentPage
{
    private ProfileViewModel? viewModel;

    public ProfilePage()
        : this(App.Services?.GetService<ProfileViewModel>() ?? new ProfileViewModel())
    {
    }

    public ProfilePage(ProfileViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        WeeklyChart.Drawable = new WeeklyCalorieChartDrawable(viewModel);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is ProfileViewModel vm && vm.RefreshCommand is IAsyncRelayCommand refreshCommand)
        {
            await refreshCommand.ExecuteAsync(null);
        }
    }

    protected override void OnBindingContextChanged()
    {
        if (viewModel is not null)
        {
            viewModel.WeeklyBars.CollectionChanged -= OnWeeklyBarsChanged;
            foreach (var bar in viewModel.WeeklyBars)
            {
                bar.PropertyChanged -= OnWeeklyBarChanged;
            }
        }

        base.OnBindingContextChanged();

        viewModel = BindingContext as ProfileViewModel;

        if (viewModel is not null)
        {
            WeeklyChart.Drawable = new WeeklyCalorieChartDrawable(viewModel);
            viewModel.WeeklyBars.CollectionChanged += OnWeeklyBarsChanged;
            foreach (var bar in viewModel.WeeklyBars)
            {
                bar.PropertyChanged += OnWeeklyBarChanged;
            }
        }
    }

    private void OnWeeklyBarsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (WeeklyCalorieBarViewModel bar in e.OldItems)
            {
                bar.PropertyChanged -= OnWeeklyBarChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (WeeklyCalorieBarViewModel bar in e.NewItems)
            {
                bar.PropertyChanged += OnWeeklyBarChanged;
            }
        }

        WeeklyChart.Invalidate();
    }

    private void OnWeeklyBarChanged(object? sender, PropertyChangedEventArgs e) =>
        WeeklyChart.Invalidate();

    private sealed class WeeklyCalorieChartDrawable(ProfileViewModel viewModel) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var bars = viewModel.WeeklyBars;
            if (bars.Count == 0)
            {
                return;
            }

            var left = dirtyRect.Left + 4;
            var top = dirtyRect.Top + 8;
            var bottom = dirtyRect.Bottom - 32;
            var chartHeight = bottom - top;
            var slotWidth = dirtyRect.Width / bars.Count;
            var maxValue = Math.Max(1, bars.Max(bar => Math.Max(bar.Calories, bar.GoalCalories)));

            canvas.SaveState();
            canvas.FontSize = 11;

            for (var index = 0; index < bars.Count; index++)
            {
                var bar = bars[index];
                var slotLeft = left + index * slotWidth;
                var barWidth = Math.Min(18, slotWidth * 0.36f);
                var x = slotLeft + (slotWidth - barWidth) / 2f;
                var backgroundRect = new RectF(x, top, barWidth, chartHeight);

                canvas.FillColor = Color.FromArgb("#E6ECF5");
                canvas.FillRoundedRectangle(backgroundRect, 9);

                var caloriesRatio = Math.Clamp(bar.Calories / maxValue, 0, 1);
                var caloriesHeight = chartHeight * caloriesRatio;
                var caloriesRect = new RectF(x, bottom - caloriesHeight, barWidth, caloriesHeight);

                canvas.FillColor = bar.GoalCalories > 0 && bar.Calories > bar.GoalCalories
                    ? Color.FromArgb("#FF5252")
                    : Color.FromArgb("#22C866");
                canvas.FillRoundedRectangle(caloriesRect, 9);

                canvas.FontColor = Color.FromArgb("#A2ACBC");
                canvas.FontSize = 11;
                canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
                canvas.DrawString(
                    bar.DayLabel,
                    slotLeft,
                    bottom + 8,
                    slotWidth,
                    16,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Top);
            }

            canvas.RestoreState();
        }
    }
}
