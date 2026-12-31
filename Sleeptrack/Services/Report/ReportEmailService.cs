using System.Globalization;
using System.Net;
using Microsoft.Extensions.Localization;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Envoi des rapports par courriel.</summary>
    public class ReportEmailService : IReportEmailService
    {
        private readonly ReportPdfService _pdf;
        private readonly IReportRepository _reports;
        private readonly IUserRepository _users;
        private readonly IEmailService _email;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly ILogger<ReportEmailService> _logger;

        public ReportEmailService(ReportPdfService pdf, IReportRepository reports, IUserRepository users,
            IEmailService email, IStringLocalizer<SharedResource> localizer, ILogger<ReportEmailService> logger)
        {
            _pdf = pdf;
            _reports = reports;
            _users = users;
            _email = email;
            _localizer = localizer;
            _logger = logger;
        }

        public async Task<ReportEmailResult> SendAsync(string reportId, string userId, CancellationToken cancellationToken = default)
        {
            var report = await _reports.GetByIdAsync(reportId);
            if (report == null || report.UserId != userId)
            {
                return new ReportEmailResult(ReportEmailStatus.NotFound);
            }

            var recipient = (await _users.GetByIdAsync(userId))?.Email;
            if (string.IsNullOrWhiteSpace(recipient))
            {
                return new ReportEmailResult(ReportEmailStatus.NoAddress);
            }

            ReportPdfFile? pdf;
            try
            {
                pdf = await _pdf.GetOrCreateAsync(reportId, userId);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "PDF indisponible pour l'envoi du rapport {ReportId}.", reportId);
                return new ReportEmailResult(ReportEmailStatus.Failed);
            }

            if (pdf == null)
            {
                return new ReportEmailResult(ReportEmailStatus.NotFound);
            }

            var start = report.DateRangeStart.ToString("d", CultureInfo.CurrentCulture);
            var end = report.DateRangeEnd.ToString("d", CultureInfo.CurrentCulture);
            try
            {
                await _email.SendAsync(BuildMessage(recipient, pdf, start, end), cancellationToken);
            }
            catch (EmailNotConfiguredException)
            {
                _logger.LogWarning("Rapport {ReportId} non envoyé : le courriel n'est pas configuré.", reportId);
                return new ReportEmailResult(ReportEmailStatus.NotConfigured);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Envoi du rapport {ReportId} par courriel impossible.", reportId);
                return new ReportEmailResult(ReportEmailStatus.Failed);
            }

            return new ReportEmailResult(ReportEmailStatus.Sent, recipient);
        }

        private EmailMessage BuildMessage(string recipient, ReportPdfFile pdf, string start, string end)
        {
            var greeting = T("Reports_Email_Greeting");
            var body = T("Reports_Email_Body", start, end);
            var signature = T("Reports_Email_Signature");

            var text = $"{greeting}\n\n{body}\n\n{signature}\n";
            var html = $"""
                <p>{Html(greeting)}</p>
                <p>{Html(body)}</p>
                <p>{Html(signature)}</p>
                """;

            return new EmailMessage(recipient, T("Reports_Email_Subject", start, end), text, html,
                [new EmailAttachment(pdf.FileName, pdf.Content, "application/pdf")]);
        }

        private string T(string key, params object[] arguments) => _localizer[key, arguments].Value;

        private static string Html(string value) => WebUtility.HtmlEncode(value);
    }
}
