
using System.Net;
using System.Net.Mail;
using System.Text;

namespace QLNS_KPI.Services;

public sealed class SmtpTemporaryPasswordEmailSender(
    IConfiguration configuration,
    ILogger<SmtpTemporaryPasswordEmailSender> logger)
    : ITemporaryPasswordEmailSender
{
    public async Task SendAsync(
        string email,
        string username,
        string temporaryPassword,
        CancellationToken cancellationToken)
    {
        var host = configuration["Smtp:Host"];
        var fromEmail = configuration["Smtp:FromEmail"];
        var smtpUsername = configuration["Smtp:Username"];
        var smtpPassword = configuration["Smtp:Password"];
        var fromName = configuration["Smtp:FromName"] ?? "HUNG HR & KPI";
        var port = configuration.GetValue("Smtp:Port", 587);

        if (string.IsNullOrWhiteSpace(host)
            || string.IsNullOrWhiteSpace(fromEmail)
            || string.IsNullOrWhiteSpace(smtpUsername)
            || string.IsNullOrWhiteSpace(smtpPassword))
        {
            throw new InvalidOperationException(
                "SMTP configuration is incomplete.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = "Thông tin đăng nhập hệ thống HR & KPI",
            SubjectEncoding = Encoding.UTF8,
            Body = $"""
                    Kính gửi {username},
                    
                    Bạn đã yêu cầu đặt lại mật khẩu. Vui lòng sử dụng mật khẩu tạm thời sau để đăng nhập:
                    {temporaryPassword}
                    
                    Sau khi đăng nhập thành công, vui lòng thay đổi mật khẩu ngay lập tức.
                    
                    Trân trọng,
                    Đội ngũ HUNG HR & KPI
                    """,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(email));

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            Timeout = 20000,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(smtpUsername, smtpPassword)
        };

        try
        {
            await client.SendMailAsync(message, cancellationToken);

            logger.LogInformation(
                "Email sent successfully to {Email}",
                email);
        }
        catch (SmtpException ex)
        {
            logger.LogError(
                ex,
                "SMTP failed to send email to {Email}. StatusCode: {StatusCode}, Response: {Response}",
                email,
                ex.StatusCode,
                ex.Message);

            throw new InvalidOperationException(
                $"SMTP failed to send the email. Status: {ex.StatusCode}. Response: {ex.Message}",
                ex);
        }
    }
}
