using Hangfire.Dashboard;
using Microsoft.AspNetCore.Http;

namespace SmartClinic.API.Filters
{
    public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context)
        {
            // For demonstration purposes, allow access to Hangfire Dashboard
            // In production, you should implement proper authentication/authorization
            // Example: Check for specific user roles or admin users
            
            // Allow access for local development
            var httpContext = context.GetHttpContext();
            if (httpContext != null)
            {
                // Check if request is from localhost
                var connection = httpContext.Connection;
                if (connection != null && (connection.LocalIpAddress == null || 
                    connection.LocalIpAddress.Equals(connection.RemoteIpAddress)))
                {
                    return true;
                }
            }

            // For now, allow all access (remove this in production)
            return true;
        }
    }
}
