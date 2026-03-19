using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ITopicRepository : IEntityRepository<Topic>
    {
        Task<bool> IsTopicNameExistsAsync(string topicName, long? excludeId = null);
    }
}
