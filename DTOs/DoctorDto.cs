namespace SmartClinic.API.DTOs
{
    public class DoctorDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Qualification { get; set; } = string.Empty;
        public int Experience { get; set; }
        public string Availability { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateDoctorDto
    {
        public string Name { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string Qualification { get; set; } = string.Empty;
        public int Experience { get; set; }
        public string Availability { get; set; } = string.Empty;
    }

    public class UpdateDoctorDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string Qualification { get; set; } = string.Empty;
        public int Experience { get; set; }
        public string Availability { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
    }
}