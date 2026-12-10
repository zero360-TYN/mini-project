# mini-project

ASP.NET Core MVC food-ordering demo (Honkai Star Food).

## Run locally

```powershell
dotnet run --project mini-project/mini-project.csproj
```

The app applies pending EF Core migrations automatically at startup, so tables
added by later migrations (such as `PasswordResetOtps`) are created without
running the seeder. The local database lives at `mini-project/app.db`.

To fill the database with demo data:

```powershell
dotnet run --project mini-project/mini-project.csproj -- --seed
```

## Password-reset email (OTP)

`Forgot / Reset password` sends a 6-digit OTP through Gmail SMTP. Configure the
following keys under `EmailSettings`:

| Key | Meaning |
| --- | --- |
| `SenderEmail` | Gmail address that sends the OTP |
| `AppPassword` | 16-character Google **App Password** (requires 2-Step Verification) |
| `SenderName` | Display name (optional) |
| `Host` | SMTP host, default `smtp.gmail.com` |
| `Port` | SMTP port, default `587` (STARTTLS) |
| `UseStartTls` | `true` for port 587, `false` for implicit TLS on port 465 |

You can edit `mini-project/appsettings.json`, but do not commit real
credentials. Prefer environment variables:

```powershell
$env:EmailSettings__SenderEmail = "you@gmail.com"
$env:EmailSettings__AppPassword = "your-16-char-app-password"
```

An ordinary Gmail password will not work: create an App Password at
<https://myaccount.google.com/apppasswords>.
