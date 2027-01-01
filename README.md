# ResolveIt 1.0
Organise a consumer complaint (France, UK): evidence, letters, dates, escalation links. Data stays on the device.

| Folder | What | Status |
|---|---|---|
| `src/ResolveIt.Core` | Cases, deadlines, letters, guidance, storage | Compiled and tested |
| `src/ResolveIt.UI` | All screens (Blazor) | Compiled and tried in a desktop browser |
| `preview/ResolveIt.Preview` | Run the screens in a browser | Used for testing |
| `src/ResolveIt.Mobile` | .NET MAUI shell for Android and iOS | **Not yet compiled** |
| `docs` | Release checklist, privacy policy, store text, graphics | Drafts |

```
dotnet run --project tests/ResolveIt.Tests
ASPNETCORE_ENVIRONMENT=Development dotnet run --project preview/ResolveIt.Preview
```
See `docs/RELEASE.md` before publishing.

## Not in version 1
AI drafting, automatic sending, cloud sync or restore, push notifications (reminders go to the phone calendar), countries beyond France and the UK.
