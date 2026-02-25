using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using STOMS.Service.Services.Interfaces;

namespace STOMS.Service.Services.Implementations;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _fromEmail;
    private readonly string _fromName;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger, HttpClient httpClient)
    {
        _config = configuration;
        _logger = logger;
        _httpClient = httpClient;

        _apiKey = Environment.GetEnvironmentVariable("BREVO_SETTINGS__APIKEY")
                    ?? _config["BrevoSettings:ApiKey"];

        _fromEmail = Environment.GetEnvironmentVariable("BREVO_SETTINGS__FROMEMAIL")
                    ?? _config["BrevoSettings:FromEmail"];

        _fromName = Environment.GetEnvironmentVariable("BREVO_SETTINGS__FROMNAME")
                    ?? _config["BrevoSettings:FromName"] ?? "STOMS";

        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogError("Brevo API key chưa được cấu hình (BREVO_SETTINGS__APIKEY hoặc BrevoSettings:ApiKey).");
        }
    }

    public async Task<bool> SendEmailAsync(string to, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogError("Brevo API key chưa được cấu hình.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(_fromEmail))
        {
            _logger.LogError("Brevo FromEmail chưa cấu hình (BREVO_SETTINGS__FROMEMAIL hoặc BrevoSettings:FromEmail).");
            return false;
        }

        try
        {
            _logger.LogInformation("Using Brevo API Key (first 10 chars): {ApiKey}", 
                _apiKey.Length > 10 ? _apiKey[..10] + "..." : _apiKey);
            _logger.LogInformation("From Email: {FromEmail}, From Name: {FromName}", _fromEmail, _fromName);

            var payload = new
            {
                sender = new { name = _fromName, email = _fromEmail },
                to = new[] { new { email = to } },
                subject,
                htmlContent = body
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("api-key", _apiKey);

            var response = await _httpClient.PostAsync("https://api.brevo.com/v3/smtp/email", content);

            var responseBody = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Gửi email tới {To} thành công. Response: {Res}", to, responseBody);
                return true;
            }

            _logger.LogError("Gửi email tới {To} thất bại. Status: {Status}, Response: {Res}",
                to, response.StatusCode, responseBody);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception khi gửi email tới {To}", to);
            return false;
        }
    }

    public Task<bool> SendOtpEmailAsync(string toEmail, string otp, int expiresInMinutes = 5)
    {
        var subject = "Mã OTP đặt lại mật khẩu STOMS";
        var body = GenerateOtpEmailBody(otp, expiresInMinutes);

        return SendEmailAsync(toEmail, subject, body);
    }

    private static string GenerateOtpEmailBody(string otp, int expiresInMinutes)
    {
        return $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
                <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                    <h2 style='color: #333;'>Yêu cầu đặt lại mật khẩu</h2>
                    <p>Bạn đã yêu cầu đặt lại mật khẩu cho tài khoản STOMS.</p>
                    <p>Vui lòng sử dụng mã OTP sau:</p>
                    <div style='background-color: #f4f4f4; padding: 20px; text-align: center; margin: 20px 0;'>
                        <h1 style='color: #4CAF50; letter-spacing: 8px; margin: 0;'>{otp}</h1>
                    </div>
                    <p>Mã OTP có hiệu lực trong {expiresInMinutes} phút.</p>
                    <p>Nếu bạn không yêu cầu đặt lại mật khẩu, có thể bỏ qua email này.</p>
                    <hr style='margin-top: 30px; border: none; border-top: 1px solid #ddd;'>
                    <p style='color: #666; font-size: 12px;'>Đây là email tự động, vui lòng không trả lời.</p>
                </div>
            </body>
            </html>
        ";
    }
}

