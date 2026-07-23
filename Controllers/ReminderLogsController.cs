using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.API.Data;
using SmartClinic.API.DTOs;

namespace SmartClinic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReminderLogsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReminderLogsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> GetReminderLogs([FromQuery] string? status = null)
        {
            var response = new ResponseDto();

            try
            {
                var query = _context.ReminderLogs.AsQueryable();

                if (!string.IsNullOrEmpty(status))
                {
                    query = query.Where(rl => rl.Status == status);
                }

                var reminderLogs = await query
                    .OrderByDescending(rl => rl.CreatedAt)
                    .Take(100)
                    .ToListAsync();

                response.Success = true;
                response.Message = "Reminder logs retrieved successfully";
                response.Data = reminderLogs;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("statistics")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> GetReminderStatistics()
        {
            var response = new ResponseDto();

            try
            {
                var totalSent = await _context.ReminderLogs.CountAsync(rl => rl.Status == "Sent");
                var totalFailed = await _context.ReminderLogs.CountAsync(rl => rl.Status == "Failed");
                var todaySent = await _context.ReminderLogs
                    .CountAsync(rl => rl.Status == "Sent" && rl.SentAt >= DateTime.Today);
                var todayFailed = await _context.ReminderLogs
                    .CountAsync(rl => rl.Status == "Failed" && rl.SentAt >= DateTime.Today);

                var statistics = new
                {
                    TotalSent = totalSent,
                    TotalFailed = totalFailed,
                    TodaySent = todaySent,
                    TodayFailed = todayFailed
                };

                response.Success = true;
                response.Message = "Reminder statistics retrieved successfully";
                response.Data = statistics;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }
    }
}