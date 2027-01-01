namespace ResolveIt.Core;

public enum Country { France, UnitedKingdom }
public enum Category { Purchase, Flight, Energy, Telecom, Insurance, Charges, Contractor, Other }
public enum CaseStatus { Draft, Waiting, Replied, Escalated, Closed }
public enum Outcome { None, Resolved, Partly, Unresolved }
public enum EventKind { Created, ComplaintSent, FollowUpSent, ReplyReceived, Call, Note, Escalated, Closed }
public enum LetterKind { Complaint, FormalNotice, Escalation }

public sealed class CaseEvent
{
    public DateOnly Date { get; set; }
    public EventKind Kind { get; set; }
    public string Note { get; set; } = "";
}

public sealed class Evidence
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = "";
    public string StoredName { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
    public DateOnly Added { get; set; }
    public string Note { get; set; } = "";
}

public sealed class Case
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Country Country { get; set; }
    public Category Category { get; set; }
    public string Company { get; set; } = "";
    public string CompanyContact { get; set; } = "";
    public string Reference { get; set; } = "";
    public string Description { get; set; } = "";
    public string DesiredOutcome { get; set; } = "";
    public decimal? Amount { get; set; }
    public DateOnly IncidentDate { get; set; }
    public DateOnly Created { get; set; }
    public CaseStatus Status { get; set; }
    public Outcome Outcome { get; set; }
    public decimal? AmountRecovered { get; set; }
    public List<CaseEvent> Events { get; set; } = new();
    public List<Evidence> Files { get; set; } = new();

    public DateOnly? FirstComplaintDate =>
        Events.Where(e => e.Kind == EventKind.ComplaintSent).Select(e => (DateOnly?)e.Date).Min();

    public void Record(EventKind kind, DateOnly date, string note = "")
    {
        Events.Add(new CaseEvent { Kind = kind, Date = date, Note = note.Trim() });
        Status = kind switch
        {
            EventKind.ComplaintSent or EventKind.FollowUpSent => Status == CaseStatus.Escalated ? Status : CaseStatus.Waiting,
            EventKind.ReplyReceived => Status == CaseStatus.Escalated ? Status : CaseStatus.Replied,
            EventKind.Escalated => CaseStatus.Escalated,
            EventKind.Closed => CaseStatus.Closed,
            _ => Status
        };
        // Any real activity on a closed case reopens it.
        if (kind != EventKind.Closed && kind != EventKind.Note && Status != CaseStatus.Closed) Outcome = Outcome.None;
    }
}

public sealed class Profile
{
    public string FullName { get; set; } = "";
    public string Address { get; set; } = "";
    public string Email { get; set; } = "";
    public bool French { get; set; }
}

public sealed class AppData
{
    public int Version { get; set; } = 1;
    public Profile Profile { get; set; } = new();
    public List<Case> Cases { get; set; } = new();
}
