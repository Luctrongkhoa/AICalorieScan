using System.Net.Http.Json;
using CalAI.Mobile.Models;

namespace CalAI.Mobile.Services;

public sealed class ChatApiService(ICalAiApiClient apiClient) : IChatApiService
{
    public async Task<Stream> SendMessageAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/chat/message")
        {
            Content = JsonContent.Create(request)
        };

        var response = await apiClient.HttpClient.SendAsync(
            httpRequest,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var message = await ReadErrorMessageAsync(response, cancellationToken);
            response.Dispose();
            throw new HttpRequestException(message, null, response.StatusCode);
        }

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return new ResponseContentStream(stream, response);
    }

    private static async Task<string> ReadErrorMessageAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(content))
        {
            return content;
        }

        return $"CalAI API returned {(int)response.StatusCode} ({response.ReasonPhrase}).";
    }

    private sealed class ResponseContentStream(Stream innerStream, HttpResponseMessage response) : Stream
    {
        public override bool CanRead => innerStream.CanRead;

        public override bool CanSeek => innerStream.CanSeek;

        public override bool CanWrite => innerStream.CanWrite;

        public override long Length => innerStream.Length;

        public override long Position
        {
            get => innerStream.Position;
            set => innerStream.Position = value;
        }

        public override void Flush() => innerStream.Flush();

        public override int Read(byte[] buffer, int offset, int count) =>
            innerStream.Read(buffer, offset, count);

        public override long Seek(long offset, SeekOrigin origin) =>
            innerStream.Seek(offset, origin);

        public override void SetLength(long value) =>
            innerStream.SetLength(value);

        public override void Write(byte[] buffer, int offset, int count) =>
            innerStream.Write(buffer, offset, count);

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default) =>
            innerStream.ReadAsync(buffer, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                innerStream.Dispose();
                response.Dispose();
            }

            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            await innerStream.DisposeAsync();
            response.Dispose();
            await base.DisposeAsync();
        }
    }
}
