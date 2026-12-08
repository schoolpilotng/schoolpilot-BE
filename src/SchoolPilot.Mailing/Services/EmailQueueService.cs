

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NLog;
using SchoolPilot.Mailing.Interfaces;
using SchoolPilot.Mailing.Models;
using StackExchange.Redis.Extensions.Core.Abstractions;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace SchoolPilot.Mailing.Services
{
    public class EmailQueueService : IEmailQueueService, IHostedService
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly IServiceProvider _serviceProvider;
        private readonly IRedisClient _redisClient;
        private readonly ConcurrentQueue<Email> _memoryQueue = new ConcurrentQueue<Email>();
        private Task _processingTask;
        private CancellationTokenSource _cts = new CancellationTokenSource();
        private const string RedisQueueKeyPrefix = "email:queue:";

        public EmailQueueService(IServiceProvider serviceProvider, IRedisClient redisClient)
        {
            _serviceProvider = serviceProvider;
            _redisClient = redisClient;
        }

        public async Task QueueEmailAsync(Email email)
        {
            if (string.IsNullOrEmpty(email.Id))
            {
                email.Id = Guid.NewGuid().ToString();
            }
            _memoryQueue.Enqueue(email);
            await _redisClient.Db1.AddAsync($"{RedisQueueKeyPrefix}{email.Id}", email, TimeSpan.FromDays(7));
            Logger.Info($"Queued email to {string.Join(", ", email.To)} with subject '{email.Subject}' (ID: {email.Id})");
        }

        private async Task ProcessQueueAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (_memoryQueue.IsEmpty)
                {
                    var queuedKeys = await _redisClient.Db1.SearchKeysAsync($"{RedisQueueKeyPrefix}*");
                    foreach (var key in queuedKeys)
                    {
                        var emails = await _redisClient.Db1.GetAsync<Email>(key);
                        if (emails != null)
                        {
                            _memoryQueue.Enqueue(emails);
                        }
                    }
                }

                if (_memoryQueue.TryDequeue(out var email))
                {
                    try
                    {
                        using (var scope = _serviceProvider.CreateScope())
                        {
                            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                            await emailService.SendEmailAsync(email);
                            Logger.Info($"Successfully sent queued email to {string.Join(", ", email.To)} with subject '{email.Subject}' (ID: {email.Id})");
                            await _redisClient.Db1.RemoveAsync($"{RedisQueueKeyPrefix}{email.Id}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Warn(ex, $"Failed to send queued email to {string.Join(", ", email.To)} with subject '{email.Subject}' (ID: {email.Id}). Re-queueing.");
                        _memoryQueue.Enqueue(email);
                    }
                }
                else
                {
                    await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
                }
            }
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _processingTask = ProcessQueueAsync(_cts.Token);
            Logger.Info("Started EmailQueueService background processing");
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _cts.Cancel();
            await Task.WhenAll(_processingTask);
            Logger.Info("Stopped EmailQueueService background processing");
        }
    }
}
