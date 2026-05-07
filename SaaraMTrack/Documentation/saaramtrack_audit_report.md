# 🔍 SaaraMTrack — Deep System Audit Report

> **Auditor**: Senior SaaS Architect / PM / UX Auditor
> **Date**: 2026-05-06
> **Stack**: ASP.NET MVC 5 (.NET 4.7.2) · ADO.NET (raw SQL) · SQL Server · Bootstrap 5 · jQuery · iTextSharp

---

## 🧩 1. SYSTEM OVERVIEW ANALYSIS

### Architecture

| Layer | Technology | Verdict |
|---|---|---|
| Frontend | Razor Views + Bootstrap 5 + jQuery | ✅ Appropriate for scope |
| Backend | ASP.NET MVC 5, raw ADO.NET | ⚠️ Functional but fragile |
| Database | SQL Server (no ORM) | ⚠️ Direct SQL everywhere |
| Auth | Session-based, manual hashing | 🔴 No ASP.NET Identity |
| AI | Ollama (local LLM) integration | ✅ Nice differentiator |

### Verdict

The stack **makes sense for a small-team internal CRM** but is **under-engineered for production SaaS**. It was clearly built incrementally — features bolted on without refactoring the foundation.

**What's right:**
- Monolith is the correct choice at this scale — no microservices overhead
- Bootstrap 5 + jQuery is perfectly fine for a CRUD-heavy LOB app
- Server-rendered Razor avoids SPA complexity

**What's wrong:**
- **No ORM** — 100% raw ADO.NET means every controller is a 200–600 line God class mixing HTTP concerns with SQL queries. This is the single biggest architectural mistake.
- **No service/repository layer** — Controllers directly talk to the database. Zero separation of concerns.
- **No dependency injection** — Static helpers (`DbHelper`, `CompanySettingsHelper`) everywhere. Untestable.
- **No authentication framework** — Hand-rolled session auth with no CSRF protection (except on 2 endpoints), no session timeout, no anti-forgery tokens on most forms.

> [!CAUTION]
> The entire application has **zero unit tests** and is **structurally untestable** because all logic is embedded in controllers with static database calls.

---

## 📊 2. DATA MODEL & RELATIONSHIPS

### Entity Map

```mermaid
erDiagram
    Groups ||--o{ Users : has
    Users ||--o{ Leads : creates
    Users ||--o{ Activities : creates
    Areas ||--o{ Leads : in
    Products ||--o{ Leads : interested_in
    ProductFamilies ||--o{ Products : groups
    Leads ||--o{ Activities : has
    Leads ||--o{ Transactions : has
    Leads ||--o| LeadPricing : locked_price
    Leads ||--o| LeadDelivery : serial
    Activities ||--o{ ActivityUsers : involves
    Users ||--o{ ActivityUsers : participates
```

### Critical Issues

| Issue | Severity | Details |
|---|---|---|
| **LeadStatus is denormalized** | 🔴 High | Status lives on `Activities.LeadStatus`, not on `Leads`. Every query needs `OUTER APPLY (SELECT TOP 1 ...)` to get current status — this is a ticking performance bomb. |
| **No Lead source tracking** | 🔴 High | No `LeadSource` field (referral, website, cold call). Fundamental CRM data is missing. |
| **Schema drift** | ⚠️ Med | SQL schema file shows `LeadType`, `BusinessName`, `LeadStatus` on Leads table, but the C# model has `State`, `GSTIN`, `CompanyAddress` instead. Schema and code are out of sync. |
| **No `UpdatedBy`/`UpdatedDate`** | ⚠️ Med | Only `CreatedBy`/`CreatedDate` tracked. No audit trail for edits. |
| **`Images` as CSV string** | ⚠️ Med | `Activity.Images` stores filenames as comma-separated text. Should be a junction table. |
| **Single product per lead** | ⚠️ Med | `Leads.ProductId` allows only ONE product interest. Real leads often consider multiple products. |
| **`UserType` as magic int** | ⚠️ Med | `1=Admin, 2=Supervisor, 3=Dealer, 4=Normal` hardcoded everywhere. Should be an enum table or at minimum a constant class. |
| **No indexes documented** | ⚠️ Med | No evidence of indexes on `Activities.LeadId`, `Transactions.LeadId`, `Activities.CreatedDate`. |
| **`DiscountPercent` ghost field** | ⚠️ Med | `GetLeadDiscountPercent()` queries `Leads.DiscountPercent` but this field doesn't exist in the Lead model — dead code. |

