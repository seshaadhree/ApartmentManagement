# MangalRam — initial test checklist

Use a separate Spark project and fictitious flat/user records. Do not use production credentials or transfer real money during the accounting tests.

## Setup and Android
- [ ] Firebase rules published in test project; Auth email/password enabled.
- [ ] GitHub rules workflow passes; C# ledger tests and Android build pass.
- [ ] Install APK; start app; blank config displays setup error, configured app signs in.
- [ ] Switch Tamil/English from login and every module; check text fits Android, especially Tamil.
- [ ] App uses actual Firebase project and no billing-only storage/functions.

## Security
- [ ] Wrong password denied. Unknown Auth-only account denied all apartment data.
- [ ] Admin creates two flats, one Treasurer, two Residents on different flats.
- [ ] Resident cannot read other flat, expenses, users, UTR from other flat or private summary links.
- [ ] Treasurer cannot edit UPI address, users, or maintenance rates.
- [ ] Resident cannot create financial entries or approve requests; rules deny direct REST attempts.
- [ ] Disable a resident in Admin; existing signed-in session loses data access.
- [ ] Reset password from trusted admin utility and ensure old session is denied.
- [ ] Sign out and verify no data remains on screen.

## Dues and advances
- [ ] Flat A maintenance ₹1,500; flat B ₹1,200.
- [ ] Generate dues twice from two staff accounts; each flat has one document per month.
- [ ] Flat A receives ₹500, then ₹1,000: first partial, then paid.
- [ ] Flat A pays another ₹3,000: advance appears and available apartment balance grows only once.
- [ ] Generate subsequent month with a test flat's older start date; first due paid before second.
- [ ] Change fee; already generated due remains same. No duplicate income on allocation.

## Payments and cash flow
- [ ] Manual cash ₹500, manual bank transfer ₹1,000: correct account buckets.
- [ ] UPI claim from resident is pending with no income until approval.
- [ ] Approve after verified credit, correct date; payment entry and summary change together.
- [ ] Duplicate UPI reference rejected, no second income.
- [ ] Rejected claim does not affect balance.
- [ ] Add common EB ₹300 and maid salary ₹1,500; expense totals and bank/cash amounts correct.
- [ ] Enter opening cash/bank only once each; second opening entry rejected.
- [ ] Simulate interruption/timeout, refresh first before retry.
- [ ] Check receipt and exports; CSV opens correctly, JSON includes summary links.
- [ ] Verify displayed totals against independent hand-calculated test ledger.
