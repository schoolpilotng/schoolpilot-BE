

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SchoolPilot.Mailing.SmtpProcessor
{
    public class SmtpHealthCheckService : BackgroundService
    {
        private readonly SmtpConnectionPool _connectionPool;
        private readonly ILogger<SmtpHealthCheckService> _logger;

        public SmtpHealthCheckService(
            SmtpConnectionPool connectionPool,
            ILogger<SmtpHealthCheckService> logger)
        {
            _connectionPool = connectionPool;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Test a connection from the pool
                    var connection = await _connectionPool.GetConnectionAsync();
                    _connectionPool.ReturnConnection(connection);
                    _logger.LogInformation("SMTP connection pool health check passed");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SMTP connection pool health check failed");
                }

                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }
}
