using System.Collections.Specialized;
using System.ComponentModel;
using CalAI.Mobile.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CalAI.Mobile.Views;

public partial class ChatPage : ContentPage
{
    private ChatViewModel? viewModel;
    private bool isScrollQueued;

    public ChatPage()
        : this(App.Services?.GetService<ChatViewModel>() ?? new ChatViewModel())
    {
    }

    public ChatPage(ChatViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnBindingContextChanged()
    {
        if (viewModel is not null)
        {
            viewModel.Messages.CollectionChanged -= OnMessagesCollectionChanged;
            foreach (var message in viewModel.Messages)
            {
                message.PropertyChanged -= OnMessagePropertyChanged;
            }
        }

        base.OnBindingContextChanged();

        viewModel = BindingContext as ChatViewModel;

        if (viewModel is not null)
        {
            viewModel.Messages.CollectionChanged += OnMessagesCollectionChanged;
            foreach (var message in viewModel.Messages)
            {
                message.PropertyChanged += OnMessagePropertyChanged;
            }
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        viewModel?.CancelStreaming();
    }

    private void OnMessagesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (ChatMessageViewModel message in e.OldItems)
            {
                message.PropertyChanged -= OnMessagePropertyChanged;
            }
        }

        if (e.NewItems is not null)
        {
            foreach (ChatMessageViewModel message in e.NewItems)
            {
                message.PropertyChanged += OnMessagePropertyChanged;
            }
        }

        ScrollToLastMessage();
    }

    private void OnMessagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ChatMessageViewModel.Content))
        {
            ScrollToLastMessage(throttle: true);
        }
    }

    private void ScrollToLastMessage(bool throttle = false)
    {
        if (viewModel is null || isScrollQueued)
        {
            return;
        }

        isScrollQueued = true;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                if (throttle)
                {
                    await Task.Delay(120);
                }

                if (viewModel is null || viewModel.Messages.Count == 0 || MessagesScrollView.Handler is null)
                {
                    return;
                }

                await MessagesScrollView.ScrollToAsync(
                    0,
                    Math.Max(0, MessagesScrollView.ContentSize.Height),
                    false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Chat auto-scroll skipped: {ex}");
            }
            finally
            {
                isScrollQueued = false;
            }
        });
    }
}