### Recommendations

1. **Add `CurrentStatus` column to `Leads` table** — update it via trigger or in the Activity-create code. Kill all `OUTER APPLY` queries.
2. **Create a `LeadProducts` junction table** for multi-product interest.
3. **Add `LeadSource`, `UpdatedBy`, `UpdatedDate` columns**.
4. **Replace `Images` CSV with an `ActivityImages` table** (`ActivityId`, `FileName`, `UploadedOn`).
5. **Create a `LeadStatuses` lookup table** or enum — stop using free-text strings.

---

## 🔁 3. BUSINESS LOGIC VALIDATION

### Current Lifecycle

```
New → Lead-Cold → Lead-Warm → Lead-Hot (Demo Pending) → Demo Over
→ Demo Version Installed → Order → Implemented → Training → Will Pay
```

### Issues

| Problem | Impact |
|---|---|
| **No "Lost/Closed" status** | Leads can never be formally lost. They just go stale. No win/loss reporting. |
| **No "Rejected" or "Not Interested"** | Can't distinguish cold leads from explicitly rejected ones. |
| **Status is free-text** | Any user can type anything in `LeadStatus`. The dashboard bucketing code has a massive `if-else` chain to normalize (HomeController L240-281). |
| **Transactions allowed only after "Order"** | Good gate, BUT there's no mechanism to prevent status regression (e.g., going from "Implemented" back to "Lead-Cold"). |
| **No duplicate lead detection** | Users can create infinite leads with the same company name + phone number. |
| **Transaction delete doesn't recalculate** | Soft-deleting a transaction doesn't update `LeadPricing` or outstanding balances. Cached PDFs become stale. |
| **LeadPricing created on first transaction** | Pricing locks on first transaction but if that transaction is deleted, the locked pricing remains orphaned. |
| **"Will Pay" is confusing** | This status sits AFTER "Training" but before payment. It's not a standard CRM stage. |

### Recommended Lifecycle

```
New → Qualified → Demo Scheduled → Demo Completed → Proposal Sent
→ Negotiation → Won/Lost → Implemented → Paid
```

Add a `ClosedReason` field for Lost leads (budget, competitor, timing, etc.).

---

## 🔐 4. ROLE-BASED ACCESS CONTROL (RBAC)

### Current Roles

| UserType | Name | Actual Permissions |
|---|---|---|
| 1 | Admin | Full access, user management, company settings, forgot password reset |
| 2 | Supervisor | Area/Group/Product/PF CRUD, Activity reports, lead delete |
| 3 | Dealer | Own leads only, CRUD activities/transactions, reports (filtered) |
| 4 | Normal | Same as Dealer (identical permissions in code) |

### Critical Security Issues

| Issue | Severity | Location |
|---|---|---|
| **Delete via GET request** | 🔴 Critical | `Lead/Delete/5`, `Area/Delete/5`, `Group/Delete/5`, `Product/Delete/5`, `Activity/Delete` — all use GET. Any link prefetch, crawler, or CSRF attack deletes data. |
| **No `[ValidateAntiForgeryToken]`** | 🔴 Critical | Only `CompanySettings/Edit` and `Profile/Edit` use it. All other POST endpoints are CSRF-vulnerable. |
| **No session timeout** | 🔴 Critical | Session never expires. If someone walks away from a terminal, the app stays open forever. |
| **ForgotPassword requires active session** | ⚠️ Design Flaw | `ForgotPassword` checks `Session["UserType"] == 1`. This is actually an "Admin Reset" feature, not a forgot-password flow. Misleading name. |
| **Dealer (3) == Normal (4)** | ⚠️ Waste | Roles 3 and 4 have identical permissions everywhere (`role == 3 \|\| role == 4`). Either differentiate them or merge. |
| **No ownership check on Lead Edit** | ⚠️ Med | Dealers can edit leads they can access. There's no distinction between "I can view this lead because I'm tagged on an activity" vs "I own this lead and can modify it." |

