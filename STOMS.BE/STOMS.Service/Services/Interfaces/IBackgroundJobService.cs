using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces;

public interface IBackgroundJobService
{
    Task ProcessSessionStatusesAsync();

    Task ProcessBorrowingStatusesAsync();

    Task SendDailyDueBorrowingReminderAsync();
    Task NotifySessionsAndReservationsTodayAsync();
}

