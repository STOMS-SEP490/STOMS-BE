using System.Net.Http.Headers;
using System.Net.Http.Json;
using AutoMapper;
using Google.Apis.Auth.OAuth2;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using STOMS.Service.SignalR;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class NotificationService : CrudService<Notification, NotificationBM>, INotificationService
    {
        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<NotificationService> _logger;
        private readonly IHubContext<NotificationHub> _notificationHub;

        public NotificationService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            ILogger<NotificationService> logger,
            IHubContext<NotificationHub> notificationHub)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _notificationHub = notificationHub;
        }

        protected override IEntityRepository<Notification> GetRepository()
            => UnitOfWork.NotificationRepository;

        public async Task<NotificationBM> MarkAsReadAsync(
            long notificationId,
            long memberId)
        {
            if (notificationId <= 0)
                throw new ArgumentException("NotificationId không hợp lệ.");

            if (memberId <= 0)
                throw new ArgumentException("MemberId không hợp lệ.");

            var repo = UnitOfWork.NotificationRepository;
            var notification = await repo.GetByIdAsync(notificationId, trackChanges: true);
            if (notification == null)
                throw new ArgumentException($"Notification với Id {notificationId} không tồn tại.");

            if (notification.MemberId != memberId)
                throw new UnauthorizedAccessException("Bạn không có quyền cập nhật notification này.");

            if (notification.ReadAt.HasValue)
                return _mapper.Map<NotificationBM>(notification);

            notification.ReadAt = VietnamTimeHelper.Now();
            repo.Update(notification);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<NotificationBM>(notification);
        }

        public async Task SendPushToMembersAsync(
            IReadOnlyList<long> memberIds,
            string type,
            string title,
            string message)
        {
            if (memberIds == null || memberIds.Count == 0)
                throw new ArgumentException("memberIds không được rỗng");
            if (string.IsNullOrWhiteSpace(type))
                throw new ArgumentException("type không được rỗng");
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("title không được rỗng");
            if (string.IsNullOrWhiteSpace(message))
                throw new ArgumentException("message không được rỗng");

            var distinctMemberIds = memberIds.Where(x => x > 0).Distinct().ToList();
            if (distinctMemberIds.Count == 0)
                throw new ArgumentException("memberIds không hợp lệ");

            // Resolve active users for members
            var memberUsers = await UnitOfWork.DbContext.Members
                .AsNoTracking()
                .Include(m => m.User)
                .Where(m => distinctMemberIds.Contains(m.MemberId) &&
                            m.User != null &&
                            m.User.IsActive)
                .Select(m => new { m.MemberId, m.UserId })
                .ToListAsync();

            if (memberUsers.Count == 0)
                return; // nothing to send / create

            var userIds = memberUsers.Select(x => x.UserId).Distinct().ToList();

            // Load active devices with fcm token
            var devices = await UnitOfWork.DbContext.UserDevices
                .AsNoTracking()
                .Where(d => userIds.Contains(d.UserId) &&
                            d.IsActive &&
                            d.FcmToken != null &&
                            d.FcmToken != "")
                .Select(d => new { d.UserId, d.FcmToken })
                .ToListAsync();

            var tokensByUserId = devices
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.FcmToken!).Distinct().ToList());

            // Create DB notifications (one per member)
            var now = VietnamTimeHelper.Now();
            var createdNotifications = new List<Notification>();
            foreach (var mu in memberUsers)
            {
                var entity = new Notification
                {
                    MemberId = mu.MemberId,
                    Type = type,
                    Title = title,
                    Message = message,
                    CreatedAt = now,
                    ReadAt = null
                };
                await UnitOfWork.NotificationRepository.AddAsync(entity);
                createdNotifications.Add(entity);
            }

            await UnitOfWork.SaveChangesAsync();

            // Realtime (SignalR) — gửi sau khi đã có NotificationId
            foreach (var n in createdNotifications)
            {
                try
                {
                    await _notificationHub.Clients
                        .Group($"member_{n.MemberId}")
                        .SendAsync("ReceiveNotification", new
                        {
                            notificationId = n.NotificationId,
                            memberId = n.MemberId,
                            type = n.Type,
                            title = n.Title,
                            message = n.Message,
                            createdAt = n.CreatedAt,
                            readAt = n.ReadAt
                        });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "SignalR ReceiveNotification failed for memberId={MemberId}", n.MemberId);
                }
            }

            // Send FCM per token (fail per token => log & continue)
            var projectId = _configuration["Firebase:ProjectId"];
            var serviceAccountPath = _configuration["Firebase:ServiceAccountKey"];
            if (string.IsNullOrWhiteSpace(projectId) || string.IsNullOrWhiteSpace(serviceAccountPath))
                throw new ArgumentException("Thiếu cấu hình Firebase (Firebase:ProjectId / Firebase:ServiceAccountKey)");

            var accessToken = await GetFirebaseAccessTokenAsync(serviceAccountPath);
            var http = _httpClientFactory.CreateClient();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            foreach (var mu in memberUsers)
            {
                if (!tokensByUserId.TryGetValue(mu.UserId, out var tokens) || tokens.Count == 0)
                    continue;

                foreach (var token in tokens)
                {
                    try
                    {
                        var payload = new
                        {
                            message = new
                            {
                                token,
                                notification = new { title, body = message },
                                data = new Dictionary<string, string>
                                {
                                    { "type", type }
                                }
                            }
                        };

                        var url = $"https://fcm.googleapis.com/v1/projects/{projectId}/messages:send";
                        var resp = await http.PostAsJsonAsync(url, payload);
                        if (!resp.IsSuccessStatusCode)
                        {
                            var body = await resp.Content.ReadAsStringAsync();
                            _logger.LogWarning(
                                "FCM send failed. memberId={MemberId} userId={UserId} tokenPrefix={TokenPrefix} status={Status}. body={Body}",
                                mu.MemberId, mu.UserId, SafeTokenPrefix(token), (int)resp.StatusCode, body);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(
                            ex,
                            "FCM send exception. memberId={MemberId} userId={UserId} tokenPrefix={TokenPrefix}",
                            mu.MemberId, mu.UserId, SafeTokenPrefix(token));
                    }
                }
            }
        }

        private static string SafeTokenPrefix(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return "";
            return token.Length <= 8 ? token : token.Substring(0, 8);
        }

        private static async Task<string> GetFirebaseAccessTokenAsync(string serviceAccountPath)
        {
            var credential = GoogleCredential.FromFile(serviceAccountPath)
                .CreateScoped("https://www.googleapis.com/auth/firebase.messaging");

            var accessToken = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
            if (string.IsNullOrWhiteSpace(accessToken))
                throw new ArgumentException("Không lấy được access token Firebase từ service account key");

            return accessToken;
        }
    }
}
