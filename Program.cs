using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartClinic.API.Data;
using SmartClinic.API.Models;
using SmartClinic.API.Services;
using SmartClinic.API.Filters;
using SmartClinic.API.Middleware;
using System.Text;
using Hangfire;
using Hangfire.SqlServer;

var builder = WebApplication.CreateBuilder(args);

// Add Entity Framework and SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add ASP.NET Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"];
var issuer = jwtSettings["Issuer"];
var audience = jwtSettings["Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!))
    };
});

builder.Services.AddAuthorization();

// Configure Hangfire with SQL Server storage
builder.Services.AddHangfire(config =>
    config.UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddHangfireServer();

// Register Hangfire service
builder.Services.AddScoped<IReminderService, ReminderService>();

// Register BackgroundJobService
builder.Services.AddScoped<BackgroundJobService>();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        policy.WithOrigins(allowedOrigins ?? new[] { "http://localhost:5173" })
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Add Controllers with JSON serialization
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase; // Convert to camelCase
    });

// Configure Swagger with JWT support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SmartClinic API", Version = "v1" });
    
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseMiddleware<GlobalExceptionHandler>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<GlobalExceptionHandler>();

app.UseHttpsRedirection();

app.UseCors("AllowReactApp");

app.UseAuthentication();
app.UseAuthorization();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireAuthorizationFilter() }
});

app.MapControllers();

// Seed initial data
SeedData(app).Wait();

// Initialize scheduled jobs
using (var scope = app.Services.CreateScope())
{
    var backgroundJobService = scope.ServiceProvider.GetRequiredService<BackgroundJobService>();
    backgroundJobService.InitializeScheduledJobs();
}

app.Run();