### Recommended RBAC Matrix

| Resource | Admin | Supervisor | Sales Rep | Viewer |
|---|---|---|---|---|
| Leads — Read | All | All | Own/Assigned | Own/Assigned |
| Leads — Create | ✅ | ✅ | ✅ | ❌ |
| Leads — Edit | All | All | Own only | ❌ |
| Leads — Delete | ✅ | ✅ | ❌ | ❌ |
| Activities — CRUD | All | All | Own leads | Read only |
| Transactions — CRUD | All | All | Own leads | Read only |
| Users — CRUD | ✅ | ❌ | ❌ | ❌ |
| Settings | ✅ | ❌ | ❌ | ❌ |
| Reports | All | All | Own data | Own data |

---

## 🎨 5. FRONTEND UX/UI REVIEW

### What Works

- **Sidebar navigation** is clean and collapsible with good SVG icons
- **Profile dropdown** with avatar initials is a nice touch
- **Mobile hamburger** menu exists
- **Pagination** component is reusable (`_Pagination.cshtml`)
- **Modal-based** profile and company settings avoid page navigation

### What's Bad

| Issue | Details |
|---|---|
| **No search anywhere** | Lead list has no search bar. Users must scroll/paginate to find leads. |
| **No loading indicators** | Form submissions are synchronous full-page reloads. No spinner, no disable-on-submit. Double-click = duplicate records. |
| **No confirmation on delete** | GET-based deletes with no JS confirmation (except logout). One misclick = data gone. |
| **No breadcrumbs** | Deep pages like `Activity/Edit?id=5&leadId=3` give no context of where you are. |
| **No inline validation** | Only server-side validation after full form submit + page reload. |
| **Error messages via TempData** | Errors appear after redirect, sometimes lost if redirect fails. |
| **Hardcoded status dropdowns** | Status options are duplicated across multiple views and controllers. Single source of truth is missing. |
| **No data visualization on reports** | Activity Report is a plain table. No charts, no KPI cards. |
| **No empty states** | When there are no leads/activities, the page shows an empty table with headers. No "No data yet" messaging. |

---

## 📱 6. RESPONSIVENESS & ACCESSIBILITY

### Responsiveness

Based on prior conversation history, significant mobile responsive work has been done including:
- Mobile card views replacing tables
- Responsive login page
- Mobile-first header styling
- Windowed pagination for mobile

### Remaining Issues

| Issue | Details |
|---|---|
| **`user-scalable=no`** | `_Layout.cshtml` line 5 blocks pinch-to-zoom. This is an **accessibility violation** (WCAG 1.4.4). |
| **No `aria-*` attributes** | Navigation links, action buttons lack proper ARIA labels. Screen readers will struggle. |
| **No skip-to-content link** | Keyboard users must tab through entire sidebar before reaching content. |
| **No focus management** | Modal opens don't trap focus; modal closes don't return focus to trigger. |
| **No color contrast verification** | Status colors in dashboard chart (e.g., yellow `#facc15` on white) may fail WCAG AA contrast. |
| **Forms lack `<label for>`** | Most form inputs use `<label>` without `for` attribute binding. |

---

## 🔄 7. FRONTEND ↔ BACKEND CONSISTENCY

### Issues Found

