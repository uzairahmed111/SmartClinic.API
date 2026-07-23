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
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("statistics")]
        public async Task<ActionResult<ResponseDto>> GetStatistics()
        {
            var response = new ResponseDto();

            try
            {
                var today = DateTime.Today;
                var startOfMonth = new DateTime(today.Year, today.Month, 1);

                var totalPatients = await _context.Patients.CountAsync();
                var totalDoctors = await _context.Doctors.CountAsync();
                var todayAppointments = await _context.Appointments
                    .CountAsync(a => a.AppointmentDate == today);
                var upcomingAppointments = await _context.Appointments
                    .CountAsync(a => a.AppointmentDate > today && a.Status == "Scheduled");
                var completedAppointments = await _context.Appointments
                    .CountAsync(a => a.Status == "Completed");
                var cancelledAppointments = await _context.Appointments
                    .CountAsync(a => a.Status == "Cancelled");
                var totalRevenue = await _context.Appointments
                    .Where(a => a.Status == "Completed")
                    .SumAsync(a => a.Fees);
                var pendingReminders = await _context.Appointments
                    .CountAsync(a => a.ReminderStatus == "Pending" && a.ReminderTime > DateTime.UtcNow);
                var sentReminders = await _context.ReminderLogs
                    .CountAsync(rl => rl.Status == "Sent");

                var statistics = new
                {
                    totalPatients = totalPatients,
                    totalDoctors = totalDoctors,
                    todayAppointments = todayAppointments,
                    upcomingAppointments = upcomingAppointments,
                    completedAppointments = completedAppointments,
                    cancelledAppointments = cancelledAppointments,
                    pendingReminders = pendingReminders,
                    sentReminders = sentReminders,
                    totalRevenue = totalRevenue
                };

                response.Success = true;
                response.Message = "Statistics retrieved successfully";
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

        [HttpGet("appointments-by-month")]
        public async Task<ActionResult<ResponseDto>> GetAppointmentsByMonth()
        {
            var response = new ResponseDto();

            try
            {
                var appointments = await _context.Appointments
                    .Where(a => a.AppointmentDate >= DateTime.Today.AddMonths(-11))
                    .GroupBy(a => new { a.AppointmentDate.Year, a.AppointmentDate.Month })
                    .Select(g => new
                    {
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        MonthName = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM"),
                        Count = g.Count()
                    })
                    .OrderBy(g => g.Year)
                    .ThenBy(g => g.Month)
                    .ToListAsync();

                response.Success = true;
                response.Message = "Appointments by month retrieved successfully";
                response.Data = appointments;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("appointments-by-doctor")]
        public async Task<ActionResult<ResponseDto>> GetAppointmentsByDoctor()
        {
            var response = new ResponseDto();

            try
            {
                var appointments = await _context.Appointments
                    .Include(a => a.Doctor)
                    .GroupBy(a => a.Doctor.Name)
                    .Select(g => new
                    {
                        doctorName = g.Key,
                        count = g.Count()
                    })
                    .OrderByDescending(g => g.count)
                    .ToListAsync();

                response.Success = true;
                response.Message = "Appointments by doctor retrieved successfully";
                response.Data = appointments;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("recent-activities")]
        public async Task<ActionResult<ResponseDto>> GetRecentActivities()
        {
            var response = new ResponseDto();

            try
            {
                var latestAppointment = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .OrderByDescending(a => a.CreatedAt)
                    .FirstOrDefaultAsync();

                var latestReminder = await _context.ReminderLogs
                    .OrderByDescending(rl => rl.CreatedAt)
                    .FirstOrDefaultAsync();

                var latestPatient = await _context.Patients
                    .OrderByDescending(p => p.CreatedAt)
                    .FirstOrDefaultAsync();

                var activities = new
                {
                    LatestAppointment = latestAppointment != null ? new
                    {
                        Id = latestAppointment.Id,
                        PatientName = $"{latestAppointment.Patient.FirstName} {latestAppointment.Patient.LastName}",
                        DoctorName = latestAppointment.Doctor.Name,
                        AppointmentDate = latestAppointment.AppointmentDate,
                        CreatedAt = latestAppointment.CreatedAt
                    } : null,
                    LatestReminder = latestReminder != null ? new
                    {
                        Id = latestReminder.Id,
                        PatientName = latestReminder.PatientName,
                        DoctorName = latestReminder.DoctorName,
                        SentAt = latestReminder.SentAt,
                        Status = latestReminder.Status
                    } : null,
                    LatestPatient = latestPatient != null ? new
                    {
                        Id = latestPatient.Id,
                        Name = $"{latestPatient.FirstName} {latestPatient.LastName}",
                        Email = latestPatient.Email,
                        CreatedAt = latestPatient.CreatedAt
                    } : null
                };

                response.Success = true;
                response.Message = "Recent activities retrieved successfully";
                response.Data = activities;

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