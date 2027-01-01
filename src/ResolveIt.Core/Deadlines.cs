namespace ResolveIt.Core;

public enum DeadlineKind { FollowUp, CanEscalate, LastDayToEscalate }

public sealed record Deadline(DeadlineKind Kind, DateOnly Date);

/// <summary>Dates derived from the first written complaint. General rules only; see Guidance.</summary>
public static class Deadlines
{
    public const int FollowUpDays = 14;

    public static IReadOnlyList<Deadline> For(Case c)
    {
        var list = new List<Deadline>();
        if (c.Status == CaseStatus.Closed || c.FirstComplaintDate is not { } sent) return list;

        var lastContact = c.Events
            .Where(e => e.Kind is EventKind.ComplaintSent or EventKind.FollowUpSent)
            .Max(e => e.Date);
        var replied = c.Events.Any(e => e.Kind == EventKind.ReplyReceived && e.Date >= lastContact);

        if (c.Status != CaseStatus.Escalated)
        {
            if (!replied) list.Add(new(DeadlineKind.FollowUp, lastContact.AddDays(FollowUpDays)));
            if (EscalationFrom(c.Country, c.Category, sent) is { } from)
                list.Add(new(DeadlineKind.CanEscalate, from));
            // France: a consumer mediator must be asked within one year of the written complaint.
            if (c.Country == Country.France && c.Category != Category.Flight)
                list.Add(new(DeadlineKind.LastDayToEscalate, sent.AddYears(1)));
        }
        return list.OrderBy(d => d.Date).ToList();
    }

    public static DateOnly? EscalationFrom(Country country, Category category, DateOnly sent)
    {
        if (country == Country.France)
            // Usual waiting period before a mediator accepts a case with no reply.
            return sent.AddMonths(2);

        return category switch
        {
            // Ofcom cut the telecom wait to six weeks for complaints raised from 8 April 2026.
            Category.Telecom => sent.AddDays(sent >= new DateOnly(2026, 4, 8) ? 42 : 56),
            Category.Energy or Category.Insurance or Category.Charges => sent.AddDays(56),
            _ => null
        };
    }
}