| Issue | Details |
|---|---|
| **Naming mismatch** | Backend uses `AdvancePaid` but conceptually this is "Amount Paid This Transaction". The name implies a partial prepayment. |
| **ViewBag overuse** | 15+ different ViewBag keys across controllers. No type safety, easy to misspell. Should use strongly-typed ViewModels. |
| **`CanDealerAccessLead` duplicated 3×** | Identical 20-line SQL query copy-pasted in `LeadController`, `ActivityController`, and `TransactionController`. |
| **Status list duplicated** | Lead statuses defined in: HomeController (bucket mapping), ActivityReportController (filter dropdown), Activity Create/Edit views. Zero single source of truth. |
| **`LoadAreas/LoadProducts/LoadUsers` duplicated** | Every controller has its own copy of dropdown-loading methods with identical SQL. |
| **GroupController typo** | Line 138: SQL says `set GroupName=@GourpName` but parameter is `@GroupNAme`. This has a **typo in the SQL column alias** — the update likely silently fails or throws at runtime. |

> [!WARNING]
> `GroupController.Edit` POST (line 138) has SQL `@GourpName` (typo) but adds parameter `@GroupNAme`. The actual column name is `GroupName`. **This means Group editing is likely broken in production** — the SQL references a parameter name `@GourpName` that was never added; the added parameter `@GroupNAme` is unused.

---

## ⚙️ 8. API DESIGN & BACKEND QUALITY

### Architecture Sins

1. **Fat Controllers** — `TransactionController.cs` is **1,277 lines**. It handles CRUD, PDF generation, pricing logic, tax calculation, and receipt formatting. This should be 5+ separate classes.

2. **No Repository Pattern** — Every controller opens its own `SqlConnection`, writes raw SQL, manually maps `SqlDataReader` fields. ~3,000 lines of repetitive ADO.NET boilerplate across 14 controllers.

3. **No Service Layer** — Business rules (tax calculation, status validation, document sequencing) live in controllers. Impossible to reuse or test.

4. **Connection leak risk** — `DbHelper.GetConnectionString()` returns a `new SqlConnection()`. If any exception occurs between `con.Open()` and the `using` block end, connections may leak. Most usages ARE wrapped in `using` blocks (good), but some error paths don't close readers before opening new commands on the same connection.

5. **`AddWithValue` everywhere** — Microsoft's own guidance says [stop using AddWithValue](https://blogs.msmvps.com/jcoehoorn/blog/2014/05/12/can-we-stop-using-addwithvalue-already/). It causes implicit type conversions and potential query plan cache pollution. Should use `Add()` with explicit `SqlDbType`.

6. **Excel export via GridView** — Using `System.Web.UI.WebControls.GridView` to generate HTML-masquerading-as-XLS. This is a legacy anti-pattern. Files aren't real Excel files; they'll show a warning in modern Excel. Use EPPlus or ClosedXML instead.

### Security Issues

| Issue | Severity |
|---|---|
| **SQL is parameterized** (good) | ✅ No SQL injection risk |
| **No input sanitization on file uploads** | 🔴 Only checks `ContentLength > 0`. No file type validation. Users could upload `.exe` files. |
| **No file size limits** | 🔴 No `maxRequestLength` configured. Upload a 2GB file = server crash. |
| **SHA256 for password hashing** | ⚠️ SHA256 is fast = brute-forceable. Should use bcrypt/scrypt/PBKDF2. |
| **GUID as salt** | ⚠️ GUIDs aren't cryptographically optimal salts (predictable structure). Use `RNGCryptoServiceProvider`. |
| **Plain password auto-upgrade path** | ⚠️ AccountController L61-81 handles legacy plain-text passwords. Good that it upgrades, but the window of vulnerability during comparison is concerning. |

---

## 🚀 9. PERFORMANCE & SCALABILITY

### Bottlenecks

