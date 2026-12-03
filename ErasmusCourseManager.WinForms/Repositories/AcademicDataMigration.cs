using System.Text.Json;
using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;

namespace ErasmusCourseManager.WinForms.Repositories;

internal static class AcademicDataMigration
{
    // Legacy files only contained a department name, so their true faculty is unknown.
    // Preserve those names under a clearly marked import group, never guess a faculty.
    public static void UpgradeLegacy(AppData data, JsonElement root)
    {
        if (!root.TryGetProperty("Users", out var users))
            throw new InvalidDataException("The legacy data file has no users collection.");
        var names = users.EnumerateArray()
            .Where(user => user.TryGetProperty("$type", out var type) && type.GetString() == "academician")
            .Select(user => (Id: user.GetProperty("Id").GetInt32(),
                Name: user.TryGetProperty("Department", out var name) ? name.GetString() : null))
            .ToList();
        if (names.Count == 0) return;

        int facultyId = data.Faculties.Select(f => f.Id).DefaultIfEmpty().Max() + 1;
        data.Faculties.Add(new Faculty(facultyId, "IMPORTED", "Imported Departments"));
        foreach (var legacy in names)
        {
            if (string.IsNullOrWhiteSpace(legacy.Name))
                throw new InvalidDataException("A legacy academician has no department name.");
            string name = AcademicStructureManager.Normalize(legacy.Name);
            var department = data.Departments.FirstOrDefault(d => d.FacultyId == facultyId
                && string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));
            if (department is null)
            {
                int id = data.Departments.Select(d => d.Id).DefaultIfEmpty().Max() + 1;
                department = new Department(id, facultyId, $"IMP-{id}", name);
                data.Departments.Add(department);
            }
            data.AcademicianDepartments.Add(new AcademicianDepartment(legacy.Id, department.Id, true));
        }
    }

    public static void Validate(AppData data)
    {
        if (data.Users is null || data.Courses is null || data.Registrations is null
            || data.Faculties is null || data.Departments is null
            || data.AcademicianDepartments is null || data.CourseDepartments is null)
            throw new InvalidDataException("The data file contains a null collection.");
        if (data.Faculties.Select(f => f.Id).Distinct().Count() != data.Faculties.Count
            || data.Departments.Select(d => d.Id).Distinct().Count() != data.Departments.Count)
            throw new InvalidDataException("Duplicate faculty or department IDs.");
        if (data.Departments.Any(d => !data.Faculties.Any(f => f.Id == d.FacultyId)))
            throw new InvalidDataException("A department references a missing faculty.");
        if (data.AcademicianDepartments.Any(a => !data.Users.OfType<Academician>().Any(u => u.Id == a.AcademicianId)
                || !data.Departments.Any(d => d.Id == a.DepartmentId))
            || data.CourseDepartments.Any(c => !data.Courses.Any(course => course.Id == c.CourseId)
                || !data.Departments.Any(d => d.Id == c.DepartmentId)))
            throw new InvalidDataException("Academic structure contains a missing reference.");
        if (data.AcademicianDepartments.DistinctBy(a => (a.AcademicianId, a.DepartmentId)).Count() != data.AcademicianDepartments.Count
            || data.CourseDepartments.Distinct().Count() != data.CourseDepartments.Count)
            throw new InvalidDataException("Duplicate department links.");
        foreach (var user in data.Users.OfType<Academician>())
        {
            var links = data.AcademicianDepartments.Where(a => a.AcademicianId == user.Id).ToList();
            if (links.Count == 0 || links.Count(a => a.IsPrimary) != 1)
                throw new InvalidDataException("An academician must have exactly one primary affiliation.");
        }
        foreach (var course in data.Courses)
        {
            // Legacy courses may remain unclassified until explicitly edited.
            var links = data.CourseDepartments.Where(c => c.CourseId == course.Id).ToList();
            if (course.DepartmentId.HasValue
                && !links.Any(c => c.DepartmentId == course.DepartmentId))
                throw new InvalidDataException("A course's owning department must be one of its offered departments.");
            if (!course.DepartmentId.HasValue && links.Count > 0)
                throw new InvalidDataException("Classified courses need an owning department.");
        }
    }
}
