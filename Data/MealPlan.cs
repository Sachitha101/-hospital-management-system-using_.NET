namespace Win_Forms_App.Data;

public enum MealPlanStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Archived = 4
}

public class MealPlan
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    public DateOnly Date { get; set; }
    public string? Notes { get; set; }
    public ICollection<MealPlanItem> Items { get; set; } = new List<MealPlanItem>();

    // Extended workflow fields
    public MealPlanStatus Status { get; set; } = MealPlanStatus.Draft; // replaces simple Confirmed flag conceptually
    public int? CreatedByUserId { get; set; }
    public int? SubmittedByUserId { get; set; }
    public SubmitterRole SubmittedByRole { get; set; } = SubmitterRole.Nurse;
    public ConfirmationMode ConfirmationMode { get; set; } = ConfirmationMode.System;

    // Approval / rejection metadata
    public DateTime? ConfirmedAt { get; set; } // used for Approved timestamp
    public int? ConfirmedByUserId { get; set; } // used for Approved by
    public string? RejectionReason { get; set; } // when Status == Rejected

    // Legacy confirmation flags (still used in existing UI) - keep in sync with new workflow
    private bool _confirmed; // legacy backing
    public bool Confirmed
    {
        get => Status == MealPlanStatus.Approved || _confirmed; // treat Approved as Confirmed
        set
        {
            _confirmed = value;
            if (value)
            {
                Status = MealPlanStatus.Approved;
            }
            else if (Status == MealPlanStatus.Approved)
            {
                // fallback to draft if unsetting legacy flag
                Status = MealPlanStatus.Draft;
            }
        }
    }
}