| Bottleneck | Impact | Location |
|---|---|---|
| **Dashboard = 8+ separate SQL queries** | 🔴 High | `HomeController.Index` executes 8 sequential queries on every page load. Should be a single stored procedure or combined query. |
| **`OUTER APPLY` for lead status** | 🔴 High | Every lead list query uses correlated subquery to find latest activity status. O(n) per lead. With 10K leads, this will crawl. |
| **`CanDealerAccessLead` per-request** | ⚠️ Med | Opens a new DB connection for every access check. On Activity Edit, it's called twice (before and after loading data). |
| **No caching** | ⚠️ Med | Dropdown data (Areas, Products, Groups, States) is fetched from DB on every form load. Should use `MemoryCache`. |
| **No database indexing evidence** | ⚠️ Med | No migration scripts creating indexes on foreign keys or frequently filtered columns. |
| **Full table scans in reports** | ⚠️ Med | Activity Report query joins 5 tables with 9 optional filters + `STUFF/FOR XML PATH` subquery. No query optimization. |
| **PDF receipts regenerated if missing** | Low | `DownloadReceipt` checks filesystem; if deleted, regenerates. But cached PDFs become stale when data changes. |

### Quick Wins

1. Add `CurrentStatus` to `Leads` table → eliminate all `OUTER APPLY`
2. Add indexes: `IX_Activities_LeadId_CreatedDate`, `IX_Transactions_LeadId`, `IX_Leads_CreatedBy`
3. Cache dropdown data with 5-minute sliding expiration
4. Combine dashboard queries into one stored procedure
5. Add `OutputCache` on read-heavy report pages

---

## 🧹 10. UNNECESSARY FEATURES / OVERENGINEERING

| Feature | Verdict | Why |
|---|---|---|
| **AI Next-Action Suggestions** | ⚠️ Premature | Cool feature, but depends on local Ollama server. Will break for most deployments. Should be a pluggable optional module, not baked into LeadController. |
| **3 price tiers per product** | ⚠️ Complex | `DealerPriceBt`, `EndUserPriceBt`, `BoxPriceBt` — but only `EndUserPriceBt` is used in transactions. The other two are display-only data with no business logic. |
| **`LeadDelivery` serial number generation** | ⚠️ Premature | Generates a GUID "serial number" on first transaction. But it's never displayed prominently or used for anything meaningful beyond receipt PDFs. |
| **`DocumentSequences` table** | ✅ Good | Proper fiscal-year-aware document numbering with row-level locking. Well-engineered. |
| **`ForgotPasswordViewModel` view folder** | 🔴 Remove | There's a `Views/ForgotPasswordViewModel/` directory — this appears to be a mistake (named after the ViewModel instead of the feature). |

### Remove Immediately

1. **`ForgotPasswordViewModel` view folder** — likely unused/misplaced
2. **Commented-out connection strings** in AreaController (L15), GroupController (L17), ProductFamilyController (L17)
3. **Unused `using` statements** — `System.Web.UI.WebControls.WebParts` in ProductFamilyController, `System.Security.Cryptography.X509Certificates` in ProductFamilyController
4. **`GetLeadDiscountPercent()`** in TransactionController — queries a column that doesn't exist in the model

---

## ❗ 11. MISSING CRITICAL FEATURES

### Must-Have (Missing)

| Feature | Why Critical |
|---|---|
| **Global Search** | Sales reps need to find leads by name, phone, email instantly. Not having search is a deal-breaker. |
| **Lead Assignment / Transfer** | No way to assign a lead to a specific user or transfer between reps. |
| **Notifications / Reminders** | `NextActionDate` exists but no one gets notified when it's overdue. Completely wasted. |
| **Email Integration** | No email sending capability — not even password reset emails. "Forgot Password" is admin-only manual reset. |
| **Lead Scoring** | No way to prioritize leads. All leads look equally important. |
| **Pipeline View** | No Kanban/board view of leads by status. Just a flat table. |
| **Contact History Timeline** | No unified timeline showing activities + transactions + notes for a lead. |
| **Bulk Operations** | Can't bulk-assign, bulk-status-update, or bulk-delete leads. |
| **Import/Export** | No CSV import for leads. Excel export exists but only for activities/reports. |
| **Soft-delete recovery** | Records are soft-deleted but there's no UI to view or restore them. |
| **Multi-tenancy** | No organization/tenant concept. Can't support multiple companies. |

