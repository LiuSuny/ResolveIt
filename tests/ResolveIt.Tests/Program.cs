using System.IO.Compression;
using ResolveIt.Core;

// Dependency-free test runner: `dotnet run` exits with the number of failures.
var failed = 0;
var passed = 0;
void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
DateOnly D(int y, int m, int d) => new(y, m, d);
Case New(Country country, Category cat) => new()
{
    Country = country, Category = cat, Company = "Acme", Description = "Washer broke.", DesiredOutcome = "Refund",
    Amount = 900m, IncidentDate = D(2026, 12, 1), Created = D(2026, 12, 2)
};

var uk = New(Country.UnitedKingdom, Category.Telecom);
Check(Deadlines.For(uk).Count == 0, "no deadlines before complaint");
uk.Record(EventKind.ComplaintSent, D(2027, 1, 4));
Check(uk.Status == CaseStatus.Waiting, "waiting after complaint");
Check(Deadlines.For(uk).Single(x => x.Kind == DeadlineKind.FollowUp).Date == D(2027, 1, 18), "follow up 14 days");
Check(Deadlines.For(uk).Single(x => x.Kind == DeadlineKind.CanEscalate).Date == D(2027, 2, 15), "telecom 6 weeks");
Check(Deadlines.EscalationFrom(Country.UnitedKingdom, Category.Telecom, D(2026, 4, 7)) == D(2026, 6, 2), "telecom old 8 weeks");
Check(Deadlines.EscalationFrom(Country.UnitedKingdom, Category.Energy, D(2027, 1, 1)) == D(2027, 2, 26), "energy 8 weeks");
Check(Deadlines.EscalationFrom(Country.UnitedKingdom, Category.Purchase, D(2027, 1, 1)) is null, "no fixed UK retail wait");
uk.Record(EventKind.ReplyReceived, D(2027, 1, 10));
Check(Deadlines.For(uk).All(x => x.Kind != DeadlineKind.FollowUp), "reply clears follow up");
uk.Record(EventKind.FollowUpSent, D(2027, 1, 20));
Check(Deadlines.For(uk).Single(x => x.Kind == DeadlineKind.FollowUp).Date == D(2027, 2, 3), "new follow up restarts");
uk.Record(EventKind.Escalated, D(2027, 2, 20));
Check(Deadlines.For(uk).Count == 0, "escalated has no deadlines");
uk.Record(EventKind.ReplyReceived, D(2027, 2, 25));
Check(uk.Status == CaseStatus.Escalated, "reply keeps escalated");
uk.Record(EventKind.Closed, D(2027, 3, 1));
Check(uk.Status == CaseStatus.Closed && Deadlines.For(uk).Count == 0, "closed");

var fr = New(Country.France, Category.Purchase);
fr.Record(EventKind.ComplaintSent, D(2027, 1, 4));
Check(Deadlines.For(fr).Single(x => x.Kind == DeadlineKind.CanEscalate).Date == D(2027, 3, 4), "FR two months");
Check(Deadlines.For(fr).Single(x => x.Kind == DeadlineKind.LastDayToEscalate).Date == D(2028, 1, 4), "FR one year");

var profile = new Profile { FullName = "Marie Martin", Address = "1 rue de Paris" };
var frLetter = Letters.Build(fr, profile, LetterKind.FormalNotice, D(2027, 2, 1));
Check(frLetter.Contains("Mise en demeure") && frLetter.Contains("L217-3") && frLetter.Contains("4 janvier 2027") && frLetter.Contains("€"), "French notice");
var ukLetter = Letters.Build(New(Country.UnitedKingdom, Category.Purchase), new Profile(), LetterKind.Complaint, D(2027, 2, 1));
Check(ukLetter.Contains("Consumer Rights Act 2015") && ukLetter.Contains("£900.00") && ukLetter.Contains("[Your name]"), "UK complaint");
Check(!Letters.Build(New(Country.France, Category.Telecom), profile, LetterKind.Complaint, D(2027, 2, 1)).Contains("L217"), "no goods law on telecom");

foreach (var country in Enum.GetValues<Country>())
    foreach (var cat in Enum.GetValues<Category>())
    {
        var g = Guidance.For(country, cat);
        Check(g.En.Length > 0 && g.Fr.Length > 0 && g.Links.Count > 0 && g.Links.All(l => l.Url.StartsWith("https://")), $"guide {country} {cat}");
        foreach (var kind in Enum.GetValues<LetterKind>())
            Check(Letters.Build(New(country, cat), profile, kind, D(2027, 1, 1)).Contains("Acme"), $"letter {country} {cat} {kind}");
    }

Check(Letters.Build(fr, profile, LetterKind.Complaint, D(2027, 3, 1)).Contains("1er mars 2027"), "French first of month");

var ics = Calendar.Event(Guid.Empty, new Deadline(DeadlineKind.FollowUp, D(2027, 1, 31)), "Chase Acme, Ltd", new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));
Check(ics.Contains("DTEND;VALUE=DATE:20270201") && ics.Contains("Acme\\, Ltd"), "calendar file");

var root = Directory.CreateTempSubdirectory().FullName;
var store = new CaseStore(Path.Combine(root, "data"));
var c = New(Country.France, Category.Purchase);
store.Data.Cases.Add(c);
var ev = await store.AddEvidenceAsync(c, "../../bill.PDF", new MemoryStream("abc"u8.ToArray()), D(2027, 1, 1));
Check(ev.FileName == "bill.PDF" && ev.StoredName.EndsWith(".pdf") && ev.Size == 3, "evidence name sanitised");
Check(ev.Sha256 == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "sha256");
var tooBig = false;
try { await store.AddEvidenceAsync(c, "big.bin", new MemoryStream(new byte[CaseStore.MaxFileBytes + 1]), D(2027, 1, 1)); }
catch (InvalidDataException) { tooBig = true; }
Check(tooBig && c.Files.Count == 1, "size limit");
var reloaded = new CaseStore(Path.Combine(root, "data"));
Check(reloaded.Find(c.Id)?.Files.Count == 1 && reloaded.Find(c.Id)!.Amount == 900m, "reload");
var zipPath = store.ExportCase(c, Path.Combine(root, "out"), D(2027, 1, 2));
using (var zip = ZipFile.OpenRead(zipPath))
    Check(zip.Entries.Select(e => e.FullName).Order().SequenceEqual(new[] { "evidence/01-bill.PDF", "summary.txt", "timeline.txt" }), "export");
await store.DeleteCaseAsync(c);
Check(store.Data.Cases.Count == 0 && !File.Exists(store.PathOf(c, ev)), "delete case");
File.WriteAllText(Path.Combine(root, "data", "data.json"), "{broken");
var damaged = new CaseStore(Path.Combine(root, "data"));
Check(damaged.RecoveredFromDamage && Directory.GetFiles(Path.Combine(root, "data"), "data.damaged.*").Length == 1, "damaged file kept");
await damaged.DeleteEverythingAsync();
Check(Directory.GetFiles(Path.Combine(root, "data"), "data.damaged.*").Length == 0, "delete everything");
Directory.Delete(root, true);

Console.WriteLine($"{passed} passed, {failed} failed");
return failed;
