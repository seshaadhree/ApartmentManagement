# MangalRam — Apartment Management for Android

**Version 1.0.0 source project** · English / தமிழ் · Single apartment · 10 flats initially

The app uses .NET MAUI (C#) and Firebase Authentication + Cloud Firestore on the Spark plan. It does not require a separate web API, MySQL server, paid SMS service, Cloud Functions or Firebase Storage.

## 1. Set up Firebase (one time)

Use a new **test** Firebase project first; never deploy untested security rules to a live financial database.

1. Visit https://console.firebase.google.com and create a project, e.g. `mangalram-apartment`. Your actual project ID may differ. Keep the **Spark** plan. Google Analytics is optional.
2. Build → **Authentication** → Get started → Sign-in method → enable **Email/Password** (not email link and not phone/SMS).
3. Build → **Firestore Database** → Create database → choose Standard edition and **Production mode**. Pick an available region close to your users, such as Mumbai if offered. The region cannot be changed in place.
4. Firestore → **Rules** → replace the entire editor content with the included `firebase/firestore.rules` → **Publish**. Do not use open test rules.
5. Go to Project settings → General. Copy your **Project ID** and **Web API Key**. If there is no API key displayed, register a Web app there and use its `apiKey` / `projectId`. You do not need to enable Firebase Hosting.
6. Edit this file in the source project:

   `MangalRam/Resources/Raw/firebase-config.json`

   Example (replace both placeholders with your values):

   ```json
   {
     "projectId": "YOUR_FIREBASE_PROJECT_ID",
     "apiKey": "YOUR_FIREBASE_WEB_API_KEY"
   }
   ```

   This is the public Firebase client configuration, not a service-account key. Never include a Firebase Admin SDK service-account JSON, private key or administrator password in your APK, repository, or chat.

### Create the first administrator (easiest: Firebase Console)

Choose your own real mobile number and privately chosen strong password. Replace the example below with your actual values.

1. Authentication → Users → Add user. Enter `YOUR10DIGITMOBILE@mangalram.example` as the email and choose a password (8 or more characters).
2. Copy the newly created user's **UID**.
3. Firestore Database → Data → Start collection. Collection ID: `users`.
4. Set document ID to the exact Authentication UID (do not auto-generate).
5. Add these fields. Use the indicated Firestore data types, not JSON strings for booleans or the timestamp.

| Field | Type | Value |
|---|---|---|
| phone | string | Your 10-digit Indian number, without +91 |
| name | string | Your name |
| role | string | Admin |
| flatId | string | Empty string initially |
| active | boolean | true |
| createdBy | string | trusted-bootstrap |
| createdAt | timestamp | Current date/time |
| validAfter | number | 0 |

Save the document. You can now log in to the APK with the 10-digit mobile number and password. The application maps the mobile number to the internal synthetic email; no email is sent and no SMS is required.

**Do not set up a real production account until the security tests are completed.**

### Trusted admin utility (recommended for recovery)

The app's Admin screen creates further accounts; it creates a Firebase Auth account and then an Admin-authorized user profile. Only that profile grants apartment data access. Firebase Spark's public email/password registration API cannot be made admin-only from the APK: someone could directly create an unprivileged Auth account or squat a synthetic email. They cannot obtain apartment access unless an Admin creates an active profile. This is a limitation of the no-server architecture.

Use the included local utility to create the first user instead of the manual console steps, or to reset a password or replace an unlinked account. Run these commands only on your trusted administrator PC, never from Android or GitHub Actions:

```powershell
py -m pip install -r tools/requirements.txt
py tools/firebase_admin_tool.py --credential "C:\\secure\\mangalram-admin.json" --project YOUR_PROJECT_ID create YOUR10DIGITMOBILE "Your Name" --role Admin
py tools/firebase_admin_tool.py --credential "C:\\secure\\mangalram-admin.json" --project YOUR_PROJECT_ID reset-password YOUR10DIGITMOBILE
```

The tool asks for a password without printing it. The credential is downloaded in Firebase Project settings → Service accounts → Generate new private key. Protect it outside the repo and do not upload it to GitHub. Use a least-privileged dedicated admin credential in a production deployment where possible.

If user creation was interrupted after Auth registration, inspect the UID/profile in Firebase Console. Only for a verified **unlinked** account, use `replace-unlinked MOBILE "Name" --role Resident --flat A101`. It deletes the old unlinked Auth user and creates a fresh UID/password, preventing someone with the old synthetic account from inheriting a new profile. It refuses to replace any account with an existing profile. Password reset invalidates old app sessions through `validAfter`. A synthetic email cannot receive a normal password-reset email.

## 2. Generate the APK (recommended: GitHub Actions)

1. Extract this ZIP. Create a new GitHub repository for MangalRam.
2. Upload/push the files **inside** the MangalRam folder, including the hidden `.github` directory. Your repository root must contain `MangalRam/MangalRam.csproj`, `firebase.json`, `README.md`, and `.github/workflows/android.yml`.
3. Either commit your public client Firebase config from step 1, or in GitHub Settings → Secrets and variables → Actions → **Variables**, add `FIREBASE_PROJECT_ID` and `FIREBASE_API_KEY`. The workflow injects these if both are provided.
4. Actions → **Build MangalRam Android APK** → Run workflow on your default branch. The workflow also runs when pushed to main.
5. After the run succeeds, download the artifact **MangalRam-Android-test**. Extract it and install the `*-Signed.apk` on your Android device. Allow installation from this source if Android asks.
6. Sign in using the administrator account you created.

The build workflow runs C# ledger arithmetic tests, installs .NET 10 / MAUI Android and JDK 21, and produces a debug-signed **test** APK. GitHub runner availability and free GitHub Actions allowance depend on your account. A test APK may have a different debug signing key on successive fresh runners, requiring uninstall/reinstall. The Firebase data remains in the cloud.

## 3. Build locally (optional)

This is a .NET 10 MAUI Android project. It targets Android 7.0+ (API 24). Use the .NET 10 SDK with Android MAUI workload, JDK 21, Android SDK, and VS 2026 or a compatible CLI/VS Code environment. Visual Studio 2022 is not the recommended IDE for this target.

```powershell
dotnet workload install maui-android
dotnet run --project tests/LedgerTests/LedgerTests.csproj
dotnet build MangalRam/MangalRam.csproj -f net10.0-android -c Debug -p:AndroidPackageFormats=apk
```

Set up your Android SDK via the Android tools / Microsoft's .NET MAUI installation documentation:
https://learn.microsoft.com/dotnet/maui/get-started/installation

For a permanent production APK, create a release signing keystore once, store it privately and use the same signing key for every later release. Increment ApplicationVersion for updates. Follow the official publish command-line instructions:
https://learn.microsoft.com/dotnet/maui/android/deployment/publish-cli

## 4. Configure the apartment in the app

1. **More → Flat management**: Add each of the actual 10 flat numbers, display names, monthly fees and initial due month. Nothing is seeded with invented flat numbers, residents, payment history, UPI IDs, or rupee amounts.
2. **More → User management**: Create the Treasurer and each Resident. Residents must be assigned to a flat; several resident accounts can share the same flat ledger. Admin/Treasurer can be assigned a flat optionally, but their primary interface is management.
3. **More → UPI settings**: Enter the association's verified UPI ID and account holder name. Test with a small real payment only after the rest of the app is tested.
4. **More → Other income / opening balance**: Record the opening cash and bank balances, once per account (two possible opening entries).
5. **More → Employees**: Add maid, security or other staff and their salary. When actually paid, use Record salary and enter the month in the description.
6. Add custom expense categories with English and Tamil labels as needed.
7. Change app language with the **தமிழ் / EN** header button. Language preference is stored on each device.

## 5. Financial workflow

- All monetary values are saved as integer paise, not floating-point values.
- Monthly dues are automatically generated on Admin/Treasurer login, and through **Maintenance → Generate dues**. A deterministic flat/month document ID prevents duplicate dues even when two staff users generate simultaneously.
- Generation backfills missed months from each active flat's first charge month, through the current IST month. Current dues may not appear until staff opens the app; there is no scheduled Cloud Function on Spark. Residents see an explanatory notice if this month is missing.
- Existing generated dues retain their original fee. Editing a monthly fee generates current dues first, so the changed fee applies to future ungenerated dues. An inactive flat is skipped; if it is reactivated, missing months since the configured start will be backfilled at the current fee. Do not use inactive status to waive maintenance.
- All valid maintenance payments (manual or approved UPI) apply to the oldest outstanding dues first. Overpayment becomes credit for subsequent monthly dues. Advance usage does not create another income transaction. Example: January ₹1,500 + February ₹1,500 + March ₹1,200 against ₹4,500 paid leaves ₹300 credit. Payments are allocated to recorded charges as of today, not reconstructed as historical month-end allocation.
- Cash, UPI and bank transfers are supported. UPI and bank transfers count in bank balance; no payment is automatically considered verified merely because the device opened a UPI app.
- Resident submits a UPI transaction reference and date. Treasurer verifies actual credit in the bank account, records the correct credit date, and approves or rejects. A deterministic UPI payment ID prevents a reference being credited twice in maintenance. Expenses are entered only after actual payment; common EB is an expense category with optional reference/bill number.
- A financial entry, private summary link, and public monthly summary totals are committed atomically. Approval also updates the payment request in the same commit. Security rules validate the exact accounting increment and require a new immutable transaction.
- Residents see only their assigned flat's dues and confirmed payments, their own UPI submissions, and shared monthly account summary. Public summaries contain no flat ID, transaction reference or individual entry ID.
- Monthly income excludes opening balance; monthly net movement includes opening balance entered. Total cash + bank = cumulative receipts minus cumulative expenses, including opening balances.
- Entries are immutable. Do not retry a timed-out manual entry blindly. Refresh lists first. This initial version does not implement corrections/reversals, refunds, cash-to-bank transfers, bank reconciliation, employee attendance, or overdue reminders; salaries are recorded manually rather than auto-posted. Have a qualified administrator review any incorrect production entries before changing them using a controlled maintenance process. Do not edit financial transactions directly in the console, since this would bypass rules and break summaries.

## 6. Reports and data export

- Flat-wise maintenance: month, charge, applied amount, outstanding and advance.
- Financial transaction ledger: ID, date, category, credit, debit, method, reference, note, created-by UID and server timestamp.
- Monthly account summary with cash/bank movements.
- Shareable text receipt for confirmed maintenance payments.
- Admin-only JSON export of app data, including historical receipts and private records, excluding Auth passwords. CSV opens in Excel or Google Sheets. Keep exported financial and resident data private. JSON is an application data export, not a managed restore or database export; it is not transactionally consistent across collections if somebody posts simultaneously, so ask staff to stop posting while creating it. Passwords are never exported.
- No paid cloud storage is used. Image/bill attachments, PDF/XLSX generation, push notifications, owner/tenant history, automatic password reset email and automatic bank integration are intentionally deferred.

## 7. Authorization and database

| Collection | Access |
|---|---|
| users | Admin manages; each user can read their own profile |
| flats | Admin manages; finance can read; resident reads assigned flat |
| dues | Finance creates; staff read all; residents own flat only |
| payments | Finance creates atomically; staff read all; residents own flat only |
| upiRequests | Assigned resident submits, reads own; finance approves/rejects |
| expenses / income | Finance only |
| employees | Finance only |
| categories | Admin manages, finance reads |
| summaries | All active authorized users read aggregate totals |
| summaryLinks | Finance only, coordinates atomic monthly accounting |
| settings/general | Admin writes; active authorized users read UPI destination |

Admin creates role profiles and controls activation. Treasurer records accounting/salaries but cannot change roles, per-flat fee or UPI destination. Resident cannot write finance collections. Secrets are never included in app binaries. Firebase ID tokens are kept in memory, refreshed when necessary, and discarded after sign-out or process exit. Network access is necessary for login and data operations; the REST client does not offer offline synchronization.

Spark is a free usage tier, not a contract promising permanent free service. Watch Firestore storage and daily read/write quotas in Firebase Console, and do not enable Blaze billing if you want cost to stay at zero. Usage is small for 10 flats, but long histories/full-report refreshes consume reads; watch usage as records grow. The application does not require routine keep-alive requests to prevent Supabase-style seven-day pausing.

## 8. Test before distributing

The current workspace does not contain .NET or the Firestore emulator, and no Firebase credentials were supplied. Source/config syntax checks were done, but **no live Android build, emulator security test, live Firebase or UPI test has been performed here**. Use the workflows included in this package to test before entering real apartment financial data.

- GitHub Actions: **Test Firebase security rules** runs actual Firestore emulator tests using dummy data, separate from the live Firebase project. Or run locally:
  ```bash
  npm install
  npm run test:rules
  ```
  Requires Node.js 22 and Java 21.
- GitHub Actions **Build MangalRam Android APK** runs the C# ledger tests and compiles the project.
- On a real Android device with a separate test Firebase project, complete `TEST_CHECKLIST.md`.
- Review the rules and test results before going live. Deploy rules independently using Firebase Console or your installed Firebase CLI.
