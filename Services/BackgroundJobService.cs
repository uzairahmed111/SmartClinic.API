using Hangfire;
using Microsoft.EntityFrameworkCore;
using SmartClinic.API.Data;
using SmartClinic.API.Models;

namespace SmartClinic.API.Services
{
    public class BackgroundJobService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BackgroundJobService> _logger;

        public BackgroundJobService(ApplicationDbContext context, ILogger<BackgroundJobService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Schedule appointment reminder (BackgroundJob.Schedule)
        public string ScheduleAppointmentReminder(int appointmentId, DateTime reminderTime)
        {
            var jobId = BackgroundJob.Schedule(() => SendAppointmentReminder(appointmentId), reminderTime);
            
            // Update appointment with job ID
            var appointment = _context.Appointments.Find(appointmentId);
            if (appointment != null)
            {
                appointment.HangfireJobId = jobId;
                _context.SaveChanges();
            }

            return jobId;
        }

        // Send appointment reminder (actual job execution)
        public void SendAppointmentReminder(int appointmentId)
        {
            var appointment = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .FirstOrDefault(a => a.Id == appointmentId);

            if (appointment != null)
            {
                _logger.LogInformation($"Sending appointment reminder to {appointment.Patient.FirstName} {appointment.Patient.LastName} for appointment with {appointment.Doctor.Name} on {appointment.AppointmentDate}");
                
                // In a real application, you would send email/SMS here
                // For demo purposes, we'll just log it
                
                appointment.ReminderStatus = "Sent";
                _context.SaveChanges();
            }
        }

        // Enqueue immediate job (BackgroundJob.Enqueue)
        public void EnqueueWelcomeEmail(string userEmail)
        {
            BackgroundJob.Enqueue(() => SendWelcomeEmail(userEmail));
        }

        // Send welcome email (actual job execution)
        public void SendWelcomeEmail(string userEmail)
        {
            _logger.LogInformation($"Sending welcome email to {userEmail}");
            // In a real application, you would send email here
        }

        // Daily report job (RecurringJob.AddOrUpdate)
        public void ScheduleDailyReport()
        {
            RecurringJob.AddOrUpdate("daily-report", () => GenerateDailyReport(), Cron.Daily(8, 0)); // 8:00 AM daily
        }

        // Generate daily report (actual job execution)
        public void GenerateDailyReport()
        {
            var today = DateTime.Today;
            var todayAppointments = _context.Appointments.CountAsync(a => a.AppointmentDate == today).Result;
            var totalPatients = _context.Patients.CountAsync().Result;
            var totalDoctors = _context.Doctors.CountAsync().Result;

            _logger.LogInformation($"Daily Report - {today}: Appointments: {todayAppointments}, Patients: {totalPatients}, Doctors: {totalDoctors}");
        }

        // Weekly report job (RecurringJob.AddOrUpdate)
        public void ScheduleWeeklyReport()
        {
            RecurringJob.AddOrUpdate("weekly-report", () => GenerateWeeklyReport(), Cron.Weekly(DayOfWeek.Monday, 9, 0)); // 9:00 AM every Monday
        }

        // Generate weekly report (actual job execution)
        public void GenerateWeeklyReport()
        {
            var weekStart = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek + (int)DayOfWeek.Monday);
            var weekEnd = weekStart.AddDays(7);
            
            var weekAppointments = _context.Appointments
                .CountAsync(a => a.AppointmentDate >= weekStart && a.AppointmentDate < weekEnd).Result;
            var completedAppointments = _context.Appointments
                .CountAsync(a => a.AppointmentDate >= weekStart && a.AppointmentDate < weekEnd && a.Status == "Completed").Result;

            _logger.LogInformation($"Weekly Report - Week of {weekStart}: Total Appointments: {weekAppointments}, Completed: {completedAppointments}");
        }

        // Delete old logs job (RecurringJob.AddOrUpdate)
        public void ScheduleOldLogsCleanup()
        {
            RecurringJob.AddOrUpdate("cleanup-old-logs", () => DeleteOldLogs(), Cron.Monthly(1, 0, 0)); // First day of every month at midnight
        }

        // Delete old logs (actual job execution)
        public void DeleteOldLogs()
        {
            var cutoffDate = DateTime.UtcNow.AddMonths(-6);
            var oldLogs = _context.ReminderLogs.Where(rl => rl.CreatedAt < cutoffDate).ToList();
            
            if (oldLogs.Any())
            {
                _context.ReminderLogs.RemoveRange(oldLogs);
                _context.SaveChanges();
                _logger.LogInformation($"Deleted {oldLogs.Count} old reminder logs");
            }
        }

        // Database backup job (dummy) (RecurringJob.AddOrUpdate)
        public void ScheduleDatabaseBackup()
        {
            RecurringJob.AddOrUpdate("database-backup", () => BackupDatabase(), Cron.Daily(2, 0)); // 2:00 AM daily
        }

        // Backup database (dummy implementation)
        public void BackupDatabase()
        {
            _logger.LogInformation($"Database backup performed at {DateTime.UtcNow}");
            // In a real application, you would implement actual database backup here
        }

        // Continue job with another job (BackgroundJob.ContinueJobWith)
        public void ScheduleJobSequence(string userEmail)
        {
            var jobId = BackgroundJob.Enqueue(() => SendWelcomeEmail(userEmail));
            BackgroundJob.ContinueJobWith(jobId, () => SendFollowUpEmail(userEmail));
        }

        // Send follow-up email (actual job execution)
        public void SendFollowUpEmail(string userEmail)
        {
            _logger.LogInformation($"Sending follow-up email to {userEmail}");
            // In a real application, you would send email here
        }

        // Initialize all scheduled jobs
        public void InitializeScheduledJobs()
        {
            ScheduleDailyReport();
            ScheduleWeeklyReport();
            ScheduleOldLogsCleanup();
            ScheduleDatabaseBackup();
            
            _logger.LogInformation("All scheduled jobs initialized successfully");
        }
    }
}