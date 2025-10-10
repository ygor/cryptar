namespace Cryptar.Backend.Tests.Helpers;

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Mock WebSocket server for testing WebSocket clients without live exchange connections.
/// Simulates exchange WebSocket behavior for contract testing.
/// </summary>
public class MockWebSocketServer : IDisposable
{
    private readonly HttpListener _httpListener;
    private readonly Queue<string> _messagesToSend = new();
    private readonly List<string> _receivedMessages = new();
    private readonly CancellationTokenSource _cts = new();
    private Task? _serverTask;
    private WebSocket? _currentWebSocket;
    private readonly object _lock = new();

    public string Url { get; }
    public bool IsRunning { get; private set; }
    public IReadOnlyList<string> ReceivedMessages => _receivedMessages.AsReadOnly();

    public MockWebSocketServer(int port = 0)
    {
        // Use random port if not specified
        if (port == 0)
        {
            port = GetAvailablePort();
        }

        Url = $"ws://localhost:{port}/";
        _httpListener = new HttpListener();
        _httpListener.Prefixes.Add($"http://localhost:{port}/");
    }

    public void Start()
    {
        _httpListener.Start();
        IsRunning = true;
        _serverTask = Task.Run(AcceptClientsAsync);
    }

    public void QueueMessage(string message)
    {
        lock (_lock)
        {
            _messagesToSend.Enqueue(message);
        }
    }

    public void Stop()
    {
        IsRunning = false;
        _cts.Cancel();
        _httpListener.Stop();
        _currentWebSocket?.Dispose();
    }

    private async Task AcceptClientsAsync()
    {
        while (IsRunning && !_cts.Token.IsCancellationRequested)
        {
            try
            {
                var context = await _httpListener.GetContextAsync();

                if (context.Request.IsWebSocketRequest)
                {
                    var wsContext = await context.AcceptWebSocketAsync(null);
                    _currentWebSocket = wsContext.WebSocket;

                    _ = Task.Run(() => HandleWebSocketAsync(wsContext.WebSocket, _cts.Token));
                }
                else
                {
                    context.Response.StatusCode = 400;
                    context.Response.Close();
                }
            }
            catch (HttpListenerException) when (!IsRunning)
            {
                // Expected when stopping
                break;
            }
            catch (Exception)
            {
                // Continue accepting connections
            }
        }
    }

    private async Task HandleWebSocketAsync(WebSocket webSocket, CancellationToken cancellationToken)
    {
        var buffer = new byte[1024 * 4];

        try
        {
            // Send queued messages
            var sendTask = Task.Run(async () =>
            {
                while (webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
                {
                    string? messageToSend = null;
                    lock (_lock)
                    {
                        if (_messagesToSend.Count > 0)
                        {
                            messageToSend = _messagesToSend.Dequeue();
                        }
                    }

                    if (messageToSend != null)
                    {
                        var bytes = Encoding.UTF8.GetBytes(messageToSend);
                        await webSocket.SendAsync(
                            new ArraySegment<byte>(bytes),
                            WebSocketMessageType.Text,
                            true,
                            cancellationToken);
                    }

                    await Task.Delay(10, cancellationToken); // Small delay to avoid busy loop
                }
            }, cancellationToken);

            // Receive messages
            while (webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    lock (_lock)
                    {
                        _receivedMessages.Add(message);
                    }
                }
            }

            await sendTask;
        }
        catch (OperationCanceledException)
        {
            // Expected when cancelling
        }
        catch (WebSocketException)
        {
            // Connection closed
        }
    }

    private static int GetAvailablePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    public void Dispose()
    {
        Stop();
        _httpListener.Close();
        _cts.Dispose();
        _currentWebSocket?.Dispose();
        GC.SuppressFinalize(this);
    }
}

