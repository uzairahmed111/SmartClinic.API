-- Insert sample data into SmartClinicDb database
USE SmartClinicDb;
GO

-- Insert Departments
IF NOT EXISTS (SELECT 1 FROM Departments WHERE Name = 'Cardiology')
BEGIN
    INSERT INTO Departments (Name, Description, CreatedAt) VALUES
    ('Cardiology', 'Heart and cardiovascular care', GETDATE()),
    ('Neurology', 'Brain and nervous system care', GETDATE()),
    ('Orthopedics', 'Bone and joint care', GETDATE()),
    ('Pediatrics', 'Child healthcare', GETDATE()),
    ('Dermatology', 'Skin care', GETDATE());
    PRINT 'Departments inserted successfully';
END
GO

-- Insert Doctors
DECLARE @CardiologyId INT, @NeurologyId INT, @OrthopedicsId INT, @PediatricsId INT, @DermatologyId INT;

SELECT @CardiologyId = Id FROM Departments WHERE Name = 'Cardiology';
SELECT @NeurologyId = Id FROM Departments WHERE Name = 'Neurology';
SELECT @OrthopedicsId = Id FROM Departments WHERE Name = 'Orthopedics';
SELECT @PediatricsId = Id FROM Departments WHERE Name = 'Pediatrics';
SELECT @DermatologyId = Id FROM Departments WHERE Name = 'Dermatology';

IF NOT EXISTS (SELECT 1 FROM Doctors WHERE Name = 'Dr. Sarah Johnson')
BEGIN
    INSERT INTO Doctors (Name, DepartmentId, Department, Qualification, Experience, Availability, CreatedAt) VALUES
    ('Dr. Sarah Johnson', @CardiologyId, 'Cardiology', 'MBBS, MD - Cardiology', 15, 'Available', GETDATE()),
    ('Dr. Michael Chen', @NeurologyId, 'Neurology', 'MBBS, MD - Neurology', 12, 'Available', GETDATE()),
    ('Dr. Emily Williams', @OrthopedicsId, 'Orthopedics', 'MBBS, MS - Orthopedics', 10, 'In Surgery', GETDATE()),
    ('Dr. James Anderson', @PediatricsId, 'Pediatrics', 'MBBS, MD - Pediatrics', 8, 'Available', GETDATE()),
    ('Dr. Lisa Martinez', @DermatologyId, 'Dermatology', 'MBBS, MD - Dermatology', 6, 'Available', GETDATE());
    PRINT 'Doctors inserted successfully';
END
GO

-- Insert Patients
IF NOT EXISTS (SELECT 1 FROM Patients WHERE Email = 'john.smith@email.com')
BEGIN
    INSERT INTO Patients (FirstName, LastName, Gender, DateOfBirth, Phone, Email, Address, CreatedAt) VALUES
    ('John', 'Smith', 'Male', '1985-05-15', '555-0101', 'john.smith@email.com', '123 Main St, City, State 12345', GETDATE()),
    ('Mary', 'Johnson', 'Female', '1990-08-22', '555-0102', 'mary.johnson@email.com', '456 Oak Ave, City, State 12345', GETDATE()),
    ('Robert', 'Davis', 'Male', '1978-03-10', '555-0103', 'robert.davis@email.com', '789 Pine Rd, City, State 12345', GETDATE()),
    ('Jennifer', 'Brown', 'Female', '1995-11-05', '555-0104', 'jennifer.brown@email.com', '321 Elm St, City, State 12345', GETDATE()),
    ('William', 'Wilson', 'Male', '1982-07-18', '555-0105', 'william.wilson@email.com', '654 Maple Dr, City, State 12345', GETDATE());
    PRINT 'Patients inserted successfully';
END
GO

-- Insert Appointments
DECLARE @Doctor1Id INT, @Doctor2Id INT, @Patient1Id INT, @Patient2Id INT;

SELECT @Doctor1Id = Id FROM Doctors WHERE Name = 'Dr. Sarah Johnson';
SELECT @Doctor2Id = Id FROM Doctors WHERE Name = 'Dr. Michael Chen';
SELECT @Patient1Id = Id FROM Patients WHERE Email = 'john.smith@email.com';
SELECT @Patient2Id = Id FROM Patients WHERE Email = 'mary.johnson@email.com';

IF NOT EXISTS (SELECT 1 FROM Appointments WHERE PatientId = @Patient1Id AND DoctorId = @Doctor1Id)
BEGIN
    INSERT INTO Appointments (PatientId, DoctorId, AppointmentDate, AppointmentTime, Department, Notes, Status, ReminderTime, ReminderStatus, CreatedAt) VALUES
    (@Patient1Id, @Doctor1Id, DATEADD(day, 1, CAST(GETDATE() AS DATE)), '10:00:00', 'Cardiology', 'Regular checkup', 'Scheduled', DATEADD(hour, -2, DATEADD(day, 1, CAST(GETDATE() AS DATE))), 'Pending', GETDATE()),
    (@Patient2Id, @Doctor2Id, DATEADD(day, 2, CAST(GETDATE() AS DATE)), '14:30:00', 'Neurology', 'Follow-up consultation', 'Scheduled', DATEADD(hour, -2, DATEADD(day, 2, CAST(GETDATE() AS DATE))), 'Pending', GETDATE());
    PRINT 'Appointments inserted successfully';
END
GO

PRINT 'Sample data insertion completed successfully';
GO