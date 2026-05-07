# SaaraMTrack — Fix Checklist

> Work through this list **top to bottom**. Each item is designed to be completable in one sitting.
> Check off items as you go. Items marked 🔒 are things we agreed to **keep as-is**.

---

## 🔒 KEEP AS-IS (Do Not Touch)

These are well-built and should remain unchanged:

- [x] 🔒 GST tax calculation engine (CGST/SGST/IGST inter/intra-state logic)
- [x] 🔒 DocumentSequenceHelper — fiscal year numbering with row-level locking
- [x] 🔒 Soft delete pattern (`IsActive = 0`) across all entities
- [x] 🔒 UserLogHelper — audit trail with IP address tracking
- [x] 🔒 Password auto-upgrade from plain text to hashed on login
- [x] 🔒 CanDealerAccessLead — ownership + ActivityUsers participation check
- [x] 🔒 PDF receipt generation with iTextSharp (layout is professional)
- [x] 🔒 AI/Ollama integration with SHA256 prompt caching
- [x] 🔒 Tech stack: ASP.NET MVC 5 + ADO.NET + SQL Server + Bootstrap 5
- [x] 🔒 Monolith architecture (correct for your scale, don't split)
- [x] 🔒 SQL Server Management Studio 22 for database management
- [x] 🔒 Existing mobile responsive work (card views, pagination, header)

---

## PHASE 0 — CRITICAL BUGS (Fix Today)

> These are live bugs or security holes. Do them first.

### 0.1 Fix GroupController Edit SQL Typo
- **File**: `Controllers/GroupController.cs` ~line 138
- **Bug**: SQL has `@GourpName` (typo) but parameter added is `@GroupNAme`
- **Fix**: Change SQL to use `@GroupName` and match the parameter name exactly
- **Time**: 5 minutes
- [ ] Fixed

### 0.2 Change All DELETE Actions from GET to POST
- **Why**: GET-based deletes can be triggered by link prefetchers, browser extensions, or CSRF attacks
- **Files to fix**:
  - [ ] `LeadController.Delete` — wrap in `[HttpPost]`, change links to form submissions
  - [ ] `AreaController.Delete`
  - [ ] `GroupController.Delete`
  - [ ] `ProductController.Delete`
  - [ ] `ProductFamilyController.Delete`
  - [ ] `ActivityController.Delete`
  - [ ] `TransactionController.Delete`
  - [ ] `UserController.Delete`
- **Pattern**: Change `<a href="/Lead/Delete/@id">` to a small `<form method="post">` with a confirm dialog
- **Time**: 1-2 hours

### 0.3 Add Anti-Forgery Tokens to All POST Forms
- **Why**: Prevents cross-site request forgery attacks
- **How**: Add `[ValidateAntiForgeryToken]` attribute on every `[HttpPost]` action, and `@Html.AntiForgeryToken()` inside every `<form>` tag
- **Files**: All controllers with POST actions
  - [ ] AccountController (Login, ChangePassword, ForgotPassword)
  - [ ] LeadController (Create, Edit)
  - [ ] ActivityController (Create, Edit)
  - [ ] TransactionController (Create, Edit)
  - [ ] AreaController (Create, Edit)
  - [ ] GroupController (Create, Edit)
  - [ ] ProductController (Create, Edit)
  - [ ] ProductFamilyController (Create, Edit)
  - [ ] UserController (Create, Edit)
  - [ ] ProfileController (already done ✅)
  - [ ] CompanySettingsController (already done ✅)
- **Time**: 1-2 hours

### 0.4 Add File Upload Validation
- **File**: `Controllers/ActivityController.cs` (file upload section)
- **Add**:
  - [ ] Whitelist allowed extensions: `.jpg`, `.jpeg`, `.png`, `.gif`, `.pdf`, `.doc`, `.docx`
  - [ ] Add max file size check (e.g., 5MB per file)
  - [ ] Add `maxRequestLength` to Web.config: `<httpRuntime maxRequestLength="20480" />` (20MB total)
- **Time**: 30 minutes

### 0.5 Remove `user-scalable=no` from Viewport
- **File**: `Views/Shared/_Layout.cshtml` line 5
- **Change**: `maximum-scale=1.0, user-scalable=no` → remove both attributes
- **Why**: Blocks accessibility (pinch-to-zoom disabled)
- **Time**: 1 minute
- [ ] Fixed

---

## PHASE 1 — ROLE SIMPLIFICATION (1-2 days)

> Merge Dealer + Normal into Staff. Add Department field.

### 1.1 Database Changes
Run these in SSMS 22:

```sql
-- Add Department column to Users
ALTER TABLE Users ADD Department NVARCHAR(50) DEFAULT 'Sales';

-- Add AssignedTo column to Leads
ALTER TABLE Leads ADD AssignedTo INT NULL;
ALTER TABLE Leads ADD FOREIGN KEY (AssignedTo) REFERENCES Users(UserId);

-- Update existing Dealer users (type 3) to Staff (type 3 stays, just rename conceptually)
-- Update existing Normal users (type 4) to type 3
UPDATE Users SET UserType = '3' WHERE UserType = '4';

-- Set Department for existing users based on what you know about them
-- UPDATE Users SET Department = 'Tech' WHERE UserId IN (...);
-- UPDATE Users SET Department = 'Sales' WHERE UserId IN (...);
```

- [ ] Department column added
- [ ] AssignedTo column added
- [ ] Existing type 4 users merged to type 3
- [ ] Department values set for all users

### 1.2 Update User Model
- **File**: `Models/User.cs`
- **Add**: `public string Department { get; set; }` property
- [ ] Done

### 1.3 Update Role Names in Layout
- **File**: `Views/Shared/_Layout.cshtml` (lines 17-24)
- **Change** the switch statement:
  ```csharp
  case 1: roleName = "Admin"; break;
  case 2: roleName = "Manager"; break;    // was "Supervisor"
  case 3: roleName = "Staff"; break;       // was "Dealer"
  // Remove case 4 entirely
  ```
- [ ] Done

### 1.4 Remove All `|| role == 4` Checks
- **Search entire solution** for `role == 4` or `CurrentRole == 4` or `UserType == 4`
- **Replace** every `role == 3 || role == 4` with just `role == 3`
- **Files affected**: Every controller, _Layout.cshtml
- [ ] Done

### 1.5 Update User Create/Edit Forms
- **Add** Department dropdown (Sales, Tech, Support, Operations) to user creation form
- **Remove** option to select UserType = 4 from the dropdown
- [ ] Done

### 1.6 Update Lead Create/Edit to Include AssignedTo
- **File**: `Controllers/LeadController.cs` + corresponding views
- **Add** "Assign To" dropdown showing active Staff users
- **Auto-fill** with CreatedBy as default
- [ ] Done

### 1.7 Final Role Permission Matrix

After changes, permissions should be:

| Action | Admin (1) | Manager (2) | Staff (3) |
|---|---|---|---|
| View all leads | ✅ | ✅ | ❌ (own/assigned only) |
| Create leads | ✅ | ✅ | ✅ |
| Edit any lead | ✅ | ✅ | ❌ (own/assigned only) |
| Delete leads | ✅ | ✅ | ❌ |
| Activities CRUD | All | All | Own/assigned leads |
| Transactions CRUD | All | All | Own/assigned leads |
| Manage Areas/Groups/Products | ✅ | ✅ | ❌ |
| Manage Users | ✅ | ❌ | ❌ |
| Company Settings | ✅ | ❌ | ❌ |
| Reports | All data | All data | Own data only |

- [ ] Permission matrix verified in code

---

## PHASE 2 — DATA MODEL FIXES (2-3 days)

### 2.1 Add CurrentStatus to Leads Table
```sql
ALTER TABLE Leads ADD CurrentStatus NVARCHAR(50) DEFAULT 'New';

-- Backfill from latest activity
UPDATE L SET L.CurrentStatus = A.LeadStatus
FROM Leads L
OUTER APPLY (
    SELECT TOP 1 LeadStatus
    FROM Activities
    WHERE LeadId = L.LeadId AND IsActive = 1
    ORDER BY ActivityDate DESC, ActivityId DESC
) A
WHERE A.LeadStatus IS NOT NULL;
```
- **Then**: Update ActivityController.Create POST to also update `Leads.CurrentStatus`
- **Then**: Replace all `OUTER APPLY` queries with simple `L.CurrentStatus`
- **Files affected**: HomeController, LeadController, ActivityReportController, TransactionController
- [ ] Column added and backfilled
- [ ] ActivityController updates CurrentStatus on activity create
- [ ] All OUTER APPLY queries replaced

### 2.2 Add Missing Audit Fields
```sql
ALTER TABLE Leads ADD UpdatedBy INT NULL, UpdatedDate DATETIME NULL;
ALTER TABLE Activities ADD UpdatedBy INT NULL, UpdatedDate DATETIME NULL;
ALTER TABLE Transactions ADD UpdatedBy INT NULL, UpdatedDate DATETIME NULL;
```
- Update Edit actions to set these fields on save
- [ ] Done

### 2.3 Add LeadSource Field
```sql
ALTER TABLE Leads ADD LeadSource NVARCHAR(50) DEFAULT 'Direct';
-- Values: Direct, Referral, Website, Cold Call, Exhibition, Social Media, Other
```
- Add dropdown to Lead Create/Edit form
- [ ] Done

### 2.4 Add Database Indexes
```sql
CREATE INDEX IX_Activities_LeadId ON Activities(LeadId, IsActive) INCLUDE (ActivityDate, LeadStatus);
CREATE INDEX IX_Transactions_LeadId ON Transactions(LeadId, IsActive);
CREATE INDEX IX_Leads_CreatedBy ON Leads(CreatedBy, IsActive);
CREATE INDEX IX_Leads_AssignedTo ON Leads(AssignedTo, IsActive);
CREATE INDEX IX_Leads_CurrentStatus ON Leads(CurrentStatus, IsActive);
CREATE INDEX IX_ActivityUsers_UserId ON ActivityUsers(UserId);
CREATE INDEX IX_UserLogs_UserId ON UserLogs(UserId, TranDate);
```
- [ ] All indexes created in SSMS 22

---

## PHASE 3 — SECURITY HARDENING (1 day)

### 3.1 Upgrade Password Hashing to PBKDF2
- **File**: `Helpers/PasswordHelper.cs`
- **Replace** SHA256 with `Rfc2898DeriveBytes` (PBKDF2 with 100,000 iterations)
- **Keep** the auto-upgrade logic in AccountController — old SHA256 hashes will be upgraded on next login
- [ ] Done

### 3.2 Add Session Timeout
- **File**: `Web.config`
- **Add**: `<sessionState timeout="30" />` inside `<system.web>`
- **Add**: Session check at top of _Layout.cshtml — if expired, redirect to login
- [ ] Done

### 3.3 Add Session Fixation Protection
- **File**: `AccountController.cs` Login POST
- **Add**: `Session.Regenerate()` or `Session.Clear()` + `Session.Abandon()` before setting new session values after successful login
- [ ] Done

---

## PHASE 4 — CODE CLEANUP (2-3 days)

### 4.1 Delete Dead Code and Misplaced Files
- [ ] Delete `Views/ForgotPasswordViewModel/` directory (misnamed)
- [ ] Remove commented-out connection strings in AreaController, GroupController, ProductFamilyController
- [ ] Remove unused `using` statements (`X509Certificates`, `WebControls.WebParts`, etc.)
- [ ] Remove `GetLeadDiscountPercent()` from TransactionController if the column doesn't exist

### 4.2 Extract Shared Helper Methods
Create `Helpers/DropdownHelper.cs`:
- [ ] `LoadAreas()` — used by LeadController, ActivityReportController
- [ ] `LoadProducts()` — used by LeadController, TransactionController, ActivityReportController
- [ ] `LoadUsers()` — used by ActivityController, ActivityReportController
- [ ] `LoadGroups()` — used by UserController, ActivityReportController
- [ ] `LoadLeadStatuses()` — single source of truth for all status strings

### 4.3 Extract CanDealerAccessLead to Shared Helper
- **Currently duplicated in**: LeadController, ActivityController, TransactionController
- **Move to**: `Helpers/LeadAccessHelper.cs` as static method
- [ ] Done

### 4.4 Create Status Constants Class
```csharp
public static class LeadStatuses
{
    public const string New = "New";
    public const string Cold = "Lead-Cold";
    public const string Warm = "Lead-Warm";
    public const string Hot = "Lead-Hot(Demo Pending)";
    // ... etc
    
    public static List<string> All => new List<string> { New, Cold, Warm, ... };
}
```
- Replace all hardcoded status strings across controllers and views
- [ ] Done

---

## PHASE 5 — UX IMPROVEMENTS (3-5 days)

### 5.1 Add Global Lead Search
- Add search input in top bar or lead index page
- Search by: LeadName, BusinessName, ContactPerson, MobileNumber, EmailId
- **Priority**: This is the #1 most impactful UX improvement
- [ ] Done

### 5.2 Add Loading Spinners / Disable on Submit
- Prevent double-click form submissions
- Add `disabled` + spinner to submit buttons on click
- Small JS snippet in `dashboard.js`
- [ ] Done

### 5.3 Add Confirmation Dialogs on Delete
- Now that deletes are POST (Phase 0.2), add a confirmation modal
- [ ] Done

### 5.4 Add Breadcrumbs
- Show navigation trail: `Home > Leads > ABC Corp > Activities > New Activity`
- Add to `_Layout.cshtml` or per-page
- [ ] Done

### 5.5 Add Empty States
- When no leads/activities/transactions exist, show friendly "No data yet" message with a CTA button
- [ ] Done

### 5.6 Highlight Overdue Follow-ups on Dashboard
- Compare `NextActionDate` with today
- Show count of overdue items + red badge
- This makes the existing `NextActionDate` field actually useful
- [ ] Done

### 5.7 Add Success Toast Notifications
- After create/edit/delete operations, show a toast message instead of relying on TempData + page reload
- [ ] Done

---

## PHASE 6 — REPORTING IMPROVEMENTS (2-3 days)

### 6.1 Add Department Filter to Activity Report
- Since we added Department to Users, allow filtering by it
- [ ] Done

### 6.2 Add Dashboard Date Range Filter
- Let users pick "This Week / This Month / This Quarter / Custom"
- Currently hardcoded to current month
- [ ] Done

### 6.3 Add Lead Aging Report
- Show leads stuck in same status for 15/30/60+ days
- Simple query: `DATEDIFF(DAY, last activity date, GETDATE())`
- [ ] Done

### 6.4 Replace GridView Excel Export
- Replace `System.Web.UI.WebControls.GridView` with ClosedXML or EPPlus
- Current approach generates HTML-masquerading-as-Excel (shows warning in modern Excel)
- [ ] Done

---

## PHASE 7 — FUTURE FEATURES (When Ready)

These are not urgent. Tackle when Phases 0-6 are done:

- [ ] Pipeline/Kanban view for leads
- [ ] Bulk operations (multi-select + assign/status change)
- [ ] CSV lead import
- [ ] Email notifications for overdue follow-ups
- [ ] Lead duplicate detection on create
- [ ] Contact history timeline (unified view of activities + transactions)
- [ ] Lost/Won lead tracking with close reason
- [ ] Custom fields on leads
- [ ] API layer for future mobile app

---

## Progress Tracker

| Phase | Items | Status |
|---|---|---|
| 🔒 Keep As-Is | 12 items | ✅ Confirmed |
| P0 — Critical Bugs | 5 items | ⬜ Not started |
| P1 — Role Simplification | 7 items | ⬜ Not started |
| P2 — Data Model Fixes | 4 items | ⬜ Not started |
| P3 — Security Hardening | 3 items | ⬜ Not started |
| P4 — Code Cleanup | 4 items | ⬜ Not started |
| P5 — UX Improvements | 7 items | ⬜ Not started |
| P6 — Reporting | 4 items | ⬜ Not started |
| P7 — Future Features | 9 items | ⬜ Backlog |
