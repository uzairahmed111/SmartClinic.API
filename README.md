# 🏥 SmartClinic API

A modern Clinic Management System Backend built with **ASP.NET Core 8 Web API**, **Entity Framework Core**, **SQL Server**, and **JWT Authentication**.

---

## 🚀 Features

- 🔐 JWT Authentication
- 👨‍⚕️ Role Based Authorization (Admin, Receptionist)
- 👥 Patient Management (CRUD)
- 👨‍⚕️ Doctor Management (CRUD)
- 📅 Appointment Management
- 🔔 Notification System
- 📊 Dashboard Statistics
- 📈 Reports API
- 🔒 Secure Protected Endpoints
- 🌐 RESTful API
- 📖 Swagger Documentation

---

# 🛠️ Technologies Used

- ASP.NET Core 8 Web API
- Entity Framework Core
- SQL Server
- JWT Bearer Authentication
- ASP.NET Identity
- Swagger / OpenAPI
- LINQ
- Dependency Injection

---

# 📂 Project Structure

```
SmartClinic.API
│
├── Controllers
├── Models
├── DTOs
├── Data
├── Services
├── Helpers
├── Middleware
├── Migrations
├── Properties
├── appsettings.json
├── Program.cs
└── SmartClinic.API.csproj
```

---

# ⚙️ Installation

## Clone Repository

```bash
git clone https://github.com/YourUsername/SmartClinic.API.git
```

Open the project

```bash
cd SmartClinic.API
```

Restore Packages

```bash
dotnet restore
```

---

# 🗄️ Database

Update connection string inside

```
appsettings.json
```

Example

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=SmartClinicDB;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

---

## Apply Migration

```bash
dotnet ef database update
```

or

```
Update-Database
```

---

# ▶️ Run Project

```bash
dotnet run
```

or

Visual Studio

```
Press F5
```

---

# 📖 Swagger

```
https://localhost:5001/swagger
```

or

```
https://localhost:7000/swagger
```

(Depending on your launch settings)

---

# 🔑 Authentication

The API uses **JWT Bearer Authentication**.

Login Endpoint

```
POST /api/Auth/login
```

Example Response

```json
{
  "token": "JWT_TOKEN",
  "expiration": "2026-07-23T12:00:00",
  "user": {
    "id": 1,
    "email": "admin@smartclinic.com",
    "roles": [
      "Admin"
    ]
  }
}
```

After Login

```
Authorization

Bearer YOUR_TOKEN
```

---

# 📌 Main API Endpoints

## Authentication

```
POST    /api/Auth/register
POST    /api/Auth/login
POST    /api/Auth/logout
```

---

## Patients

```
GET     /api/Patients
GET     /api/Patients/{id}
POST    /api/Patients
PUT     /api/Patients
DELETE  /api/Patients/{id}
```

---

## Doctors

```
GET
POST
PUT
DELETE
```

---

## Appointments

```
GET
POST
PUT
DELETE
```

---

## Dashboard

```
GET /api/Dashboard/statistics
GET /api/Dashboard/appointments-by-month
GET /api/Dashboard/appointments-by-doctor
GET /api/Dashboard/recent-activities
```

---

## Reports

```
GET /api/Reports
```

---

# 👥 User Roles

### Admin

- Full System Access
- Manage Patients
- Manage Doctors
- Manage Appointments
- Dashboard
- Reports
- Delete Records

### Receptionist

- Manage Patients
- Manage Appointments
- View Dashboard

---

# 🔒 Authorization

Protected endpoints require JWT Token.

Example

```
Authorization: Bearer YOUR_JWT_TOKEN
```

---

# 📊 Database

Main Tables

- Users
- Roles
- Patients
- Doctors
- Appointments
- Notifications

---

# ✅ Status

✔ Authentication

✔ Authorization

✔ Patient Management

✔ Doctor Management

✔ Appointment Management

✔ Dashboard

✔ Reports

✔ Notifications

---

# 👨‍💻 Developed By

**Uzair Ahmed**

Software Engineering Student

ASP.NET Core | React | SQL Server

---

# 📄 License

This project is created for educational and learning purposes.