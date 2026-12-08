using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using Polly;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using NLog;

namespace SchoolPilot.Mailing.SmtpProcessor
{
    public class SmtpConnectionPool : IDisposable
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly ConcurrentBag<SmtpClient> _connections;
        private readonly SemaphoreSlim _semaphore;
        private readonly SmtpOptions _options;
        private readonly IAsyncPolicy _retryPolicy;
        private bool _disposed;
        private readonly Timer _healthCheckTimer;
        private bool _isInitialized;

        public SmtpConnectionPool(IOptions<SmtpOptions> options)
        {
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
            ValidateOptions();

            _connections = new ConcurrentBag<SmtpClient>();
            _semaphore = new SemaphoreSlim(_options.PoolSize, _options.PoolSize);
            _isInitialized = false;

            // Configure retry policy with exponential backoff
            _retryPolicy = Policy
                .Handle<Exception>(ex => ex is System.Net.Sockets.SocketException || ex is MailKit.ServiceNotConnectedException)
                .WaitAndRetryAsync(
                    retryCount: 3, // Reduced retries to avoid long delays
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt) + Random.Shared.NextDouble()),
                    onRetry: (ex, time, attempt, ctx) =>
                        Logger.Warn(ex, $"Retry {attempt} for SMTP connection to {_options.Host}:{_options.Port} after {time.TotalSeconds:F2}s")
                );

            // Setup health check timer, starting after a delay
            _healthCheckTimer = new Timer(CheckConnectionsHealth, null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
        }

        private void ValidateOptions()
        {
            if (string.IsNullOrWhiteSpace(_options.Host))
                throw new ArgumentException("SMTP Host cannot be null or empty.", nameof(_options.Host));
            if (_options.Port <= 0)
                throw new ArgumentException("SMTP Port must be a positive number.", nameof(_options.Port));
            if (_options.PoolSize <= 0)
                throw new ArgumentException("PoolSize must be a positive number.", nameof(_options.PoolSize));
            if (_options.TimeoutMilliseconds <= 0)
                throw new ArgumentException("TimeoutMilliseconds must be a positive number.", nameof(_options.TimeoutMilliseconds));
            if (string.IsNullOrWhiteSpace(_options.Username))
                Logger.Warn("SMTP Username is empty; connection may fail if authentication is required.");
            if (string.IsNullOrWhiteSpace(_options.Password))
                Logger.Warn("SMTP Password is empty; connection may fail if authentication is required.");
        }

        private async Task InitializePoolAsync()
        {
            if (_isInitialized)
                return;

            lock (_connections)
            {
                if (_isInitialized)
                    return;
                _isInitialized = true;
            }

            Logger.Info($"Initializing SMTP connection pool for {_options.Host}:{_options.Port}");
            for (int i = 0; i < _options.PoolSize; i++)
            {
                try
                {
                    var client = await CreateNewConnectionAsync();
                    _connections.Add(client);
                    Logger.Info($"Initialized SMTP connection {i + 1}/{_options.PoolSize} to {_options.Host}:{_options.Port}");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Failed to initialize SMTP connection {i + 1}/{_options.PoolSize} to {_options.Host}:{_options.Port}");
                    // Continue to allow partial pool initialization
                }
            }
        }

        public async Task<SmtpClient> GetConnectionAsync()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(SmtpConnectionPool));

            // Lazily initialize the pool on first connection request
            if (!_isInitialized)
                await InitializePoolAsync();

            await _semaphore.WaitAsync();
            try
            {
                if (_connections.TryTake(out var connection))
                {
                    if (await IsConnectionValidAsync(connection))
                    {
                        Logger.Debug($"Reusing SMTP connection to {_options.Host}:{_options.Port}");
                        return connection;
                    }
                    connection?.Dispose();
                    Logger.Warn($"Discarded invalid SMTP connection to {_options.Host}:{_options.Port}");
                }

                var newConnection = await CreateNewConnectionAsync();
                Logger.Info($"Created new SMTP connection to {_options.Host}:{_options.Port}");
                return newConnection;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Failed to get SMTP connection to {_options.Host}:{_options.Port}");
                _semaphore.Release();
                throw;
            }
        }

        public void ReturnConnection(SmtpClient connection)
        {
            if (_disposed)
            {
                connection?.Dispose();
                return;
            }

            if (connection != null && connection.IsConnected && connection.IsAuthenticated)
            {
                _connections.Add(connection);
                Logger.Debug($"Returned SMTP connection to pool for {_options.Host}:{_options.Port}");
            }
            else
            {
                connection?.Dispose();
                Logger.Warn($"Discarded SMTP connection (not connected/authenticated) for {_options.Host}:{_options.Port}");
                // Defer replacement to health check to avoid synchronous delays
            }
            _semaphore.Release();
        }

        private async Task<SmtpClient> CreateNewConnectionAsync()
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                var client = new SmtpClient { Timeout = _options.TimeoutMilliseconds };
                try
                {
                    Logger.Debug($"Attempting to connect to SMTP server {_options.Host}:{_options.Port}");
                    await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.Auto);
                    if (!string.IsNullOrWhiteSpace(_options.Username) && !string.IsNullOrWhiteSpace(_options.Password))
                    {
                        Logger.Debug($"Authenticating with SMTP server {_options.Host}:{_options.Port}");
                        await client.AuthenticateAsync(_options.Username, _options.Password);
                    }
                    Logger.Info($"Successfully connected and authenticated to SMTP server {_options.Host}:{_options.Port}");
                    return client;
                }
                catch (Exception ex)
                {
                    client?.Dispose();
                    Logger.Error(ex, $"Failed to connect/authenticate to SMTP server {_options.Host}:{_options.Port}");
                    throw;
                }
            });
        }

        private async Task<bool> IsConnectionValidAsync(SmtpClient client)
        {
            if (client == null || !client.IsConnected || !client.IsAuthenticated)
                return false;

            try
            {
                await client.NoOpAsync();
                return true;
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, $"SMTP connection validation failed for {_options.Host}:{_options.Port}");
                return false;
            }
        }

        private void CheckConnectionsHealth(object state)
        {
            if (_disposed)
                return;

            Logger.Debug($"Performing health check on SMTP connections for {_options.Host}:{_options.Port}");
            var newConnections = new ConcurrentBag<SmtpClient>();
            while (_connections.TryTake(out var connection))
            {
                try
                {
                    if (connection != null && Task.Run(() => IsConnectionValidAsync(connection)).GetAwaiter().GetResult())
                    {
                        newConnections.Add(connection);
                    }
                    else
                    {
                        connection?.Dispose();
                        Logger.Warn($"Discarded invalid SMTP connection during health check for {_options.Host}:{_options.Port}");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Error during health check for SMTP connection to {_options.Host}:{_options.Port}");
                    connection?.Dispose();
                }
            }

            // Replenish the pool if needed
            while (newConnections.Count < _options.PoolSize)
            {
                try
                {
                    var newConnection = Task.Run(() => CreateNewConnectionAsync()).GetAwaiter().GetResult();
                    if (newConnection != null)
                        newConnections.Add(newConnection);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Failed to replenish SMTP connection during health check for {_options.Host}:{_options.Port}");
                }
            }

            foreach (var connection in newConnections)
            {
                _connections.Add(connection);
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _healthCheckTimer?.Dispose();

            while (_connections.TryTake(out var connection))
            {
                try
                {
                    if (connection != null)
                    {
                        connection.Disconnect(true);
                        connection.Dispose();
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn(ex, $"Error disposing SMTP connection for {_options.Host}:{_options.Port}");
                }
            }

            _semaphore.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    public class SmtpOptions
    {
        public string Host { get; set; }
        public int Port { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string FromEmail { get; set; }
        public int PoolSize { get; set; } = 2;
        public int TimeoutMilliseconds { get; set; } = 30000;
    }
}