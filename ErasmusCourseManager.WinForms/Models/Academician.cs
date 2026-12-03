namespace ErasmusCourseManager.WinForms.Models;

public class Academician : User
{
    // Institutional affiliations are stored separately as AcademicianDepartment links.
    public Academician(int id, string fullName, string email,
        string passwordHash, bool isActive = true)
        : base(id, fullName, email, passwordHash, isActive)
    {
    }
}
