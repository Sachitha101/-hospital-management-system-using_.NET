namespace Win_Forms_App.Data;

public class Nurse
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }

    public string? LicenseNo { get; set; }
}
