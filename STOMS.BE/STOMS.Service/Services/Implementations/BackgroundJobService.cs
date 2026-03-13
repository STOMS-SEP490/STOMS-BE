using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations;

public class BackgroundJobService : IBackgroundJobService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public BackgroundJobService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task ProcessSessionStatusesAsync()
    {
        var now = VietnamTimeHelper.Now();

        // 1) ASSIGNED (6) → ONGOING (8) khi StartAt <= now
        var assignedSessions = await _unitOfWork.SessionRepository
            .GetAllAsync(
                s => s.Status == (short)SessionStatus.Assigned && s.StartAt <= now);

        foreach (var session in assignedSessions)
        {
            session.Status = (short)SessionStatus.Ongoing;
            session.UpdatedAt = now;
            _unitOfWork.SessionRepository.Update(session);
        }

        // 2) ONGOING (8) → COMPLETED (9) khi EndAt <= now
        var ongoingSessions = await _unitOfWork.SessionRepository
            .GetAllAsync(
                s => s.Status == (short)SessionStatus.Ongoing && s.EndAt <= now);

        foreach (var session in ongoingSessions)
        {
            session.Status = (short)SessionStatus.Completed;
            session.UpdatedAt = now;
            _unitOfWork.SessionRepository.Update(session);
        }

        if (assignedSessions.Count > 0 || ongoingSessions.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync();
        }
    }

    public async Task ProcessBorrowingStatusesAsync()
    {
        var now = VietnamTimeHelper.Now();

        // Borrowed (1) → Overdue (4) khi ReturnedDueDate < now
        var borrowed = await _unitOfWork.BorrowingRepository
            .GetAllAsync(
                b => b.Status == (short)BorrowingStatus.Borrowed &&
                     b.ReturnedDueDate.HasValue &&
                     b.ReturnedDueDate.Value < now);

        foreach (var borrowing in borrowed)
        {
            borrowing.Status = (short)BorrowingStatus.Overdue;
            _unitOfWork.BorrowingRepository.Update(borrowing);
        }

        if (borrowed.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync();
        }
    }
}

