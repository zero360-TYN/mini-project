# Honkai Star Food (mini-project)

An ASP.NET Core MVC food-ordering demo for Kuala Lumpur. Customers can browse
the menu, manage addresses, order with cash or Stripe, track a delivery, and
review dishes. Administrators manage orders, drivers, categories, menu items,
and reviews from `/Admin`.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) or newer
- Optional: a Google Maps API key and a Stripe test account

## Run locally

```powershell
# From the repository root
dotnet run --project mini-project/mini-project.csproj
```

The HTTP profile uses `http://localhost:5200`; the HTTPS profile uses
`https://localhost:7045`. EF Core migrations are applied automatically on
startup, so a fresh clone creates `mini-project/app.db` on first run. The
database path is resolved from the app's content root, not from the process
working directory, so every launch method uses the same file.

SQLite also writes statement journals and sort spills to the OS temp directory.
If that directory is not writable for the process (sandboxed shells, locked-down
service accounts, some CI images), a checkout fails with
`SQLite Error 14: unable to open database file`. On startup the app probes the
temp directory and, when it is unusable, redirects SQLite's temporary files to
`mini-project/App_Data/temp` (git-ignored).

## 1. Administrator account

The database initialization creates one built-in administrator automatically.
The check runs after migrations on every startup and is idempotent: if the
e-mail already exists it is reused and promoted to the `Admin` role, so no
duplicate account is inserted.

| Field | Value |
| --- | --- |
| E-mail | `admin@honkai.food.local` |
| Password | `admin@1234` |
| Role | `Admin` |
| Admin area | `/Admin` (after logging in at `/Account/Login`) |

The account is defined in
`mini-project/Data/AdminAccountInitializer.cs`. Its password is only written
when the account is first created; if the account already exists, startup does
not overwrite a password that has since been changed. To recreate it from
scratch, stop the app, delete `mini-project/app.db`, and start again.

> These credentials are for local development. Do not expose this app publicly
> with the default administrator password.

## 2. `mini-project/appsettings.json` configuration

Three sections must be configured for the related features to work. Keep
placeholders in the committed file and put real credentials in user-secrets or
environment variables.

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "Google": {
    "ApiKey": "YOUR_GOOGLE_MAPS_API_KEY"
  },
  "AllowedHosts": "*",
  "Stripe": {
    "SecretKey": "sk_test_YOUR_SECRET_KEY",
    "WebhookSecret": "whsec_YOUR_WEBHOOK_SECRET"
  },
  "EmailSettings": {
    "SenderEmail": "your.address@gmail.com",
    "SenderName": "Honkai Star Food",
    "AppPassword": "your_16_char_google_app_password",
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UseStartTls": true
  }
}
```

### Email (forgot / reset password OTP)

`AccountController` sends the 6-digit password-reset OTP through Gmail SMTP.
Configure these keys under `EmailSettings`:

| Key | Meaning |
| --- | --- |
| `SenderEmail` | Gmail address that sends the OTP |
| `AppPassword` | 16-character Google **App Password** (requires 2-Step Verification) |
| `SenderName` | Display name on the message (optional) |
| `Host` | SMTP host, default `smtp.gmail.com` |
| `Port` | SMTP port, default `587` (STARTTLS) |
| `UseStartTls` | `true` for port 587, `false` for implicit TLS on port 465 |

An ordinary Gmail password will not work. Create an App Password at
<https://myaccount.google.com/apppasswords>.

### Google Maps

`Google:ApiKey` is used by the address picker and the delivery-tracking map.
In the Google Cloud Console, enable the following APIs for the key:

- Maps JavaScript API
- Places API
- Directions API
- Geocoding API

Restrict the key to your site's HTTP referrers before sharing or deploying it.
The test page at `/Testing/MapTest` also uses this key.

### Stripe

Card checkout uses Stripe Checkout. Configure:

| Key | Meaning |
| --- | --- |
| `Stripe:SecretKey` | Stripe secret key (`sk_test_...` for test mode) |
| `Stripe:WebhookSecret` | Signing secret (`whsec_...`) for the webhook endpoint |

The optional webhook endpoint is `POST /Payment/Webhook` (for example
`https://your-host/Payment/Webhook`). Subscribe it to
`checkout.session.completed` and
`checkout.session.async_payment_succeeded`. If `WebhookSecret` is empty the
endpoint returns 404; the browser success page still verifies the Checkout
Session, so test payments also work without a webhook.

### Override secrets without editing the file

Prefer environment variables for local credentials:

```powershell
$env:EmailSettings__SenderEmail = "you@gmail.com"
$env:EmailSettings__AppPassword = "your-16-char-app-password"
$env:Google__ApiKey             = "your-google-maps-key"
$env:Stripe__SecretKey          = "sk_test_..."
$env:Stripe__WebhookSecret      = "whsec_..."
```

User-secrets work too:

```powershell
dotnet user-secrets init --project mini-project
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project mini-project
```

Never commit real API keys, SMTP credentials, or Stripe secrets.

## Optional demo data

Fill every business table with reproducible fake data:

```powershell
dotnet run --project mini-project/mini-project.csproj -- --seed --reset
```

`--reset` clears the existing rows first; omit it on an empty database. Add
`--random-seed 12345` to repeat the generated names and order mix. Stop any
running instance first because SQLite needs exclusive access.

- Seeded customers use the password `Seed@12345`.
- The seeded administrator is still `admin@honkai.food.local` / `admin@1234`;
  there is exactly one admin account, not one per seed run.
- The seeder is an explicit developer command and never inserts business data
  during normal application startup.
