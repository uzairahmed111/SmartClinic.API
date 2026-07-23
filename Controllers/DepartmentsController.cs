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
    public class DepartmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DepartmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<ResponseDto>> GetDepartments()
        {
            var response = new ResponseDto();

            try
            {
                var departments = await _context.Departments
                    .OrderByDescending(d => d.CreatedAt)
                    .ToListAsync();

                response.Success = true;
                response.Message = "Departments retrieved successfully";
                response.Data = departments;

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
        public async Task<ActionResult<ResponseDto>> GetDepartment(int id)
        {
            var response = new ResponseDto();

            try
            {
                var department = await _context.Departments
                    .Include(d => d.Doctors)
                    .FirstOrDefaultAsync(d => d.Id == id);

                if (department == null)
                {
                    response.Success = false;
                    response.Message = "Department not found";
                    return NotFound(response);
                }

                response.Success = true;
                response.Message = "Department retrieved successfully";
                response.Data = department;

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