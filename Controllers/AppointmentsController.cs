using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.API.Data;
using SmartClinic.API.DTOs;
using SmartClinic.API.Models;
using SmartClinic.API.Services;

namespace SmartClinic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AppointmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IReminderService _reminderService;

        public AppointmentsController(ApplicationDbContext context, IReminderService reminderService)
        {
            _context = context;
            _reminderService = reminderService;
        }

        [HttpGet]
        public async Task<ActionResult<ResponseDto>> GetAppointments([FromQuery] string? search = null, [FromQuery] string? status = null)
        {
            var response = new ResponseDto();

            try
            {
                var query = _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(a =>
                        a.Patient.FirstName.Contains(search) ||
                        a.Patient.LastName.Contains(search) ||
                        a.Doctor.Name.Contains(search) ||
                        a.Department.Contains(search));
                }

                if (!string.IsNullOrEmpty(status))
                {
                    query = query.Where(a => a.Status == status);
                }

                var appointments = await query
                    .OrderByDescending(a => a.CreatedAt)
                    .Select(a => new AppointmentDto
                    {
                        Id = a.Id,
                        PatientId = a.PatientId,
                        PatientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
                        DoctorId = a.DoctorId,
                        DoctorName = a.Doctor.Name,
                        AppointmentDate = a.AppointmentDate,
                        AppointmentTime = a.AppointmentTime,
                        Department = a.Department,
                        Notes = a.Notes,
                        Status = a.Status,
                        ReminderTime = a.ReminderTime,
                        ReminderStatus = a.ReminderStatus,
                        CreatedAt = a.CreatedAt,
                        UpdatedAt = a.UpdatedAt
                    })
                    .ToListAsync();

                response.Success = true;
                response.Message = "Appointments retrieved successfully";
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

        [HttpGet("{id}")]
        public async Task<ActionResult<ResponseDto>> GetAppointment(int id)
        {
            var response = new ResponseDto();

            try
            {
                var appointment = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (appointment == null)
                {
                    response.Success = false;
                    response.Message = "Appointment not found";
                    return NotFound(response);
                }

                var appointmentDto = new AppointmentDto
                {
                    Id = appointment.Id,
                    PatientId = appointment.PatientId,
                    PatientName = $"{appointment.Patient.FirstName} {appointment.Patient.LastName}",
                    DoctorId = appointment.DoctorId,
                    DoctorName = appointment.Doctor.Name,
                    AppointmentDate = appointment.AppointmentDate,
                    AppointmentTime = appointment.AppointmentTime,
                    Department = appointment.Department,
                    Notes = appointment.Notes,
                    Status = appointment.Status,
                    ReminderTime = appointment.ReminderTime,
                    ReminderStatus = appointment.ReminderStatus,
                    CreatedAt = appointment.CreatedAt,
                    UpdatedAt = appointment.UpdatedAt
                };

                response.Success = true;
                response.Message = "Appointment retrieved successfully";
                response.Data = appointmentDto;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<ActionResult<ResponseDto>> CreateAppointment([FromBody] CreateAppointmentDto model)
        {
            var response = new ResponseDto();

            try
            {
                var patient = await _context.Patients.FindAsync(model.PatientId);
                if (patient == null)
                {
                    response.Success = false;
                    response.Message = "Patient not found";
                    return NotFound(response);
                }

                var doctor = await _context.Doctors.FindAsync(model.DoctorId);
                if (doctor == null)
                {
                    response.Success = false;
                    response.Message = "Doctor not found";
                    return NotFound(response);
                }

                var appointment = new Appointment
                {
                    PatientId = model.PatientId,
                    DoctorId = model.DoctorId,
                    AppointmentDate = model.AppointmentDate,
                    AppointmentTime = model.AppointmentTime,
                    Department = model.Department,
                    Notes = model.Notes,
                    Status = "Scheduled",
                    ReminderTime = model.ReminderTime,
                    ReminderStatus = "Pending",
                    CreatedAt = DateTime.UtcNow
                };

                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();

                // Schedule the reminder using Hangfire BackgroundJob.Schedule()
                // This automatically executes at the specified time without manual intervention
                _reminderService.ScheduleReminder(appointment.Id, model.ReminderTime);

                // Create notification
                var notification = new Notification
                {
                    UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "",
                    Title = "New Appointment Booked",
                    Message = $"New appointment booked for {patient.FirstName} {patient.LastName} with Dr. {doctor.Name} on {model.AppointmentDate:yyyy-MM-dd} at {model.AppointmentTime}",
                    Type = "Success",
                    IsRead = false
                };
                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Appointment created successfully and reminder scheduled";
                response.Data = new { appointment.Id };

                return CreatedAtAction(nameof(GetAppointment), new { id = appointment.Id }, response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpPut]
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<ActionResult<ResponseDto>> UpdateAppointment([FromBody] UpdateAppointmentDto model)
        {
            var response = new ResponseDto();

            try
            {
                var appointment = await _context.Appointments.FindAsync(model.Id);
                if (appointment == null)
                {
                    response.Success = false;
                    response.Message = "Appointment not found";
                    return NotFound(response);
                }

                // Cancel existing Hangfire job if reminder time changed
                if (appointment.ReminderTime != model.ReminderTime && !string.IsNullOrEmpty(appointment.HangfireJobId))
                {
                    // Note: In production, you would use Hangfire's BackgroundJob.Delete() here
                    // For now, we'll just update the reminder time
                }

                appointment.PatientId = model.PatientId;
                appointment.DoctorId = model.DoctorId;
                appointment.AppointmentDate = model.AppointmentDate;
                appointment.AppointmentTime = model.AppointmentTime;
                appointment.Department = model.Department;
                appointment.Notes = model.Notes;
                appointment.Status = model.Status;
                appointment.ReminderTime = model.ReminderTime;
                appointment.UpdatedAt = DateTime.UtcNow;

                // If reminder time changed and status is still Scheduled, reschedule
                if (appointment.ReminderTime != model.ReminderTime && model.Status == "Scheduled")
                {
                    _reminderService.ScheduleReminder(appointment.Id, model.ReminderTime);
                }

                await _context.SaveChangesAsync();

                // Create notification
                var notification = new Notification
                {
                    UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "",
                    Title = "Appointment Updated",
                    Message = $"Appointment has been updated",
                    Type = "Info",
                    IsRead = false
                };
                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Appointment updated successfully";
                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<ActionResult<ResponseDto>> DeleteAppointment(int id)
        {
            var response = new ResponseDto();

            try
            {
                var appointment = await _context.Appointments.FindAsync(id);
                if (appointment == null)
                {
                    response.Success = false;
                    response.Message = "Appointment not found";
                    return NotFound(response);
                }

                // Cancel Hangfire job if exists
                if (!string.IsNullOrEmpty(appointment.HangfireJobId))
                {
                    // Note: In production, you would use Hangfire's BackgroundJob.Delete() here
                }

                _context.Appointments.Remove(appointment);
                await _context.SaveChangesAsync();

                // Create notification
                var notification = new Notification
                {
                    UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "",
                    Title = "Appointment Cancelled",
                    Message = $"Appointment has been cancelled",
                    Type = "Warning",
                    IsRead = false
                };
                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Appointment deleted successfully";
                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpPatch("{id}/cancel")]
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<ActionResult<ResponseDto>> CancelAppointment(int id)
        {
            var response = new ResponseDto();

            try
            {
                var appointment = await _context.Appointments.FindAsync(id);
                if (appointment == null)
                {
                    response.Success = false;
                    response.Message = "Appointment not found";
                    return NotFound(response);
                }

                appointment.Status = "Cancelled";
                appointment.UpdatedAt = DateTime.UtcNow;

                // Cancel Hangfire job if exists
                if (!string.IsNullOrEmpty(appointment.HangfireJobId))
                {
                    // Note: In production, you would use Hangfire's BackgroundJob.Delete() here
                }

                await _context.SaveChangesAsync();

                // Create notification
                var notification = new Notification
                {
                    UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "",
                    Title = "Appointment Cancelled",
                    Message = $"Appointment has been cancelled",
                    Type = "Warning",
                    IsRead = false
                };
                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Appointment cancelled successfully";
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