# AIT Employee Management System

One ASP.NET Core MVC application (.NET 10, SQL Server, Entity Framework Core) for employees,
leave requests, permission requests and their approvals.

## What it does

| Area | Who | What |
|---|---|---|
| Dashboard | Everyone | Own figures; managers also see their team, admins the whole company |
| My Leave / My Permissions | Everyone | Balance, own requests, apply, edit while pending, cancel |
| Leave Approvals / Permission Approvals | Managers, admins | Approve or decline (a reason is required to decline) |
| Leave Entry / Permission Entry | Admins | Every request; enter one on an employee's behalf (approved at once) |
| Employees | Admins | Add, view, edit, delete; a login and a welcome email are created for each new employee |
| Master Setup | Admins | Departments, Designations, Leave Types |
| Notifications | Everyone | Bell in the top bar: new requests for approvers, decisions for employees |
| My profile, Change password, Forgot password | Everyone | Own phone, address and photo; password by emailed one-time code |

Roles are checked on the server for every screen. An employee is an Admin, a Manager, both, or neither.

## Rules

- **Working week:** every Sunday is off. Saturdays alternate: 9 January 2027 is a working Saturday, 16 January is off, and so on (`WorkCalendar`).
- **Leave:** employees apply only for dates after today; days off are not counted; half days are supported; leaves cannot overlap;
  pending and approved days count against the balance. Yearly types are prorated from the month of joining, monthly types add up
  month by month, and a type with 0 days has no limit (`LeaveAllowance`).
- **Permission:** at most 2 hours per request and 2 hours in total per calendar month; working days only; may share a date with a leave.
- **Approval:** the employee's manager decides, or the admins when there is no manager. Only an admin can decline something already approved.
- **Admin entry:** may use past dates and is approved at once; overlap and limit rules still apply.

## Solution layout

| Project | Purpose |
|---|---|
| `src/AITEMS.Domain` | Entities and business rules (working-day calendar, leave day counting, allowances, request life cycle). No dependencies. |
| `src/AITEMS.Application` | Use cases (services behind interfaces) and the abstractions the other layers implement. |
| `src/AITEMS.Infrastructure` | EF Core database access, migrations, password hashing, email. |
| `src/AITEMS.Web` | MVC controllers, views, sign-in and role handling. |
| `tests/AITEMS.Tests` | Automated tests for the rules, run against a real SQL engine (SQLite, in memory). |
| `database/schema.sql` | Idempotent script that creates the database schema (generated from the migrations). |

## Run locally

1. Copy `src/AITEMS.Web/appsettings.Local.json.example` to `appsettings.Local.json` and set the first admin's user name and password. This file is git-ignored.
2. `dotnet run --project src/AITEMS.Web --launch-profile https`
3. Open https://localhost:7180

In Development the app creates the `AITEMS` database on LocalDB, applies migrations and creates the first admin on start.

## Sample data

Set `Seed:SampleData:Enabled` to `true` and `Seed:SampleData:Password` to a password of your choice (in `appsettings.Local.json`).
On the next start the app creates a sample company: 3 departments, 8 designations, 3 leave types, 7 employees (two of them managers),
and leave and permission requests in every state, dated around today. All sample employees sign in with that one password;
their user names are `firstname.lastname@aitems.local` (for example `meena.iyer@aitems.local`).

The setting is an on/off switch, applied each time the app starts (only together with `Database:InitialiseOnStartup`):

- **`true`** creates the sample company if it is not there. Your own records are never changed.
- **`false`** removes the sample company if it is there: the seven sample employees, their logins, requests and notifications,
  and the sample departments, designations and leave types that nothing else uses. Anything you added yourself stays; an employee of
  yours who reported to a sample manager is left without a manager. Work done as a sample employee is removed with them.
  Turning it on again creates a fresh sample company.
The data itself is listed in `src/AITEMS.Infrastructure/Persistence/Seeding/SampleData.cs`.

## Email

Four emails are sent: the welcome email with a temporary password, the forgot-password code, a "new request" email to the manager and the admins when an employee applies for leave or a permission, and a decision email to the employee when it is approved or declined.
Set `Email:Host`, `Email:Port`, `Email:UserName`, `Email:Password` and `Email:FromAddress` (in `appsettings.Local.json` or as
environment variables such as `Email__Host`) to send through an SMTP server. While `Email:Host` is empty, each message is saved
as an `.eml` file under `src/AITEMS.Web/App_Data/outbox` instead.

## Export

The six leave and permission lists (My Leave, Leave Approvals, Leave Entry and the three permission ones) have an
**Export** button that downloads the list as Excel (.xlsx) or PDF. The file follows the status filter and the search
text on the page, and each person can only export what they are allowed to see.

- The same lists have **From** and **To** date boxes. A leave is kept when any of its days falls inside the dates.
- Every file starts with the company banner, `wwwroot/img/logo.png` (the logo with the company name). Replace that
  picture to change it; without it the files are written with no banner.
- Excel is written directly (a workbook is a zip of XML), with no library.
- PDF uses PDFsharp-MigraDoc, **pinned to 6.2.4 on purpose**: that line is MIT licensed, while 6.5 and later are AGPL
  and need a paid licence key. Do not raise the version without checking the licence.
- PDF fonts come from Windows. On a Linux server a font resolver must be registered (see the PDFsharp documentation).

## Deploying

- Set `ConnectionStrings:Default` for the server's SQL Server database.
- Create the schema with `database/schema.sql`, or set `Database:InitialiseOnStartup` to `true` once so the app applies the migrations and creates the first admin from `Seed:Admin`.
- Give the app write access to `wwwroot/uploads` (profile photos).
- Keep secrets (connection string, SMTP password, first admin password) in environment variables or `appsettings.Local.json`, never in git.

## Tests

`dotnet test`