### Nice-to-Have (Missing)

- Dashboard date range filters
- Lead notes/comments (separate from activities)
- File attachments on leads (not just activities)
- Custom fields
- API for mobile app integration
- Webhook/integration support

---

## 🧪 12. EDGE CASES & FAILURE SCENARIOS

| Scenario | What Happens | Fix |
|---|---|---|
| **Two users create a transaction simultaneously** | Both pass the `remainingBalance` check, both insert. Lead becomes overpaid. | Use database-level constraint or optimistic concurrency. |
| **Delete a lead with active transactions** | Lead becomes `IsActive=0`. Transactions still reference it. Outstanding balance calculations break. | Prevent deletion if transactions exist, or cascade soft-delete. |
| **Upload file with special characters in name** | `Guid.NewGuid()` filename prevents this. ✅ | Already handled. |
| **Session expires mid-form** | User fills a long form, submits, gets silently redirected to login. All data lost. | Save form state to `localStorage`; show "session expired" modal. |
| **Browser back button after form submit** | Resubmits the POST, creating duplicate records. | Implement POST-Redirect-GET pattern (partially done, but no duplicate detection). |
| **Company Settings not configured** | Tax calculation uses null company state → all transactions default to IGST. | Show setup wizard on first login. |
| **Delete all activities for a lead** | Lead status becomes "New" (fallback) regardless of actual state. Transaction eligibility resets. | Store canonical status on Lead record. |
| **Group edit SQL typo** | `GroupController.Edit` POST has `@GourpName` in SQL. **Group name updates silently fail or throw.** | Fix the typo immediately. |
| **Concurrent document number generation** | `DocumentSequenceHelper` uses `UPDLOCK, HOLDLOCK` — ✅ properly handles concurrency. | Already handled well. |

---

## 📈 13. REAL-WORLD USABILITY TEST

### Simulation: Sales Rep (Daily Use)

**Morning routine — Check overdue follow-ups:**
1. Login ✅
2. Dashboard shows "Upcoming Next Activities" — partial ✅ (only 8 items, no filter)
3. ❌ No way to see ONLY overdue items
4. ❌ No way to mark a follow-up as "done" from dashboard
5. Must click lead → activities → find the activity → create new activity. **5 clicks minimum.**

**Add a new lead from a phone call:**
1. Navigate to Leads → Create ✅
2. Fill form... but ❌ no phone number format validation (any string accepted)
3. ❌ No duplicate check ("This phone number already exists — is this lead X?")
4. Submit → redirected to lead list ✅, but ❌ no success toast/notification
5. ❌ Cannot immediately add an activity from the lead creation flow

**Record a payment:**
1. Find lead in list (❌ no search — must page through)
2. Click lead → Transactions → Create
3. ❌ If lead status isn't "Order" or later, blocked with no clear path to fix
4. ❌ Must separately go edit the lead to add GSTIN/State if missing
5. Pricing auto-calculates ✅ (nice)
6. Download receipt PDF ✅ (nice)

**Friction Score: 7/10** (1 = no friction, 10 = maximum friction)

### Simulation: Manager (Weekly Review)

**Review team performance:**
1. Activity Report ✅ — has filters for user, group, area, date range
2. ❌ No summary KPIs (total activities this week, conversion rate)
3. ❌ No comparison (this week vs last week)
4. ❌ No per-user performance ranking
5. Export to Excel/PDF ✅ (good)

**Check revenue pipeline:**
1. Dashboard shows Total Paid / Outstanding ✅
2. Monthly chart ✅
3. ❌ No breakdown by product, area, or sales rep
4. ❌ No forecast or target tracking
5. ❌ No aging report (leads stuck in same status for 30+ days)

