namespace Win_Forms_App.Data;

public class Doctor
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }

    public string? RegistrationNo { get; set; }
    public string? Specialty { get; set; }
}
