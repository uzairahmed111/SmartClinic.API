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
    public class NotificationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public NotificationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<ResponseDto>> GetNotifications()
        {
            var response = new ResponseDto();

            try
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                
                var notifications = await _context.Notifications
                    .Where(n => n.UserId == userId || User.IsInRole("Admin"))
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(50)
                    .ToListAsync();

                response.Success = true;
                response.Message = "Notifications retrieved successfully";
                response.Data = notifications;

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpGet("unread-count")]
        public async Task<ActionResult<ResponseDto>> GetUnreadCount()
        {
            var response = new ResponseDto();

            try
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                
                var unreadCount = await _context.Notifications
                    .Where(n => (n.UserId == userId || User.IsInRole("Admin")) && !n.IsRead)
                    .CountAsync();

                response.Success = true;
                response.Message = "Unread count retrieved successfully";
                response.Data = new { UnreadCount = unreadCount };

                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpPatch("{id}/read")]
        public async Task<ActionResult<ResponseDto>> MarkAsRead(int id)
        {
            var response = new ResponseDto();

            try
            {
                var notification = await _context.Notifications.FindAsync(id);
                if (notification == null)
                {
                    response.Success = false;
                    response.Message = "Notification not found";
                    return NotFound(response);
                }

                notification.IsRead = true;
                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "Notification marked as read";
                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
                return StatusCode(500, response);
            }
        }

        [HttpPatch("mark-all-read")]
        public async Task<ActionResult<ResponseDto>> MarkAllAsRead()
        {
            var response = new ResponseDto();

            try
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                
                var notifications = await _context.Notifications
                    .Where(n => (n.UserId == userId || User.IsInRole("Admin")) && !n.IsRead)
                    .ToListAsync();

                foreach (var notification in notifications)
                {
                    notification.IsRead = true;
                }

                await _context.SaveChangesAsync();

                response.Success = true;
                response.Message = "All notifications marked as read";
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