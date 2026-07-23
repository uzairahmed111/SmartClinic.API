using SmartClinic.API.Models;

namespace SmartClinic.API.Services
{
    public interface IReminderService
    {
        void ScheduleReminder(int appointmentId, DateTime reminderTime);
        Task SendReminderAsync(int appointmentId);
    }
}