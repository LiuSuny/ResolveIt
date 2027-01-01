using System.Text;

namespace ResolveIt.Core;

/// <summary>A one-event .ics file, so reminders use the phone's own calendar and need no permission.</summary>
public static class Calendar
{
    public static string Event(Guid caseId, Deadline d, string title, DateTime utcNow)
    {
        static string Escape(string v) => v.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r", "").Replace("\n", "\\n");
        var s = new StringBuilder();
        void Line(string l) => s.Append(l).Append("\r\n");
        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:-//ResolveIt//EN");
        Line("BEGIN:VEVENT");
        Line($"UID:{caseId}-{d.Kind}@resolveit");
        Line($"DTSTAMP:{utcNow:yyyyMMdd'T'HHmmss'Z'}");
        Line($"DTSTART;VALUE=DATE:{d.Date:yyyyMMdd}");
        Line($"DTEND;VALUE=DATE:{d.Date.AddDays(1):yyyyMMdd}");
        Line("SUMMARY:" + Escape(title));
        Line("BEGIN:VALARM");
        Line("TRIGGER:PT9H");
        Line("ACTION:DISPLAY");
        Line("DESCRIPTION:" + Escape(title));
        Line("END:VALARM");
        Line("END:VEVENT");
        Line("END:VCALENDAR");
        return s.ToString();
    }
}
