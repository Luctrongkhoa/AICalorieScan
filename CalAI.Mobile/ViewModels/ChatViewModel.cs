using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CalAI.Core.DTOs;
using CalAI.Mobile.Models;
using CalAI.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CalAI.Mobile.ViewModels;

public partial class ChatViewModel : ObservableObject
{
    private readonly IChatApiService? chatApiService;
    private readonly JsonSerializerOptions jsonOptions = new(JsonSerializerDefaults.Web);
    private CancellationTokenSource? streamCancellationTokenSource;
    private CancellationTokenSource? thinkingAnimationTokenSource;

    public ChatViewModel()
    {
    }

    public ChatViewModel(IChatApiService chatApiService)
    {
        this.chatApiService = chatApiService;
    }

    public ObservableCollection<ChatMessageViewModel> Messages { get; } = [];

    public bool HasNoMessages => Messages.Count == 0;

    public IReadOnlyList<string> Suggestions { get; } =
    [
        "Trưa nay tôi nên ăn gì?",
        "Tôi cần bao nhiêu calo mỗi ngày?",
        "Đánh giá chế độ ăn hôm nay của tôi"
    ];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    private string inputText = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    private bool isThinking;

    [ObservableProperty]
    private string thinkingText = "CalAI đang suy nghĩ.";

    [ObservableProperty]
    private bool areSuggestionsVisible = true;

    private bool CanSend() =>
        !IsThinking && !string.IsNullOrWhiteSpace(InputText);

    [RelayCommand(CanExecute = nameof(CanSend))]
    private async Task SendAsync()
    {
        var message = InputText.Trim();
        InputText = string.Empty;

        await SendMessageAsync(message);
    }

    [RelayCommand]
    private void SendSuggestion(string suggestion)
    {
        if (IsThinking || string.IsNullOrWhiteSpace(suggestion))
        {
            return;
        }

        InputText = suggestion;
    }

    [RelayCommand]
    private void ClearChat()
    {
        CancelStreaming();
        Messages.Clear();
        OnPropertyChanged(nameof(HasNoMessages));
        AreSuggestionsVisible = true;
        ThinkingText = "CalAI đang suy nghĩ.";
    }

    public void CancelStreaming()
    {
        streamCancellationTokenSource?.Cancel();
        streamCancellationTokenSource?.Dispose();
        streamCancellationTokenSource = null;

        StopThinkingAnimation();
        IsThinking = false;
    }

    private async Task SendMessageAsync(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || IsThinking)
        {
            return;
        }

