using System.Net.Http.Headers;
using System.Net.Http.Json;
using AutoMapper;
using Google.Apis.Auth.OAuth2;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using STOMS.Service.Common;
using STOMS.Service.SignalR;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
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
                throw new NotFoundException($"Notification với Id {notificationId} không tồn tại.");

            if (notification.MemberId != memberId)
                throw new UnauthorizedAccessException("Bạn không có quyền cập nhật notification này.");

            if (notification.ReadAt.HasValue)
                return _mapper.Map<NotificationBM>(notification);

            notification.ReadAt = VietnamTimeHelper.Now();
            repo.Update(notification);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<NotificationBM>(notification);
        }

        public async Task<int> MarkAllAsReadAsync(long memberId)
        {
            if (memberId <= 0)
                throw new ArgumentException("MemberId không hợp lệ.");
            var now = VietnamTimeHelper.Now();
            return await UnitOfWork.NotificationRepository
                .MarkAllAsReadAsync(memberId, now);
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
            var memberUsers = await UnitOfWork.MemberRepository.GetActiveUserIdsByMemberIdsAsync(distinctMemberIds);

            if (!memberUsers.Any())
                return;

            //if (memberUsers.Count == 0)
            //    return; // nothing to send / create

            var userIds = memberUsers.Select(x => x.UserId).Distinct().ToList();

            // Load active devices with fcm token
            //var devices = await UnitOfWork.DbContext.UserDevices
            //    .AsNoTracking()
            //    .Where(d => userIds.Contains(d.UserId) &&
            //                d.IsActive &&
            //                d.FcmToken != null &&
            //                d.FcmToken != "")
            //    .Select(d => new { d.UserId, d.FcmToken })
            //    .ToListAsync();

            //var tokensByUserId = devices
            //    .GroupBy(x => x.UserId)
            //    .ToDictionary(g => g.Key, g => g.Select(x => x.FcmToken!).Distinct().ToList());

            var tokensByUserId = await UnitOfWork.UserDeviceRepository
                .GetActiveFcmTokensByUserIdsAsync(userIds);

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

        public async Task NotifyManagersSessionCannotBeAssignedAsync(
            long sessionId,
            string reason,
            long teamLeaderMemberId)
        {
            if (sessionId <= 0)
                throw new ArgumentException("Mã buổi không hợp lệ.");
            if (teamLeaderMemberId <= 0)
                throw new ArgumentException("Mã thành viên không hợp lệ.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Lý do không thể phân công không được để trống.");

            var normalizedReason = reason.Trim();
            if (normalizedReason.Length > 2000)
                throw new ArgumentException("Lý do không thể phân công vượt quá ký tự cho phép (tối đa 2000).");

            var teamLeader = await UnitOfWork.MemberRepository.GetByIdAsync(teamLeaderMemberId);
            if (teamLeader == null)
                throw new ArgumentException("Trưởng nhóm không tồn tại.");
            if (teamLeader.User == null || teamLeader.User.RoleId != (short)StaffRole.TeamLeader)
                throw new ArgumentException("Bạn không có quyền gửi thông báo này.");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException($"Mã buổi với mã {sessionId} không tồn tại.");

          
            var allowedStatuses = new List<short>
            {
                (short)AssignmentStatus.Pending,
                (short)AssignmentStatus.Rejected,
                (short)AssignmentStatus.Cancelled
            };

            var hasAssignableAssignmentsByLeader = await UnitOfWork.AssignmentRepository
                .ExistsBySessionAssignedByAndStatusesAsync(
                    sessionId,
                    teamLeaderMemberId,
                    allowedStatuses);
            if (!hasAssignableAssignmentsByLeader)
            {
                throw new ArgumentException(
                    "Chỉ được gửi khi buổi có phân công trạng thái Chờ phân công/Bị từ chối/Bị hủy do chính trưởng nhóm này phân công.");
            }

            var managers = await UnitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);
            var managerIds = managers
                .Select(x => x.MemberId)
                .Distinct()
                .ToList();

            if (!managerIds.Any())
                throw new ArgumentException("Không tìm thấy quản lý nào để gửi thông báo.");

            // Chống spam theo từng leader (mỗi leader chỉ được gửi 1 lần cho session này)
            var spamType = BuildSessionCannotAssignType(sessionId, teamLeaderMemberId);
            var alreadyNotified = await UnitOfWork.NotificationRepository
                .ExistsByTypeAndMemberIdsAsync(spamType, managerIds);

            var isEvent = session.Request?.EventId.HasValue == true;
            var sessionKindTitle = isEvent ? "Buổi sự kiện" : "Buổi học";
            var sessionKindLower = isEvent ? "buổi sự kiện" : "buổi học";

            if (alreadyNotified)
                throw new InvalidOperationException($"{sessionKindTitle} này đã được gửi thông báo cho tất cả quản lý trước đó.");

      

            var leaderName = string.IsNullOrWhiteSpace(teamLeader.FullName)
                ? $"MemberId {teamLeaderMemberId}"
                : teamLeader.FullName.Trim();

            var requestCode = string.IsNullOrWhiteSpace(session.Request?.RequestCode)
                ? $"Id {session.RequestId}"
                : session.Request.RequestCode;

            var title = $"{sessionKindTitle} không thể phân công";
            var message =
                $"Trưởng nhóm {leaderName} thông báo {sessionKindLower} thứ {session.SessionNo} của request {requestCode} không thể phân công. " +
                $"Lý do: {normalizedReason}";


            await SendPushToMembersAsync(
                memberIds: managerIds,
                type: spamType,
                title: title,
                message: message);
        }

        private static string SafeTokenPrefix(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return "";
            return token.Length <= 8 ? token : token.Substring(0, 8);
        }

        private static string BuildSessionCannotAssignType(long sessionId, long teamLeaderMemberId)
            => $"SESSION_CANNOT_ASSIGN:{sessionId}:LEADER:{teamLeaderMemberId}";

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
