using ResolveIt.Core;

namespace ResolveIt.UI;

/// <summary>The few things that differ between the phone and the browser preview.</summary>
public interface IPlatform
{
    Task ShareTextAsync(string title, string text);
    Task ShareFileAsync(string title, string path);
    Task OpenLinkAsync(string url);
    string TempFolder { get; }
}

public sealed class AppState(CaseStore store)
{
    // Replace before release; also used in docs/privacy-policy.html.
    public const string ContactEmail = "support@example.com";
    public CaseStore Store { get; } = store;
    public AppData Data => Store.Data;
    public bool French => Data.Profile.French;
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
    public string T(string en, string fr) => French ? fr : en;
    public event Action? Changed;

    public async Task SaveAsync()
    {
        await Store.SaveAsync();
        Changed?.Invoke();
    }

    public string Name(Category c) => c switch
    {
        Category.Purchase => T("Purchase or refund", "Achat ou remboursement"),
        Category.Flight => T("Flight or travel", "Vol ou voyage"),
        Category.Energy => T("Electricity or gas", "Électricité ou gaz"),
        Category.Telecom => T("Internet or phone", "Internet ou téléphone"),
        Category.Insurance => T("Insurance claim", "Assurance"),
        Category.Charges => T("Unexpected charges", "Frais inattendus"),
        Category.Contractor => T("Repair or contractor", "Réparation ou artisan"),
        _ => T("Other complaint", "Autre réclamation")
    };

    public string Name(CaseStatus s) => s switch
    {
        CaseStatus.Draft => T("Draft", "Brouillon"),
        CaseStatus.Waiting => T("Waiting for reply", "En attente"),
        CaseStatus.Replied => T("Company replied", "Réponse reçue"),
        CaseStatus.Escalated => T("Escalated", "Recours engagé"),
        _ => T("Closed", "Clos")
    };

    public string Name(EventKind k) => k switch
    {
        EventKind.Created => T("Case created", "Dossier créé"),
        EventKind.ComplaintSent => T("Complaint sent", "Réclamation envoyée"),
        EventKind.FollowUpSent => T("Follow-up sent", "Relance envoyée"),
        EventKind.ReplyReceived => T("Reply received", "Réponse reçue"),
        EventKind.Call => T("Phone call", "Appel"),
        EventKind.Escalated => T("Escalated", "Recours engagé"),
        EventKind.Closed => T("Closed", "Clos"),
        _ => T("Note", "Note")
    };

    public string Name(DeadlineKind k) => k switch
    {
        DeadlineKind.FollowUp => T("Chase the company", "Relancer l'entreprise"),
        DeadlineKind.CanEscalate => T("You may be able to escalate", "Recours possible"),
        _ => T("Last day to ask a mediator", "Dernier jour pour le médiateur")
    };
}