**Friction Score: 6/10**

---

## 🧭 14. FINAL VERDICT

### Overall Rating: **5.0 / 10**

The application is a **functional MVP** that handles the core Lead → Activity → Transaction workflow with some surprisingly well-thought-out features (GST tax calculation, fiscal-year document numbering, AI suggestions, role-based lead filtering). However, it suffers from fundamental architectural issues that make it fragile, hard to maintain, and risky for production use.

---

### 🔴 Top 5 Critical Issues

| # | Issue | Why It's Critical |
|---|---|---|
| 1 | **GroupController Edit SQL typo** (`@GourpName`) | **Group editing is broken right now.** This is a live bug. |
| 2 | **DELETE via GET requests** | CSRF vulnerability. Any prefetcher or malicious link deletes data. |
| 3 | **No CSRF protection** on 90% of forms | Authentication can be bypassed via cross-site request forgery. |
| 4 | **SHA256 password hashing** | Brute-forceable. Should be bcrypt/PBKDF2 with proper iteration count. |
| 5 | **No file upload validation** | Arbitrary file types and unlimited sizes can be uploaded. Server crash or malware risk. |

### 🟢 Top 5 Improvements (Prioritized)

| # | Improvement | Effort | Impact |
|---|---|---|---|
| 1 | **Add global lead search** | 1 day | Transforms daily usability |
| 2 | **Add `CurrentStatus` to Leads table** | 2 days | Eliminates all `OUTER APPLY` queries, 3-5x perf improvement |
| 3 | **Extract shared service/repository layer** | 1 week | Eliminates 3000+ lines of duplicate code, enables testing |
| 4 | **Add `[HttpPost]` + `[ValidateAntiForgeryToken]` to all state-changing actions** | 1 day | Fixes all CSRF and GET-delete vulnerabilities |
| 5 | **Overdue follow-up notifications** (even just dashboard highlight) | 2 days | Leverages existing `NextActionDate` data that's currently wasted |

### 🗑️ Remove Immediately

1. `Views/ForgotPasswordViewModel/` directory (misnamed/unused)
2. All commented-out connection strings
3. Unused `using` statements (`X509Certificates`, `WebControls.WebParts`)
4. `GetLeadDiscountPercent()` dead code in TransactionController
5. `user-scalable=no` from viewport meta tag

### 📋 Prioritized Roadmap

| Phase | Items | Timeline |
|---|---|---|
| **P0 — Hotfix** | Fix GroupController typo, add `[HttpPost]` to deletes, add `[ValidateAntiForgeryToken]`, add file upload validation | This week |
| **P1 — Foundation** | Extract repository/service layer, add `CurrentStatus` to Leads, add DB indexes, switch to bcrypt | 2 weeks |
| **P2 — Usability** | Global search, overdue notifications, breadcrumbs, empty states, loading spinners, duplicate lead detection | 2 weeks |
| **P3 — Features** | Pipeline/Kanban view, lead assignment, bulk operations, dashboard filters, per-user performance metrics | 4 weeks |
| **P4 — Polish** | Email integration, CSV import, custom fields, mobile PWA, API layer | 6+ weeks |

---

### What's Actually Good

Credit where due — these are genuinely well-done:

- ✅ **GST tax engine** — Intra/inter-state CGST/SGST/IGST logic is correct and well-implemented
- ✅ **Document sequence numbering** — Proper fiscal year handling with row-level locking
- ✅ **Soft delete pattern** — Consistent across all entities
- ✅ **User activity logging** — Comprehensive audit trail with IP tracking
- ✅ **Password auto-upgrade** — Legacy plain-text passwords automatically hashed on login
- ✅ **Dealer lead access filtering** — Complex but correct ownership/participation check
- ✅ **PDF receipt generation** — Professional layout with iTextSharp
- ✅ **AI integration** — Ollama-based next-action suggestions with caching is forward-thinking
