using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using Microsoft.AspNetCore.Identity;
using University_Application.DTO;
using University_Application.Interfaces;
using University_Application.Interfaces.Iservice;
using University_Domain.Common;
using University_Domain.Entities;
using University_Domain.Enums;

namespace University_Infrastructure.Services
{
    public sealed class AdminAccountService(
        IUnitOfWork unitOfWork,
        IPasswordHasher<ApplicationUser> passwordHasher,
        IFileStorageService fileStorage)
        : IAdminAccountService
    {
        public async Task<Result<string>> CreateStudentAsync(
            CreateStudentRequest request,
            CancellationToken ct)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            bool emailExists = await unitOfWork.Users.ExistsAsync(
                u => u.Email == email, ct);

            if (emailExists)
            {
                return Result<string>.Failure("Email already exists.");
            }

            bool codeExists = await unitOfWork.StudentProfiles.ExistsAsync(
                s => s.StudentCode == request.StudentCode, ct);

            if (codeExists)
            {
                return Result<string>.Failure("Student code already exists.");
            }

            var user = new ApplicationUser
            {
                FullName = request.FullName.Trim(),
                Email = email,
                Role = UserRole.Student,
                IsActive = true
            };

            user.PasswordHash = passwordHasher.HashPassword(
                user, request.Password);

            try
            {
                await unitOfWork.BeginTransactionAsync(ct);

                await unitOfWork.Users.AddAsync(user, ct);

                await unitOfWork.SaveChangesAsync(ct);

                var profile = new StudentProfile
                {
                    UserId = user.Id,
                    StudentCode = request.StudentCode.Trim(),
                    Department = request.Department.Trim(),
                    AcademicYear = request.AcademicYear
                };

                await unitOfWork.StudentProfiles.AddAsync(profile, ct);

                await unitOfWork.CommitTransactionAsync(ct);

                return Result<string>.Success(
                    "Student account created successfully.");
            }
            catch
            {
                await unitOfWork.RollbackTransactionAsync(ct);

                return Result<string>.Failure(
                    "Failed to create student account.");
            }
        }

        public async Task<Result<string>> CreateDoctorAsync(
            CreateDoctorRequest request,
            CancellationToken ct)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            bool emailExists = await unitOfWork.Users.ExistsAsync(
                u => u.Email == email, ct);

            if (emailExists)
            {
                return Result<string>.Failure("Email already exists.");
            }

            bool codeExists = await unitOfWork.DoctorProfiles.ExistsAsync(
                d => d.EmployeeCode == request.EmployeeCode, ct);

            if (codeExists)
            {
                return Result<string>.Failure("Employee code already exists.");
            }

            var user = new ApplicationUser
            {
                FullName = request.FullName.Trim(),
                Email = email,
                Role = UserRole.Doctor,
                IsActive = true
            };

            user.PasswordHash = passwordHasher.HashPassword(
                user, request.Password);

