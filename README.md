# AcxiomCRM – Customer Relationship Management System

AcxiomCRM is a web-based Customer Relationship Management (CRM) application designed to manage customers, leads, sales opportunities, follow-ups and business activities. It provides separate login portals for administrators, managers and sales executives, with role-based access to business records, dashboards and reports.

## Features

- Separate login portals and role-based access control
- Customer management (create, view, update and delete records)
- Lead tracking, qualification and conversion into customers
- Sales opportunity and pipeline management
- Follow-up scheduling and activity tracking
- Interactive dashboards, sales reports and team performance insights
- Admin user management, team assignment and audit logs
- Secure authentication with ASP.NET Core Identity and CSRF protection

## Technology Stack

| Component | Technology |
| --- | --- |
| Frontend | HTML, CSS, JavaScript, Bootstrap |
| Data visualization | Chart.js |
| Backend | C#, ASP.NET Core 10 Web API |
| ORM | Entity Framework Core |
| Database | Microsoft SQL Server |
| Authentication | ASP.NET Core Identity |
| API testing | PowerShell |

## Project Structure

```text
AcxiomCRM/
├── Controllers/
│   ├── AccountController.cs
│   ├── ActivityController.cs
│   ├── AssignmentsController.cs
│   ├── ConversionController.cs
│   ├── CustomerController.cs
│   ├── FollowUpController.cs
│   ├── LeadController.cs
│   ├── OpportunityController.cs
│   ├── RecordsController.cs
│   ├── ReportsController.cs
│   └── UsersController.cs
├── Data/
│   └── CrmDb.cs
├── Database/
│   └── AcxiomCRM.sql
├── Models/
│   ├── Activity.cs
│   ├── Customer.cs
│   ├── FollowUp.cs
│   ├── Lead.cs
│   └── Opportunity.cs
├── obj/                         
│   ├── Debug/
│   ├── AcxiomCRM.csproj.nuget.dgspec.json
│   ├── AcxiomCRM.csproj.nuget.g.props
│   ├── AcxiomCRM.csproj.nuget.g.targets
│   ├── project.assets.json
│   └── project.nuget.cache
├── Properties/
│   └── launchSettings.json
├── Services/
│   ├── LeadWorkflow.cs
│   └── Scope.cs
├── wwwroot/
│   ├── admin-login.html
│   ├── app.js
│   ├── index.html
│   ├── manager-login.html
│   ├── sales-login.html
│   └── style.css
├── AcxiomCRM.csproj
├── appsettings.json
├── Program.cs
├── README.md
└── SmokeTest.ps1
```

- `Controllers/` – REST API endpoints and request handling.
- `Data/` – Database context and entity configuration.
- `Models/` – CRM entities and input models.
- `Services/` – Lead workflow and role-based record access.
- `wwwroot/` – Frontend pages, styling and API integration.
- `Properties/` – Local launch settings.
- `obj/` – Automatically generated NuGet restore and intermediate build files.

The tree reflects the local development folder. Generated `obj/` and `bin/` directories should not be committed to GitHub; .NET recreates them during restore and build.

## Installation and Setup

### Prerequisites

- .NET 10 SDK
- SQL Server Express (instance name: `SQLEXPRESS`)
- Visual Studio Code or Visual Studio
- PowerShell

### 1. Configure the database

Ensure the SQL Server service is running. The default connection string in `appsettings.json` uses Windows authentication:

```json
{
  "ConnectionStrings": {
    "CRM": "Server=localhost\\SQLEXPRESS;Database=AcxiomCRM;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

Update the connection string if using a different SQL Server instance. The database schema is created automatically on first startup. Existing databases are not automatically migrated.

### 2. Create the initial Admin account

For a fresh database only, open PowerShell in the folder containing `AcxiomCRM.csproj` and run:

```powershell
$env:Bootstrap__Email = "admin@example.org"
$secret = Read-Host "Initial admin password" -AsSecureString
$env:Bootstrap__Password = [System.Net.NetworkCredential]::new("", $secret).Password
```

Replace the example email with your own. Choose a strong password of at least eight characters containing uppercase and lowercase letters, a number and punctuation. The initial Admin is created only when the user table is empty. If an Admin account already exists, skip this step and reuse it.

### 3. Run the application

```powershell
dotnet dev-certs https --trust
dotnet restore
dotnet build
dotnet run
```

Open [https://localhost:7240/](https://localhost:7240/) in your browser. After the initial Admin has been created, remove the bootstrap environment variables from future launches. After stopping the server, run:

```powershell
Remove-Item Env:Bootstrap__Email, Env:Bootstrap__Password -ErrorAction SilentlyContinue
Remove-Variable secret -ErrorAction SilentlyContinue
```

## User Portals

| Role | Login URL | Permissions |
| --- | --- | --- |
| Admin | [Admin Login](https://localhost:7240/admin-login.html) | Manage all CRM records, users, roles, reports and audit logs |
| Manager | [Manager Login](https://localhost:7240/manager-login.html) | Manage own and direct reports' CRM records and view team reports |
| Sales Executive | [Sales Login](https://localhost:7240/sales-login.html) | Manage assigned CRM records and view personal reports |

Public registration is available only through the Sales Executive portal. Each portal validates the user's assigned role. Sign out before switching roles, or use separate browser profiles to test accounts simultaneously.

### Manager Account Setup

1. Register an account through the Sales Executive portal.
2. Sign in as Admin and navigate to **Users & roles**.
3. Click **Manage** for the newly registered account.
4. Change its role to **Manager**, keep **Active** checked and save.
5. Assign Sales Executives to the Manager using the **Manager** dropdown in their user settings.
6. Sign out and log in through the Manager portal using the registered email and password.

## Main API Endpoints

| Endpoint | Purpose |
| --- | --- |
| `/api/auth/register`, `/api/auth/login` | Registration and authentication |
| `/api/auth/me`, `/api/auth/logout` | Current user and logout |
| `/api/customers` | Customer management |
| `/api/leads` | Lead management |
| `/api/leads/{id}/convert` | Qualified lead conversion |
| `/api/opportunities` | Sales opportunity management |
| `/api/follow-ups` | Follow-up management |
| `/api/activities` | Activity tracking |
| `/api/dashboard` | Dashboard statistics |
| `/api/reports/pipeline` | Sales pipeline report |
| `/api/reports/user-activity` | User and team activity report |
| `/api/reports/audit` | Admin audit history |
| `/api/users` | Admin user and role management |

API write requests require a CSRF token from `/api/auth/csrf` sent as `X-CSRF-TOKEN` with the same session cookie. Refresh the token after authentication changes.

## Testing

With the application running, open a second PowerShell terminal in the project directory and execute:

```powershell
.\SmokeTest.ps1
```

The smoke test covers registration, login, role validation, authorization, customer creation and logout. It creates test records in the database. Manually verify Manager access, team assignment, and record isolation between different users.

## Frontend Development

Edit the HTML, CSS and JavaScript files in `wwwroot/`. For development with automatic change detection, use:

```powershell
dotnet watch run
```

Refresh the browser to view changes. The frontend uses the same origin as the ASP.NET Core API.
