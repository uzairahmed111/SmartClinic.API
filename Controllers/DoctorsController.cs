using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartClinic.API.Data;
using SmartClinic.API.DTOs;
using SmartClinic.API.Models;

namespace SmartClinic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DoctorsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DoctorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<ResponseDto>> GetDoctors([FromQuery] string? search = null)
        {
            var response = new ResponseDto();

            try
            {
                var query = _context.Doctors.Include(d => d.DepartmentObj).AsQueryable();

                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(d =>
                        d.Name.Contains(search) ||
                        d.Department.Contains(search) ||
                        d.Qualification.Contains(search));
                }

                var doctors = await query
                    .OrderByDescending(d => d.CreatedAt)
                    .Select(d => new DoctorDto
                    {
                        Id = d.Id,
                        Name = d.Name,
                        Department = d.Department,
                        Qualification = d.Qualification,
                        Experience = d.Experience,
                        Availability = d.Availability,
                        ProfilePicture = d.ProfilePicture,
                        CreatedAt = d.CreatedAt
                    })
                    .ToListAsync();

                response.Success = true;
                response.Message = "Doctors retrieved successfully";
                response.Data = doctors;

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
        public async Task<ActionResult<ResponseDto>> GetDoctor(int id)
        {
            var response = new ResponseDto();

            try
            {
                var doctor = await _context.Doctors.Include(d => d.DepartmentObj).FirstOrDefaultAsync(d => d.Id == id);
                if (doctor == null)
                {
                    response.Success = false;
                    response.Message = "Doctor not found";
                    return NotFound(response);
                }

                var doctorDto = new DoctorDto
                {
                    Id = doctor.Id,
                    Name = doctor.Name,
                    Department = doctor.Department,
                    Qualification = doctor.Qualification,
                    Experience = doctor.Experience,
                    Availability = doctor.Availability,
                    ProfilePicture = doctor.ProfilePicture,
                    CreatedAt = doctor.CreatedAt
                };

                response.Success = true;
                response.Message = "Doctor retrieved successfully";
                response.Data = doctorDto;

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
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> CreateDoctor([FromBody] CreateDoctorDto model)
        {
            var response = new ResponseDto();

            try
            {
                var department = await _context.Departments.FindAsync(model.DepartmentId);
                if (department == null)
                {
                    response.Success = false;
                    response.Message = "Department not found";
                    return NotFound(response);
                }

                var doctor = new Doctor
                {
                    Name = model.Name,
                    DepartmentId = model.DepartmentId,
                    Department = department.Name,
                    Qualification = model.Qualification,
                    Experience = model.Experience,
                    Availability = model.Availability,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Doctors.Add(doctor);
                await _context.SaveChangesAsync();

                // Create notification
                var notification = new Notification
                {
                    UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "",
                    Title = "New Doctor Added",
                    Message = $"New doctor {model.Name} has been added to {department.Name}",
                    Type = "Success",
                    IsRead = false
                };
                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Doctor created successfully";
                response.Data = new { doctor.Id };

                return CreatedAtAction(nameof(GetDoctor), new { id = doctor.Id }, response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpPut]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> UpdateDoctor([FromBody] UpdateDoctorDto model)
        {
            var response = new ResponseDto();

            try
            {
                var doctor = await _context.Doctors.FindAsync(model.Id);
                if (doctor == null)
                {
                    response.Success = false;
                    response.Message = "Doctor not found";
                    return NotFound(response);
                }

                var department = await _context.Departments.FindAsync(model.DepartmentId);
                if (department == null)
                {
                    response.Success = false;
                    response.Message = "Department not found";
                    return NotFound(response);
                }

                doctor.Name = model.Name;
                doctor.DepartmentId = model.DepartmentId;
                doctor.Department = department.Name;
                doctor.Qualification = model.Qualification;
                doctor.Experience = model.Experience;
                doctor.Availability = model.Availability;
                doctor.ProfilePicture = model.ProfilePicture;

                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Doctor updated successfully";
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
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ResponseDto>> DeleteDoctor(int id)
        {
            var response = new ResponseDto();

            try
            {
                var doctor = await _context.Doctors.FindAsync(id);
                if (doctor == null)
                {
                    response.Success = false;
                    response.Message = "Doctor not found";
                    return NotFound(response);
                }

                _context.Doctors.Remove(doctor);
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Doctor deleted successfully";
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