            try
            {
                await unitOfWork.BeginTransactionAsync(ct);

                await unitOfWork.Users.AddAsync(user, ct);

                await unitOfWork.SaveChangesAsync(ct);

                var profile = new DoctorProfile
                {
                    UserId = user.Id,
                    EmployeeCode = request.EmployeeCode.Trim(),
                    Department = request.Department.Trim(),
                    AcademicTitle = request.AcademicTitle.Trim()
                };

                await unitOfWork.DoctorProfiles.AddAsync(profile, ct);

                await unitOfWork.CommitTransactionAsync(ct);

                return Result<string>.Success(
                    "Doctor account created successfully.");
            }
            catch
            {
                await unitOfWork.RollbackTransactionAsync(ct);

                return Result<string>.Failure(
                    "Failed to create doctor account.");
            }
        }

        public async Task<Result<IReadOnlyList<StudentAccountResponse>>> GetStudentsAsync(
            CancellationToken ct)
        {
            var students = await unitOfWork.StudentProfiles.GetAllAsync(
                includes: new Expression<Func<StudentProfile, object>>[]
                {
                    s => s.User
                },
                cancellationToken: ct);

            List<StudentAccountResponse> response = students
                .OrderBy(s => s.StudentCode)
                .Select(StudentAccountResponse.From)
                .ToList();

            return Result<IReadOnlyList<StudentAccountResponse>>.Success(response);
        }

        public async Task<Result<IReadOnlyList<DoctorAccountResponse>>> GetDoctorsAsync(
            CancellationToken ct)
        {
            var doctors = await unitOfWork.DoctorProfiles.GetAllAsync(
                includes: new Expression<Func<DoctorProfile, object>>[]
                {
                    d => d.User
                },
                cancellationToken: ct);

            List<DoctorAccountResponse> response = doctors
                .OrderBy(d => d.EmployeeCode)
                .Select(DoctorAccountResponse.From)
                .ToList();

            return Result<IReadOnlyList<DoctorAccountResponse>>.Success(response);
        }

        public async Task<Result<string>> DeleteStudentAsync(
            int studentId,
            CancellationToken ct)
        {
            StudentProfile? student = await unitOfWork.StudentProfiles.GetByIdAsync(
                studentId,
                cancellationToken: ct);

            if (student is null)
            {
                return Result<string>.Failure("Student not found.");
            }

            ApplicationUser? user = await unitOfWork.Users.GetByIdAsync(
                student.UserId,
                cancellationToken: ct);

            var enrollments = await unitOfWork.CourseEnrollments.FindAsync(
                e => e.StudentId == student.Id,
                cancellationToken: ct);

            var submissions = (await unitOfWork.AssignmentSubmissions.FindAsync(
                s => s.StudentId == student.Id,
                includes: new Expression<Func<AssignmentSubmission, object>>[]
                {
                    s => s.Attachments
                },
                cancellationToken: ct)).ToList();

            List<string> filePaths = submissions
                .SelectMany(s => s.Attachments)
                .Select(a => a.FilePath)
                .ToList();

            try
            {
                await unitOfWork.BeginTransactionAsync(ct);

                foreach (CourseEnrollment enrollment in enrollments)
                {
                    unitOfWork.CourseEnrollments.Delete(enrollment);
                }

                foreach (AssignmentSubmission submission in submissions)
                {
                    unitOfWork.AssignmentSubmissions.Delete(submission);
                }

                unitOfWork.StudentProfiles.Delete(student);

                if (user is not null)
                {
                    unitOfWork.Users.Delete(user);
                }

                await unitOfWork.CommitTransactionAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackTransactionAsync(ct);

                return Result<string>.Failure(
                    "Failed to delete student account. The student may still have " +
                    "attendance, maintenance or quiz records.");
            }

            foreach (string filePath in filePaths)
            {
                fileStorage.Delete(filePath);
            }

            return Result<string>.Success(
                "Student account deleted successfully.");
        }

        public async Task<Result<string>> DeleteDoctorAsync(
            int doctorId,
            CancellationToken ct)
        {
            DoctorProfile? doctor = await unitOfWork.DoctorProfiles.GetByIdAsync(
                doctorId,
                cancellationToken: ct);

            if (doctor is null)
            {
                return Result<string>.Failure("Doctor not found.");
            }

            bool teachesCourses = await unitOfWork.Courses.ExistsAsync(
                c => c.DoctorId == doctor.Id, ct);

            if (teachesCourses)
            {
                return Result<string>.Failure(
                    "This doctor is assigned to courses. " +
                    "Assign those courses to another doctor or delete them first.");
            }

            bool hasGraded = await unitOfWork.AssignmentGrades.ExistsAsync(
                g => g.GradedByUserId == doctor.UserId, ct);

            if (hasGraded)
            {
                return Result<string>.Failure(
                    "This doctor has evaluated student assignments and cannot be deleted.");
            }

            ApplicationUser? user = await unitOfWork.Users.GetByIdAsync(
                doctor.UserId,
                cancellationToken: ct);

            try
            {
                await unitOfWork.BeginTransactionAsync(ct);

                unitOfWork.DoctorProfiles.Delete(doctor);

                if (user is not null)
                {
                    unitOfWork.Users.Delete(user);
                }

                await unitOfWork.CommitTransactionAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackTransactionAsync(ct);

                return Result<string>.Failure(
                    "Failed to delete doctor account. The doctor may still have " +
                    "attendance records.");
            }

            return Result<string>.Success(
                "Doctor account deleted successfully.");
        }
    }
}

