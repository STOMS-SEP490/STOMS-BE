using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/user-devices")]
    public class UserDeviceController : ControllerBase
    {
        private readonly IUserDeviceService _service;
        private readonly IMapper _mapper;

        public UserDeviceController(
            IUserDeviceService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/user-devices/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<UserDeviceResponse>>> GetFilter([FromQuery] UserDeviceFilterRequest request)
        {
            var filter = _mapper.Map<UserDeviceBM>(request);

            // Note: UserDeviceFilterRequest doesn't have PageNumber/PageSize, using defaults
            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize); 

            return Ok(_mapper.Map<PagedResponse<UserDeviceResponse>>(paged));
        }

        // GET: api/user-devices/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<UserDeviceResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<UserDeviceResponse>(item));
        }

        // Note: UserDevice doesn't have Create/Update requests defined
        // If needed, add UserDeviceCreateRequest and UserDeviceUpdateRequest to UserDeviceRequest.cs
    }
}
