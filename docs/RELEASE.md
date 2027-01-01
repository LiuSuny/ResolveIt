# Release checklist

## 0. Change these first
- `ApplicationId` is provisionally `com.liusuny.resolveit`, derived from the repository owner. Confirm it is available and registered for both stores before the first upload; it is permanent after upload.
- Contact email: `AppState.ContactEmail` in `src/ResolveIt.UI/Services.cs` and in `docs/privacy-policy.html`
- Publisher name, address and date in the privacy policy, then host it at a public https URL

## 1. First compile (not yet done)
Windows with Visual Studio 2026 (".NET Multi-platform App UI" workload), or push to GitHub and run the `build` workflow.
Fix any build errors, then install on a real Android phone.

## 2. Test on real devices
- Add a photo from the camera and a PDF
- Share a letter, an evidence file, a calendar reminder and a case zip; open each
- Android back button on every screen, including exiting from Home (Android 16), dark mode
- Nothing hidden under the status bar or home indicator
- Large text, French language
- Kill and reopen: data still there. "Delete all my data" empties it.
- iPad share sheet

## 3. Google Play
1. Developer account. A new personal account needs a closed test with 12 testers for 14 days before production.
2. Create and safely back up a keystore: `keytool -genkeypair -v -keystore resolveit.keystore -alias resolveit -keyalg RSA -keysize 2048 -validity 10000`
3. Build:
   `dotnet publish src/ResolveIt.Mobile -f net10.0-android -c Release -p:AndroidKeyStore=true -p:AndroidSigningKeyStore=<full path> -p:AndroidSigningKeyAlias=resolveit -p:AndroidSigningKeyPass=env:KEY_PASS -p:AndroidSigningStorePass=env:STORE_PASS`
4. Upload the signed `.aab`, fill in listing, data safety and content rating. Check Play's current target API requirement.

## 4. Apple App Store
Needs a Mac with current Xcode and a paid Apple Developer account.
1. Create the App ID, distribution certificate and App Store provisioning profile.
2. `dotnet publish src/ResolveIt.Mobile -f net10.0-ios -c Release -p:ArchiveOnBuild=true -p:RuntimeIdentifier=ios-arm64 -p:CodesignKey="<certificate>" -p:CodesignProvision="<profile>"`
3. Upload the `.ipa` with Transporter, test in TestFlight, add screenshots and privacy answers, submit.

## 5. Before public launch
- Have a consumer-law adviser in France and the UK review `Guidance.cs` and `Letters.cs`
- Click every link in the app
- Re-check rules regularly and update `Guidance.CheckedOn`
