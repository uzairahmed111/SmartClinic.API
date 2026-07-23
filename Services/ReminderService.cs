using Hangfire;
using Microsoft.EntityFrameworkCore;
using SmartClinic.API.Data;
using SmartClinic.API.Models;

namespace SmartClinic.API.Services
{
    public class ReminderService : IReminderService
    {
        private readonly ApplicationDbContext _context;
        private readonly IBackgroundJobClient _backgroundJobClient;

        public ReminderService(ApplicationDbContext context, IBackgroundJobClient backgroundJobClient)
        {
            _context = context;
            _backgroundJobClient = backgroundJobClient;
        }

        public void ScheduleReminder(int appointmentId, DateTime reminderTime)
        {
            // Schedule the reminder job using Hangfire BackgroundJob.Schedule()
            // This will automatically execute at the specified time without manual intervention
            var jobId = _backgroundJobClient.Schedule(
                () => SendReminderAsync(appointmentId),
                reminderTime
            );

            // Update the appointment with the Hangfire job ID
            var appointment = _context.Appointments.FirstOrDefault(a => a.Id == appointmentId);
            if (appointment != null)
            {
                appointment.HangfireJobId = jobId;
                appointment.ReminderTime = reminderTime;
                appointment.ReminderStatus = "Pending";
                _context.SaveChanges();
            }
        }

        public async Task SendReminderAsync(int appointmentId)
        {
            try
            {
                var appointment = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor)
                    .FirstOrDefaultAsync(a => a.Id == appointmentId);

                if (appointment == null)
                {
                    return;
                }

                // Create reminder log
                var reminderLog = new ReminderLog
                {
                    AppointmentId = appointment.Id,
                    PatientName = $"{appointment.Patient.FirstName} {appointment.Patient.LastName}",
                    PatientEmail = appointment.Patient.Email,
                    PatientPhone = appointment.Patient.Phone,
                    DoctorName = appointment.Doctor.Name,
                    AppointmentDate = appointment.AppointmentDate,
                    AppointmentTime = appointment.AppointmentTime,
                    ScheduledReminderTime = appointment.ReminderTime,
                    SentAt = DateTime.UtcNow,
                    Status = "Sent"
                };

                // Update appointment reminder status
                appointment.ReminderStatus = "Sent";
                appointment.UpdatedAt = DateTime.UtcNow;

                // Create notification for all users
                var users = await _context.Users.ToListAsync();
                foreach (var user in users)
                {
                    var notification = new Notification
                    {
                        UserId = user.Id,
                        Title = "Appointment Reminder Sent",
                        Message = $"Reminder sent to {appointment.Patient.FirstName} {appointment.Patient.LastName} for appointment with Dr. {appointment.Doctor.Name} on {appointment.AppointmentDate:yyyy-MM-dd} at {appointment.AppointmentTime}",
                        Type = "Success",
                        IsRead = false
                    };
                    _context.Notifications.Add(notification);
                }

                _context.ReminderLogs.Add(reminderLog);
                await _context.SaveChangesAsync();

                // In a real application, you would send actual email/SMS here
                // For demo purposes, we're just logging it
                Console.WriteLine($"Reminder sent to {appointment.Patient.Email} for appointment on {appointment.AppointmentDate}");
            }
            catch (Exception ex)
            {
                // Log error
                var appointment = await _context.Appointments.FindAsync(appointmentId);
                if (appointment != null)
                {
                    appointment.ReminderStatus = "Failed";
                    appointment.UpdatedAt = DateTime.UtcNow;
                    
                    var reminderLog = new ReminderLog
                    {
                        AppointmentId = appointment.Id,
                        PatientName = appointment.Patient?.FirstName + " " + appointment.Patient?.LastName ?? "Unknown",
                        PatientEmail = appointment.Patient?.Email ?? "Unknown",
                        PatientPhone = appointment.Patient?.Phone ?? "Unknown",
                        DoctorName = appointment.Doctor?.Name ?? "Unknown",
                        AppointmentDate = appointment.AppointmentDate,
                        AppointmentTime = appointment.AppointmentTime,
                        ScheduledReminderTime = appointment.ReminderTime,
                        SentAt = DateTime.UtcNow,
                        Status = "Failed",
                        ErrorMessage = ex.Message
                    };
                    
                    _context.ReminderLogs.Add(reminderLog);
                    await _context.SaveChangesAsync();
                }
                
                Console.WriteLine($"Error sending reminder: {ex.Message}");
            }
        }
    }
}