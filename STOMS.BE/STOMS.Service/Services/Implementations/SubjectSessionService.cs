using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class SubjectSessionService : CrudService<SubjectSession, SubjectSessionBM>, ISubjectSessionService
    {
        private readonly IMapper _mapper;

        public SubjectSessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<SubjectSession> GetRepository()
            => UnitOfWork.SubjectSessionRepository;
    }
}