async Task SeedData(WebApplication app)
{
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        
        // Create database
        context.Database.EnsureCreated();
        
        Console.WriteLine("Starting data seeding...");
        
        // Seed roles
        if (!await roleManager.RoleExistsAsync("Admin"))
        {
            await roleManager.CreateAsync(new IdentityRole("Admin"));
        }
        if (!await roleManager.RoleExistsAsync("Receptionist"))
        {
            await roleManager.CreateAsync(new IdentityRole("Receptionist"));
        }
        
        // Seed admin user
        var adminUser = await userManager.FindByEmailAsync("admin@smartclinic.com");
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = "admin@smartclinic.com",
                Email = "admin@smartclinic.com",
                FirstName = "Admin",
                LastName = "User",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(adminUser, "Admin@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }
        
        // Seed departments
        if (!context.Departments.Any())
        {
            context.Departments.AddRange(
                new Department { Name = "Cardiology", Description = "Heart and cardiovascular care" },
                new Department { Name = "Neurology", Description = "Brain and nervous system care" },
                new Department { Name = "Orthopedics", Description = "Bone and joint care" },
                new Department { Name = "Pediatrics", Description = "Child healthcare" },
                new Department { Name = "Dermatology", Description = "Skin care" }
            );
            await context.SaveChangesAsync();
            Console.WriteLine("Departments seeded successfully");
        }

        // Seed doctors with comprehensive dummy data
        if (context.Doctors.Count() < 10)
        {
            var cardiologyDept = context.Departments.FirstOrDefault(d => d.Name == "Cardiology");
            var neurologyDept = context.Departments.FirstOrDefault(d => d.Name == "Neurology");
            var orthopedicsDept = context.Departments.FirstOrDefault(d => d.Name == "Orthopedics");
            var pediatricsDept = context.Departments.FirstOrDefault(d => d.Name == "Pediatrics");
            var dermatologyDept = context.Departments.FirstOrDefault(d => d.Name == "Dermatology");

            if (cardiologyDept != null && neurologyDept != null && orthopedicsDept != null && pediatricsDept != null && dermatologyDept != null)
            {
                context.Doctors.AddRange(
                    new Doctor 
                    { 
                        Name = "Dr. Sarah Johnson", 
                        DepartmentId = cardiologyDept.Id,
                        Department = cardiologyDept.Name,
                        Qualification = "MBBS, MD - Cardiology", 
                        Experience = 15, 
                        Availability = "Available" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. Michael Chen", 
                        DepartmentId = neurologyDept.Id,
                        Department = neurologyDept.Name,
                        Qualification = "MBBS, MD - Neurology", 
                        Experience = 12, 
                        Availability = "Available" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. Emily Williams", 
                        DepartmentId = orthopedicsDept.Id,
                        Department = orthopedicsDept.Name,
                        Qualification = "MBBS, MS - Orthopedics", 
                        Experience = 10, 
                        Availability = "In Surgery" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. James Anderson", 
                        DepartmentId = pediatricsDept.Id,
                        Department = pediatricsDept.Name,
                        Qualification = "MBBS, MD - Pediatrics", 
                        Experience = 8, 
                        Availability = "Available" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. Lisa Martinez", 
                        DepartmentId = dermatologyDept.Id,
                        Department = dermatologyDept.Name,
                        Qualification = "MBBS, MD - Dermatology", 
                        Experience = 6, 
                        Availability = "Available" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. David Kim", 
                        DepartmentId = cardiologyDept.Id,
                        Department = cardiologyDept.Name,
                        Qualification = "MBBS, MD - Cardiology", 
                        Experience = 18, 
                        Availability = "Available" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. Amanda Lee", 
                        DepartmentId = neurologyDept.Id,
                        Department = neurologyDept.Name,
                        Qualification = "MBBS, MD - Neurology", 
                        Experience = 14, 
                        Availability = "On Leave" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. Robert Taylor", 
                        DepartmentId = orthopedicsDept.Id,
                        Department = orthopedicsDept.Name,
                        Qualification = "MBBS, MS - Orthopedics", 
                        Experience = 20, 
                        Availability = "Available" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. Jennifer Brown", 
                        DepartmentId = pediatricsDept.Id,
                        Department = pediatricsDept.Name,
                        Qualification = "MBBS, MD - Pediatrics", 
                        Experience = 11, 
                        Availability = "Available" 
                    },
                    new Doctor 
                    { 
                        Name = "Dr. Christopher Davis", 
                        DepartmentId = dermatologyDept.Id,
                        Department = dermatologyDept.Name,
                        Qualification = "MBBS, MD - Dermatology", 
                        Experience = 9, 
                        Availability = "Available" 
                    }
                );
                await context.SaveChangesAsync();
                Console.WriteLine("Doctors seeded successfully (10 records)");
            }
            else
            {
                Console.WriteLine("Some departments are null, skipping doctor seeding");
            }
        }

        // Seed patients with comprehensive dummy data
        if (context.Patients.Count() < 25)
        {
            var firstNames = new[] { "John", "Mary", "Robert", "Jennifer", "William", "Elizabeth", "James", "Patricia", "Michael", "Linda", "David", "Barbara", "Richard", "Susan", "Joseph", "Jessica", "Thomas", "Sarah", "Charles", "Karen", "Christopher", "Nancy", "Daniel", "Lisa", "Matthew" };
            var lastNames = new[] { "Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis", "Rodriguez", "Martinez", "Hernandez", "Lopez", "Gonzalez", "Wilson", "Anderson", "Thomas", "Taylor", "Moore", "Jackson", "Martin", "Lee", "Perez", "Thompson", "White", "Harris" };
            var genders = new[] { "Male", "Female" };
            var addresses = new[] { "123 Main St", "456 Oak Ave", "789 Pine Rd", "321 Elm St", "654 Maple Dr", "987 Cedar Ln", "147 Birch Blvd", "258 Willow Way", "369 Spruce St", "741 Ash Ct" };
            var cities = new[] { "New York", "Los Angeles", "Chicago", "Houston", "Phoenix", "Philadelphia", "San Antonio", "San Diego", "Dallas", "San Jose" };
            
            var random = new Random();
            var patientsToAdd = new List<Patient>();
            
            for (int i = 0; i < 25; i++)
            {
                var firstName = firstNames[random.Next(firstNames.Length)];
                var lastName = lastNames[random.Next(lastNames.Length)];
                var dob = DateTime.Today.AddYears(-random.Next(18, 80)).AddDays(-random.Next(0, 365));
                
                patientsToAdd.Add(new Patient
                {
                    FirstName = firstName,
                    LastName = lastName,
                    Gender = genders[random.Next(genders.Length)],
                    DateOfBirth = dob,
                    Phone = $"555-{random.Next(1000, 9999)}",
                    Email = $"{firstName.ToLower()}.{lastName.ToLower()}@email.com",
                    Address = $"{addresses[random.Next(addresses.Length)]}, {cities[random.Next(cities.Length)]}, State {random.Next(10000, 99999)}"
                });
            }
            
            context.Patients.AddRange(patientsToAdd);
            await context.SaveChangesAsync();
            Console.WriteLine($"Patients seeded successfully ({patientsToAdd.Count} records)");
        }

        // Seed appointments with comprehensive dummy data
        if (context.Appointments.Count() < 80)
        {
            var doctors = context.Doctors.ToList();
            var patients = context.Patients.ToList();
            var statuses = new[] { "Scheduled", "Completed", "Cancelled", "No-Show" };
            var departments = new[] { "Cardiology", "Neurology", "Orthopedics", "Pediatrics", "Dermatology" };
            var notes = new[] { "Regular checkup", "Follow-up consultation", "Emergency visit", "Annual physical", "Specialist referral", "Lab results review", "Post-surgery checkup", "Initial consultation", "Vaccination", "Chronic condition management" };
            var times = new[] { new TimeSpan(9, 0, 0), new TimeSpan(10, 0, 0), new TimeSpan(11, 0, 0), new TimeSpan(12, 0, 0), new TimeSpan(14, 0, 0), new TimeSpan(15, 0, 0), new TimeSpan(16, 0, 0), new TimeSpan(17, 0, 0) };
            
            var random = new Random();
            var appointmentsToAdd = new List<Appointment>();
            
            for (int i = 0; i < 80; i++)
            {
                var doctor = doctors[random.Next(doctors.Count)];
                var patient = patients[random.Next(patients.Count)];
                var status = statuses[random.Next(statuses.Length)];
                var appointmentDate = DateTime.Today.AddDays(random.Next(-30, 60));
                var appointmentTime = times[random.Next(times.Length)];
                
                appointmentsToAdd.Add(new Appointment
                {
                    PatientId = patient.Id,
                    DoctorId = doctor.Id,
                    AppointmentDate = appointmentDate,
                    AppointmentTime = appointmentTime,
                    Department = doctor.Department,
                    Notes = notes[random.Next(notes.Length)],
                    Status = status,
                    Fees = random.Next(50, 300), // Random fees between $50-$300
                    ReminderTime = appointmentDate.AddHours(-2),
                    ReminderStatus = status == "Completed" ? "Sent" : "Pending"
                });
            }
            
            context.Appointments.AddRange(appointmentsToAdd);
            await context.SaveChangesAsync();
            Console.WriteLine($"Appointments seeded successfully ({appointmentsToAdd.Count} records)");
        }
        
        Console.WriteLine("Data seeding completed");
    }
}
