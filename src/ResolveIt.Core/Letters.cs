using System.Globalization;
using System.Text;

namespace ResolveIt.Core;

/// <summary>Letters are written in the language of the case's country, whatever the UI language.</summary>
public static class Letters
{
    static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-GB");

    public static string Money(decimal v, Country c) =>
        c == Country.France ? v.ToString("N2", Fr) + " €" : "£" + v.ToString("N2", En);

    static string Date(DateOnly d, Country c) =>
        c != Country.France ? d.ToString("d MMMM yyyy", En)
        : d.Day == 1 ? "1er " + d.ToString("MMMM yyyy", Fr)
        : d.ToString("d MMMM yyyy", Fr);

    static string Or(string value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    public static string Subject(Case c, LetterKind kind)
    {
        var reference = string.IsNullOrWhiteSpace(c.Reference) ? "" : $" - {c.Reference.Trim()}";
        var title = (c.Country, kind) switch
        {
            (Country.France, LetterKind.Complaint) => "Réclamation",
            (Country.France, LetterKind.FormalNotice) => "Mise en demeure",
            (Country.France, _) => "Demande de médiation",
            (_, LetterKind.Complaint) => "Formal complaint",
            (_, LetterKind.FormalNotice) => "Letter before further action",
            _ => "Referral for dispute resolution"
        };
        return $"{title} - {c.Company.Trim()}{reference}";
    }

    public static string Build(Case c, Profile p, LetterKind kind, DateOnly today) =>
        c.Country == Country.France ? French(c, p, kind, today) : English(c, p, kind, today);

    static void Header(StringBuilder s, Case c, Profile p, LetterKind kind, DateOnly today, string nameGap, string addressGap)
    {
        s.AppendLine(Or(p.FullName, nameGap)).AppendLine(Or(p.Address, addressGap));
        if (!string.IsNullOrWhiteSpace(p.Email)) s.AppendLine(p.Email.Trim());
        s.AppendLine();
        if (kind != LetterKind.Escalation)
        {
            s.AppendLine(c.Company.Trim());
            if (!string.IsNullOrWhiteSpace(c.CompanyContact)) s.AppendLine(c.CompanyContact.Trim());
            s.AppendLine();
        }
        s.AppendLine(Date(today, c.Country)).AppendLine();
    }

    static string French(Case c, Profile p, LetterKind kind, DateOnly today)
    {
        var s = new StringBuilder();
        Header(s, c, p, kind, today, "[Votre nom]", "[Votre adresse]");
        s.AppendLine("Objet : " + Subject(c, kind)).AppendLine().AppendLine("Madame, Monsieur,").AppendLine();
        var sent = c.FirstComplaintDate;

        if (kind == LetterKind.Complaint)
            s.AppendLine($"Je vous adresse une réclamation concernant les faits du {Date(c.IncidentDate, c.Country)}.");
        else if (kind == LetterKind.FormalNotice)
            s.AppendLine(sent is { } d
                ? $"Je vous ai adressé une réclamation le {Date(d, c.Country)}. Le litige n'est toujours pas résolu."
                : "Le litige exposé ci-dessous n'est toujours pas résolu.");
        else
            s.AppendLine($"Je sollicite votre médiation dans le litige qui m'oppose à {c.Company.Trim()}" +
                (sent is { } d2 ? $", après ma réclamation écrite du {Date(d2, c.Country)}." : "."));

        s.AppendLine().AppendLine("Les faits :").AppendLine(c.Description.Trim()).AppendLine();
        if (c.Amount is { } a) s.AppendLine("Montant concerné : " + Money(a, c.Country)).AppendLine();
        if (c.Category == Category.Purchase)
            s.AppendLine("Je me prévaux de la garantie légale de conformité (articles L217-3 et suivants du Code de la consommation), dans la mesure où elle s'applique à cet achat.").AppendLine();
        if (c.Category == Category.Flight)
            s.AppendLine("Je me prévaux du règlement (CE) n° 261/2004, dans la mesure où il s'applique à ce vol.").AppendLine();
        s.AppendLine("Ma demande : " + c.DesiredOutcome.Trim()).AppendLine();

        if (kind == LetterKind.Complaint)
            s.AppendLine($"Je vous remercie de me répondre par écrit sous {Deadlines.FollowUpDays} jours.");
        else if (kind == LetterKind.FormalNotice)
            s.AppendLine("Je vous mets en demeure de satisfaire à cette demande dans un délai de 15 jours à compter de la réception de ce courrier. À défaut, je me réserve le droit de saisir le médiateur compétent ou la juridiction compétente.");
        else
            s.AppendLine("Vous trouverez ci-joint la copie de ma réclamation et les justificatifs.");

        Attachments(s, c, "Pièces jointes :");
        s.AppendLine().AppendLine("Je vous prie d'agréer, Madame, Monsieur, mes salutations distinguées.").AppendLine().AppendLine(Or(p.FullName, "[Votre nom]"));
        return s.ToString();
    }

    static string English(Case c, Profile p, LetterKind kind, DateOnly today)
    {
        var s = new StringBuilder();
        Header(s, c, p, kind, today, "[Your name]", "[Your address]");
        s.AppendLine("Subject: " + Subject(c, kind)).AppendLine().AppendLine("Dear Sir or Madam,").AppendLine();
        var sent = c.FirstComplaintDate;

        if (kind == LetterKind.Complaint)
            s.AppendLine($"I am writing to complain about a problem dating from {Date(c.IncidentDate, c.Country)}.");
        else if (kind == LetterKind.FormalNotice)
            s.AppendLine(sent is { } d
                ? $"I complained to you on {Date(d, c.Country)}. The matter is still not resolved."
                : "The matter below is still not resolved.");
        else
            s.AppendLine($"Please consider my dispute with {c.Company.Trim()}" +
                (sent is { } d2 ? $". I first complained to the company in writing on {Date(d2, c.Country)}." : "."));

        s.AppendLine().AppendLine("What happened:").AppendLine(c.Description.Trim()).AppendLine();
        if (c.Amount is { } a) s.AppendLine("Amount in dispute: " + Money(a, c.Country)).AppendLine();
        if (c.Category == Category.Purchase)
            s.AppendLine("I rely on my rights under the Consumer Rights Act 2015, so far as they apply to this purchase.").AppendLine();
        if (c.Category == Category.Flight)
            s.AppendLine("I rely on Regulation 261/2004 as it applies in UK law (UK261), so far as it applies to this flight.").AppendLine();
        s.AppendLine("What I am asking for: " + c.DesiredOutcome.Trim()).AppendLine();

        if (kind == LetterKind.Complaint)
            s.AppendLine($"Please reply in writing within {Deadlines.FollowUpDays} days.");
        else if (kind == LetterKind.FormalNotice)
            s.AppendLine("Please resolve this within 14 days of receiving this letter. Otherwise I may refer it to a dispute resolution scheme or take legal action.");
        else
            s.AppendLine("I enclose my complaint and supporting evidence.");

        Attachments(s, c, "Enclosures:");
        s.AppendLine().AppendLine("Yours faithfully,").AppendLine().AppendLine(Or(p.FullName, "[Your name]"));
        return s.ToString();
    }

    static void Attachments(StringBuilder s, Case c, string heading)
    {
        if (c.Files.Count == 0) return;
        s.AppendLine().AppendLine(heading);
        foreach (var f in c.Files) s.AppendLine("- " + f.FileName);
    }
}
