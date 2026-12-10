using JobFinders.Api.Models;
using JobFinders.Application.Interfaces;
using JobFinders.Application.Models;
using JobFinders.Domain.Entities;
using JobFinders.Domain.Models;

using MapsterMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace JobFinders.Api.Controllers
{
    [Authorize]
    [EnableCors("AllowClient")]
    public class AccountController: ControllerBase
    {
        private readonly IUserManager _userManager;
        private readonly IMapper _mapper;
        public AccountController(IUserManager userManager, IMapper mapper)
        {
            _userManager = userManager;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<IActionResult> GetAutoSearch()
        {
            var autoSearchSetting = _userManager.AutoSearchSetting;

            if (autoSearchSetting is null)
            {
                return NotFound();
            }

            var response = _mapper.Map<AutoSearchSettingResponse>(autoSearchSetting);

            return Ok(response);
        }

        [HttpPost]
        public async Task<IActionResult> SetAutoSearch([FromBody] AutoSearchSettingRequest autoSearchSettingRequest)
        {
            if (!ModelState.IsValid)
            { 
                return BadRequest(new { errorText = "Неверно заданы параметры автопоиска" });
            }

            var autoSearchSetting = _mapper.Map<AutoSearchSetting>(autoSearchSettingRequest);
            await _userManager.SetAutoSearchSetting(autoSearchSetting);
            var response = _mapper.Map<AutoSearchSettingResponse>(autoSearchSetting);

            return Ok(response);
        }

        [HttpGet]
        public async Task<IActionResult> GetSuggestedJobs()
        {
            var suggestedJobs = _userManager.GetSuggestedJobs().OrderByDescending(sj => sj.DateSuggested)
                .Select(sj => new JobGroup 
                { 
                    Jobs = sj.SuggestedJobGroups, 
                    TimeSuggested = sj.DateSuggested.AddDays(-1) 
                });

            return Ok(suggestedJobs);
        }

        [HttpPost]
        public async Task<IActionResult> SaveJob([FromBody]Job savedJobRequest)
        {
            var result = await _userManager.SaveJob(savedJobRequest);

            if (result)
            {
                return Ok();
            }
            else
            {
                return StatusCode(500, new { errorText = "Не удалось сохранить вакансию" });
            }
        }

        [HttpDelete]
        public async Task<IActionResult> RemoveSavedJob([FromBody] Job savedJob)
        {
            var result = await _userManager.RemoveSavedJob(savedJob);

            if (result)
            {
                return Ok();
            }
            else
            {
                return StatusCode(500, new { errorText = "Не удалось удалить вакансию" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetSavedJobs()
        {
            try
            {
                var result = _userManager.SavedJobs;
                return Ok(_userManager.SavedJobs);
            }
            catch(Exception ex)
            { 
                return StatusCode(500, new { errorText = $"Не удалось загрузить сохраненные вакансии.\n{ex.Message}" });
            }
        }
    }
}
