namespace Win_Forms_App.Data;

public class Observation
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    public DateTime ObservedAt { get; set; }
    public string Text { get; set; } = string.Empty;
}
