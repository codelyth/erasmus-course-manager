namespace ErasmusCourseManager.WinForms.Models;

// Presentation data deliberately excludes password hashes.
public record RegistrationSummary(
    int Id, int StudentId, int CourseId, string StudentName,
    string StudentNumber, string Email, string HomeUniversity,
    string CourseCode, string CourseName, int Ects, DateTime RegisteredAt);
