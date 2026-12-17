using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace ComandasApp.Client.Services
{
    public sealed class OrderRealtimeService : IAsyncDisposable
    {
        private readonly NavigationManager _navigation;
        private readonly ClientAuthService _auth;
        private readonly SemaphoreSlim _startLock = new(1, 1);
        private HubConnection? _hubConnection;

        public OrderRealtimeService(NavigationManager navigation, ClientAuthService auth)
        {
            _navigation = navigation;
            _auth = auth;
        }

        public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;
        public HubConnectionState State => _hubConnection?.State ?? HubConnectionState.Disconnected;

        public event Func<Guid, string, Task>? OrderCreated;
        public event Func<Guid, string, Task>? OrderStatusChanged;
        public event Func<Guid, string, Task>? OrderUpdated;
        public event Func<string, Task>? DailyMenuUpdated;
        public event Action? ConnectionStateChanged;

        public async Task EnsureStartedAsync()
        {
            await _startLock.WaitAsync();
            try
            {
                if (_hubConnection is null)
                {
                    _hubConnection = new HubConnectionBuilder()
                        .WithUrl(_navigation.ToAbsoluteUri("/orderhub"), options =>
                        {
                            options.AccessTokenProvider = () => Task.FromResult(_auth.Token);
                        })
                        .WithAutomaticReconnect()
                        .Build();

                    _hubConnection.On<Guid, string>("OrderCreated", async (orderId, tableNumber) =>
                    {
                        if (OrderCreated is not null)
                            await InvokeHandlersAsync(OrderCreated, h => h(orderId, tableNumber));
                    });

                    _hubConnection.On<Guid, string>("OrderStatusChanged", async (orderId, status) =>
                    {
                        if (OrderStatusChanged is not null)
                            await InvokeHandlersAsync(OrderStatusChanged, h => h(orderId, status));
                    });

                    _hubConnection.On<Guid, string>("OrderUpdated", async (orderId, tableNumber) =>
                    {
                        if (OrderUpdated is not null)
                            await InvokeHandlersAsync(OrderUpdated, h => h(orderId, tableNumber));
                    });

                    _hubConnection.On<string>("DailyMenuUpdated", async date =>
                    {
                        if (DailyMenuUpdated is not null)
                            await InvokeHandlersAsync(DailyMenuUpdated, h => h(date));
                    });

                    _hubConnection.Reconnecting += _ =>
                    {
                        ConnectionStateChanged?.Invoke();
                        return Task.CompletedTask;
                    };

                    _hubConnection.Reconnected += _ =>
                    {
                        ConnectionStateChanged?.Invoke();
                        return Task.CompletedTask;
                    };

                    _hubConnection.Closed += _ =>
                    {
                        ConnectionStateChanged?.Invoke();
                        return Task.CompletedTask;
                    };
                }

                if (_hubConnection.State == HubConnectionState.Disconnected)
                {
                    await _hubConnection.StartAsync();
                    ConnectionStateChanged?.Invoke();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error conectando a SignalR: {ex.Message}");
                ConnectionStateChanged?.Invoke();
            }
            finally
            {
                _startLock.Release();
            }
        }

        private static async Task InvokeHandlersAsync<THandler>(THandler multicast, Func<THandler, Task> invoker)
            where THandler : Delegate
        {
            foreach (var handler in multicast.GetInvocationList().OfType<THandler>())
            {
                try
                {
                    await invoker(handler);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error procesando evento SignalR: {ex.Message}");
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_hubConnection is not null)
            {
                await _hubConnection.DisposeAsync();
                _hubConnection = null;
            }
            _startLock.Dispose();
        }
    }
}
