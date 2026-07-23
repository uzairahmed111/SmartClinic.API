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
    public class PatientsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public PatientsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<ResponseDto>> GetPatients([FromQuery] string? search = null)
        {
            var response = new ResponseDto();

            try
            {
                var query = _context.Patients.AsQueryable();

                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(p =>
                        p.FirstName.Contains(search) ||
                        p.LastName.Contains(search) ||
                        p.Email.Contains(search) ||
                        p.Phone.Contains(search));
                }

                var patients = await query
                    .OrderByDescending(p => p.CreatedAt)
                    .Select(p => new PatientDto
                    {
                        Id = p.Id,
                        FirstName = p.FirstName,
                        LastName = p.LastName,
                        Gender = p.Gender,
                        DateOfBirth = p.DateOfBirth,
                        Phone = p.Phone,
                        Email = p.Email,
                        Address = p.Address,
                        ProfilePicture = p.ProfilePicture,
                        CreatedAt = p.CreatedAt
                    })
                    .ToListAsync();

                response.Success = true;
                response.Message = "Patients retrieved successfully";
                response.Data = patients;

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
        public async Task<ActionResult<ResponseDto>> GetPatient(int id)
        {
            var response = new ResponseDto();

            try
            {
                var patient = await _context.Patients.FindAsync(id);
                if (patient == null)
                {
                    response.Success = false;
                    response.Message = "Patient not found";
                    return NotFound(response);
                }

                var patientDto = new PatientDto
                {
                    Id = patient.Id,
                    FirstName = patient.FirstName,
                    LastName = patient.LastName,
                    Gender = patient.Gender,
                    DateOfBirth = patient.DateOfBirth,
                    Phone = patient.Phone,
                    Email = patient.Email,
                    Address = patient.Address,
                    ProfilePicture = patient.ProfilePicture,
                    CreatedAt = patient.CreatedAt
                };

                response.Success = true;
                response.Message = "Patient retrieved successfully";
                response.Data = patientDto;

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
        public async Task<ActionResult<ResponseDto>> CreatePatient([FromBody] CreatePatientDto model)
        {
            var response = new ResponseDto();

            try
            {
                var patient = new Patient
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Gender = model.Gender,
                    DateOfBirth = model.DateOfBirth,
                    Phone = model.Phone,
                    Email = model.Email,
                    Address = model.Address,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Patients.Add(patient);
                await _context.SaveChangesAsync();

                // Create notification
                var notification = new Notification
                {
                    UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "",
                    Title = "New Patient Registered",
                    Message = $"New patient {model.FirstName} {model.LastName} has been registered",
                    Type = "Success",
                    IsRead = false
                };
                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Patient created successfully";
                response.Data = new { patient.Id };

                return CreatedAtAction(nameof(GetPatient), new { id = patient.Id }, response);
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
        public async Task<ActionResult<ResponseDto>> UpdatePatient([FromBody] UpdatePatientDto model)
        {
            var response = new ResponseDto();

            try
            {
                var patient = await _context.Patients.FindAsync(model.Id);
                if (patient == null)
                {
                    response.Success = false;
                    response.Message = "Patient not found";
                    return NotFound(response);
                }

                patient.FirstName = model.FirstName;
                patient.LastName = model.LastName;
                patient.Gender = model.Gender;
                patient.DateOfBirth = model.DateOfBirth;
                patient.Phone = model.Phone;
                patient.Email = model.Email;
                patient.Address = model.Address;
                patient.ProfilePicture = model.ProfilePicture;

                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Patient updated successfully";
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
        public async Task<ActionResult<ResponseDto>> DeletePatient(int id)
        {
            var response = new ResponseDto();

            try
            {
                var patient = await _context.Patients.FindAsync(id);
                if (patient == null)
                {
                    response.Success = false;
                    response.Message = "Patient not found";
                    return NotFound(response);
                }

                _context.Patients.Remove(patient);
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Patient deleted successfully";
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