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
    public class ReportsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("daily")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> GetDailyReport([FromQuery] DateTime? date = null)
        {
            var response = new ResponseDto();

            try
            {
                var reportDate = date ?? DateTime.Today;

                var appointments = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .Where(a => a.AppointmentDate == reportDate)
                    .ToListAsync();

                var report = new
                {
                    Date = reportDate,
                    TotalAppointments = appointments.Count,
                    CompletedAppointments = appointments.Count(a => a.Status == "Completed"),
                    CancelledAppointments = appointments.Count(a => a.Status == "Cancelled"),
                    ScheduledAppointments = appointments.Count(a => a.Status == "Scheduled"),
                    Appointments = appointments.Select(a => new
                    {
                        a.Id,
                        PatientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
                        DoctorName = a.Doctor.Name,
                        a.AppointmentTime,
                        a.Status,
                        a.Department
                    })
                };

                response.Success = true;
                response.Message = "Daily report generated successfully";
                response.Data = report;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("weekly")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> GetWeeklyReport([FromQuery] DateTime? startDate = null)
        {
            var response = new ResponseDto();

            try
            {
                var start = startDate ?? DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
                var end = start.AddDays(7);

                var appointments = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .Where(a => a.AppointmentDate >= start && a.AppointmentDate < end)
                    .ToListAsync();

                var report = new
                {
                    StartDate = start,
                    EndDate = end,
                    TotalAppointments = appointments.Count,
                    CompletedAppointments = appointments.Count(a => a.Status == "Completed"),
                    CancelledAppointments = appointments.Count(a => a.Status == "Cancelled"),
                    ScheduledAppointments = appointments.Count(a => a.Status == "Scheduled"),
                    AppointmentsByDay = appointments
                        .GroupBy(a => a.AppointmentDate)
                        .Select(g => new
                        {
                            Date = g.Key,
                            Count = g.Count()
                        })
                        .OrderBy(g => g.Date)
                };

                response.Success = true;
                response.Message = "Weekly report generated successfully";
                response.Data = report;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("monthly")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> GetMonthlyReport([FromQuery] int? year = null, [FromQuery] int? month = null)
        {
            var response = new ResponseDto();

            try
            {
                var reportYear = year ?? DateTime.Today.Year;
                var reportMonth = month ?? DateTime.Today.Month;

                var start = new DateTime(reportYear, reportMonth, 1);
                var end = start.AddMonths(1);

                var appointments = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .Where(a => a.AppointmentDate >= start && a.AppointmentDate < end)
                    .ToListAsync();

                var report = new
                {
                    Year = reportYear,
                    Month = reportMonth,
                    TotalAppointments = appointments.Count,
                    CompletedAppointments = appointments.Count(a => a.Status == "Completed"),
                    CancelledAppointments = appointments.Count(a => a.Status == "Cancelled"),
                    ScheduledAppointments = appointments.Count(a => a.Status == "Scheduled"),
                    AppointmentsByDay = appointments
                        .GroupBy(a => a.AppointmentDate)
                        .Select(g => new
                        {
                            Date = g.Key,
                            Count = g.Count()
                        })
                        .OrderBy(g => g.Date)
                };

                response.Success = true;
                response.Message = "Monthly report generated successfully";
                response.Data = report;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("doctor")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> GetDoctorReport([FromQuery] int? doctorId = null)
        {
            var response = new ResponseDto();

            try
            {
                var query = _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .AsQueryable();

                if (doctorId.HasValue)
                {
                    query = query.Where(a => a.DoctorId == doctorId);
                }

                var appointments = await query.ToListAsync();

                var report = appointments
                    .GroupBy(a => a.Doctor)
                    .Select(g => new
                    {
                        DoctorId = g.Key.Id,
                        DoctorName = g.Key.Name,
                        Department = g.Key.Department,
                        TotalAppointments = g.Count(),
                        CompletedAppointments = g.Count(a => a.Status == "Completed"),
                        CancelledAppointments = g.Count(a => a.Status == "Cancelled"),
                        ScheduledAppointments = g.Count(a => a.Status == "Scheduled")
                    })
                    .OrderByDescending(g => g.TotalAppointments)
                    .ToList();

                response.Success = true;
                response.Message = "Doctor report generated successfully";
                response.Data = report;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("patient")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> GetPatientReport([FromQuery] int? patientId = null)
        {
            var response = new ResponseDto();

            try
            {
                var query = _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .AsQueryable();

                if (patientId.HasValue)
                {
                    query = query.Where(a => a.PatientId == patientId);
                }

                var appointments = await query.ToListAsync();

                var report = appointments
                    .GroupBy(a => a.Patient)
                    .Select(g => new
                    {
                        PatientId = g.Key.Id,
                        PatientName = $"{g.Key.FirstName} {g.Key.LastName}",
                        Email = g.Key.Email,
                        Phone = g.Key.Phone,
                        TotalAppointments = g.Count(),
                        CompletedAppointments = g.Count(a => a.Status == "Completed"),
                        CancelledAppointments = g.Count(a => a.Status == "Cancelled"),
                        ScheduledAppointments = g.Count(a => a.Status == "Scheduled")
                    })
                    .OrderByDescending(g => g.TotalAppointments)
                    .ToList();

                response.Success = true;
                response.Message = "Patient report generated successfully";
                response.Data = report;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("reminder")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> GetReminderReport([FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            var response = new ResponseDto();

            try
            {
                var start = startDate ?? DateTime.Today.AddDays(-30);
                var end = endDate ?? DateTime.Today;

                var reminderLogs = await _context.ReminderLogs
                    .Where(rl => rl.SentAt >= start && rl.SentAt <= end)
                    .ToListAsync();

                var report = new
                {
                    StartDate = start,
                    EndDate = end,
                    TotalReminders = reminderLogs.Count,
                    SentReminders = reminderLogs.Count(rl => rl.Status == "Sent"),
                    FailedReminders = reminderLogs.Count(rl => rl.Status == "Failed"),
                    SuccessRate = reminderLogs.Count > 0 
                        ? Math.Round((double)reminderLogs.Count(rl => rl.Status == "Sent") / reminderLogs.Count * 100, 2) 
                        : 0,
                    RemindersByDay = reminderLogs
                        .GroupBy(rl => rl.SentAt.Date)
                        .Select(g => new
                        {
                            Date = g.Key,
                            Total = g.Count(),
                            Sent = g.Count(rl => rl.Status == "Sent"),
                            Failed = g.Count(rl => rl.Status == "Failed")
                        })
                        .OrderBy(g => g.Date)
                };

                response.Success = true;
                response.Message = "Reminder report generated successfully";
                response.Data = report;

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