        if (chatApiService is null)
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Messages.Add(new ChatMessageViewModel(
                    ChatRole.Assistant,
                    "Dịch vụ chat chưa sẵn sàng. Vui lòng khởi động lại ứng dụng rồi thử lại.",
                    DateTime.Now));
                OnPropertyChanged(nameof(HasNoMessages));
            });
            return;
        }

        var userMessage = new ChatMessageViewModel(ChatRole.User, content, DateTime.Now);
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            Messages.Add(userMessage);
            OnPropertyChanged(nameof(HasNoMessages));
            AreSuggestionsVisible = false;
        });

        var request = new ChatRequest(
            Messages
                .Where(message => !string.IsNullOrWhiteSpace(message.Content))
                .Select(message => new ChatMessage(message.Role, message.Content, message.Timestamp.ToUniversalTime()))
                .ToList(),
            UserProfileContext: null);

        var assistantMessage = new ChatMessageViewModel(ChatRole.Assistant, string.Empty, DateTime.Now);
        await MainThread.InvokeOnMainThreadAsync(() => Messages.Add(assistantMessage));

        streamCancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = streamCancellationTokenSource.Token;

        await MainThread.InvokeOnMainThreadAsync(() => IsThinking = true);
        StartThinkingAnimation(cancellationToken);

        try
        {
            await using var stream = await chatApiService.SendMessageAsync(request, cancellationToken);
            using var reader = new StreamReader(stream);
            var pendingContent = new StringBuilder();
            var lastFlushAt = DateTime.UtcNow;

            while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken);

                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: ", StringComparison.Ordinal))
                {
                    continue;
                }

                var payload = line["data: ".Length..];

                if (payload.Equals("[DONE]", StringComparison.Ordinal))
                {
                    break;
                }

                var token = ParseSseToken(payload);

                if (string.IsNullOrEmpty(token))
                {
                    continue;
                }

                pendingContent.Append(token);
                if ((DateTime.UtcNow - lastFlushAt).TotalMilliseconds >= 90)
                {
                    await FlushPendingContentAsync(assistantMessage, pendingContent, cancellationToken);
                    lastFlushAt = DateTime.UtcNow;
                }
            }

            await FlushPendingContentAsync(assistantMessage, pendingContent, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (string.IsNullOrWhiteSpace(assistantMessage.Content))
            {
                await MainThread.InvokeOnMainThreadAsync(() => Messages.Remove(assistantMessage));
            }
            else
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    assistantMessage.Content += "\n\n[Phản hồi đã bị dừng trước khi hoàn tất.]";
                });
            }
        }
        catch (Exception exception)
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                assistantMessage.Content = string.IsNullOrWhiteSpace(assistantMessage.Content)
                    ? $"CalAI Coach chưa kết nối được với API. Chi tiết: {exception.Message}"
                    : $"{assistantMessage.Content}\n\n[Kết nối bị gián đoạn: {exception.Message}]";
            });
        }
        finally
        {
            StopThinkingAnimation();
            await MainThread.InvokeOnMainThreadAsync(() => IsThinking = false);
            streamCancellationTokenSource?.Dispose();
            streamCancellationTokenSource = null;
        }
    }

    private static async Task FlushPendingContentAsync(
        ChatMessageViewModel assistantMessage,
        StringBuilder pendingContent,
        CancellationToken cancellationToken)
    {
        if (pendingContent.Length == 0)
        {
            return;
        }

        var content = pendingContent.ToString();
        pendingContent.Clear();
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                assistantMessage.Content += content;
            }
        });
    }

    private string? ParseSseToken(string payload)
    {
        try
        {
            return JsonSerializer.Deserialize<string>(payload, jsonOptions);
        }
        catch (JsonException)
        {
            return payload;
        }
    }

    private void StartThinkingAnimation(CancellationToken streamCancellationToken)
    {
        StopThinkingAnimation();
        thinkingAnimationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(streamCancellationToken);
        var cancellationToken = thinkingAnimationTokenSource.Token;

        _ = Task.Run(async () =>
        {
            var frames = new[]
            {
                "CalAI đang suy nghĩ.",
                "CalAI đang suy nghĩ..",
                "CalAI đang suy nghĩ..."
            };

            var index = 0;

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    var frame = frames[index % frames.Length];
                    await MainThread.InvokeOnMainThreadAsync(() => ThinkingText = frame);
                    index++;
                    await Task.Delay(420, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }, cancellationToken);
    }

    private void StopThinkingAnimation()
    {
        thinkingAnimationTokenSource?.Cancel();
        thinkingAnimationTokenSource?.Dispose();
        thinkingAnimationTokenSource = null;
    }
}

public partial class ChatMessageViewModel : ObservableObject
{
    public ChatMessageViewModel(ChatRole role, string content, DateTime timestamp)
    {
        Role = role;
        Timestamp = timestamp;
        IsUser = role == ChatRole.User;
        this.content = content ?? string.Empty;
    }

    public ChatRole Role { get; }

    public DateTime Timestamp { get; }

    public bool IsUser { get; }

    public string TimestampText => Timestamp.ToLocalTime().ToString("h:mm tt", CultureInfo.CurrentCulture);

    [ObservableProperty]
    private string content = string.Empty;
}
