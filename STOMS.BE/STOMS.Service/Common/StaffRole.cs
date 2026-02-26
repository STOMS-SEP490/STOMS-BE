namespace STOMS.Service.Common
{
    /// <summary>
    /// Role for teaching staff in assignments.
    /// Stored as string in DB via ToString().
    /// </summary>
    public enum StaffRole : short
    {
        Teacher = 1,
        TeachingAssistant = 2
    }
}

