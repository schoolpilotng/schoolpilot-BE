using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Text;
using NLog;
using Polly;
using SchoolPilot.Mailing.Interfaces;
using SchoolPilot.Mailing.Models;
using SchoolPilot.Mailing.print.Engine;
using SchoolPilot.Mailing.SmtpProcessor;

namespace SchoolPilot.Mailing.Services
{
    public class EmailService : IEmailService
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly IConfiguration _config;
        private readonly SmtpOptions _options;
        private readonly IEmailTemplateService _templateService;
        private readonly SmtpConnectionPool _connectionPool;
        private readonly IEmailQueueService _queueService;
        private readonly IAsyncPolicy _retryPolicy;

        public EmailService(
            IConfiguration config,
            IEmailTemplateService templateService,
            SmtpConnectionPool connectionPool,
            IEmailQueueService queueService,
            IOptions<SmtpOptions> options)
        {
            _config = config;
            _options = options.Value;
            _templateService = templateService;
            _connectionPool = connectionPool;
            _queueService = queueService;

            _retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(3, retryAttempt =>
                    TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (ex, time, attempt, ctx) =>
                        Logger.Warn(ex, $"Retry {attempt} for sending email after {time.TotalSeconds:F2}s"));
        }

        public async Task SendEmailAsync(Email request)
        {
            try
            {
                await _retryPolicy.ExecuteAsync(async () =>
                {
                    var email = await CreateMimeMessageAsync(request);
                    var connection = await _connectionPool.GetConnectionAsync();

                    try
                    {
                        await connection.SendAsync(email);
                        Logger.Info($"Successfully sent email to {string.Join(", ", request.To)} with subject '{request.Subject}'");
                    }
                    finally
                    {
                        _connectionPool.ReturnConnection(connection);
                    }
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Failed to send email to {string.Join(", ", request.To)} with subject '{request.Subject}'. Queueing for later.");
                await _queueService.QueueEmailAsync(request);      
            }
        }

        private async Task<MimeMessage> CreateMimeMessageAsync(Email request)
        {
            var email = new MimeMessage();
            email.From.Add(new MailboxAddress("SchoolPilot", _options.FromEmail));

            foreach (var toAddress in request.To.Where(x => !string.IsNullOrWhiteSpace(x)))
                email.To.Add(MailboxAddress.Parse(toAddress));

            foreach (var ccAddress in request.Cc.Where(x => !string.IsNullOrWhiteSpace(x)))
                email.Cc.Add(MailboxAddress.Parse(ccAddress));

            foreach (var bccAddress in request.Bcc.Where(x => !string.IsNullOrWhiteSpace(x)))
                email.Bcc.Add(MailboxAddress.Parse(bccAddress));

            email.Subject = request.Subject;
            var builder = new BodyBuilder();

            if (!string.IsNullOrEmpty(request.TemplateName))
            {
                builder.HtmlBody = await _templateService.RenderTemplateAsync(request.TemplateName, request.Model);
            }
            else
            {
                builder.TextBody = request.Body;
            }

            if (request.Attachment != null && request.Attachment.Length > 0)
            {
                using var ms = new MemoryStream();
                await request.Attachment.CopyToAsync(ms);
                builder.Attachments.Add(request.Attachment.FileName, ms.ToArray(),
                    ContentType.Parse(request.Attachment.ContentType));
            }

            email.Body = builder.ToMessageBody();
            return email;
        }
    }
}