namespace SmartClinic.API.Models
{
    public class Doctor
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Qualification { get; set; } = string.Empty;
        public int Experience { get; set; }
        public string Availability { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public int DepartmentId { get; set; }
        public Department DepartmentObj { get; set; } = null!;
        
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}