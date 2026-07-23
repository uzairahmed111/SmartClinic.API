namespace SmartClinic.API.Models
{
    public class Appointment
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        
        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; } = null!;
        
        public DateTime AppointmentDate { get; set; }
        public TimeSpan AppointmentTime { get; set; }
        public string Department { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Cancelled
        
        public decimal Fees { get; set; } = 100; // Consultation fees
        
        public DateTime ReminderTime { get; set; }
        public string ReminderStatus { get; set; } = "Pending"; // Pending, Sent, Failed
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        
        public string? HangfireJobId { get; set; }
    }
}
