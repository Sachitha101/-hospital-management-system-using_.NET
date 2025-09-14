namespace Win_Forms_App.Data;

public class ErrorLog
{
    public int Id { get; set; }
    public DateTime LoggedAt { get; set; } = DateTime.Now;
    public string Source { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? StackTrace { get; set; }
}
