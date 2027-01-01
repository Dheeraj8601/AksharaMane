# AksharaMane — Complete Project Interview Preparation

> **Accuracy note:** This guide reflects the repository implementation inspected for this review. Azure deployment history is based on the root README and existing `Files` deployment notes; those files describe incidents and resources, but the checked-in pipeline cannot prove that each external Azure setting is currently present. No passwords, tokens, JWT keys, connection strings, or other secret values are reproduced here.

## Contents

1. Project Overview
2. Technology Stack
3. Application Architecture
4. Backend Architecture
5. Frontend Architecture
6. Database Architecture
7. Authentication Flow
8. Important Application Flows
9. Azure Architecture
10. CI/CD Architecture
11. Security
12. Testing
13. Real Deployment Problems
14. Troubleshooting Scenarios
15. Project Interview Questions
16. ASP.NET Core Questions
17. C#/.NET Questions
18. EF Core Questions
19. SQL Questions
20. React Questions
21. Azure Questions
22. Azure DevOps Questions
23. Scenario-Based Questions
24. 30-Second Project Answer
25. 1-Minute Project Answer
26. 2-Minute Project Answer
27. 5-Minute Technical Explanation
28. My Contribution
29. Production Improvement Questions
30. 50+ Rapid-Fire Questions
31. Final Interview Revision

## 1. Project Overview

AksharaMane is a bookstore application with a React customer site and admin area, an ASP.NET Core Web API, and SQL Server persistence through Entity Framework Core. Customers browse categories and books, place single-book Cash on Delivery orders without creating an account, and use an order number plus their email address or phone number to track or cancel an eligible order. Administrators can manage books and categories, inspect order and inventory summaries, and advance order statuses.

The application is split into a Vite React frontend and a .NET solution containing API, Application, Domain, Infrastructure, Persistence, and Tests projects. The checked-in pipeline targets .NET 10 and Node.js 20, builds and tests the backend, publishes an API artifact, builds the frontend, and deploys the frontend and API using Azure DevOps tasks.

The implementation is a useful portfolio-sized CRUD and order workflow. Its principal production gaps are that book and category admin API controllers do not have backend authorization attributes, test coverage is effectively empty, order/inventory concurrency is not guarded, file storage is local disk, and the EF model snapshot contains an additional optional `BookId1` relationship not represented in the current entity configuration.

## 2. Technology Stack

| Area | Repository evidence |
|---|---|
| Backend | C#, ASP.NET Core Web API, .NET 10 target framework |
| Application and persistence | EF Core 9 packages, SQL Server provider, migrations |
| Authentication | JWT bearer validation, HMAC SHA-256 token signing, ASP.NET Core password hasher |
| Email and files | MailKit/MimeKit SMTP; local `wwwroot/uploads/books` files |
| Frontend | React 18, React Router, Axios, Vite, Bootstrap 5, custom CSS, React Toastify |
| Automated test framework | xUnit and Microsoft.NET.Test.Sdk; current test body is an empty fact |
| CI/CD | Azure Pipelines YAML; an additional backend-only Jenkinsfile is present |
| Deployment described by repository | Azure Static Web Apps, Azure App Service, Azure SQL; service connection and WIF are described in docs |

The source does not show Tailwind, Redux, a frontend test runner, Docker, Kubernetes, Redis, payment gateway integration, or a mapping library. `react-icons` is a package dependency, but its use is not necessary to describe the application flow. The frontend uses Bootstrap styles and `src/styles/global.css`.

## 3. Application Architecture

```text
Browser (React/Vite)
        │ Axios over HTTP(S)
        ▼
ASP.NET Core API project
        │ calls Application service interfaces
        ▼
Application services and DTOs
        │ repository / integration interfaces
        ├──────────────► Infrastructure (JWT, password hash, SMTP, local files)
        ▼
Persistence repositories and EF Core DbContext
        ▼
SQL Server
```

The dependency direction is partly Clean Architecture: Domain is the central model; Application defines service and repository abstractions; Persistence and Infrastructure implement those abstractions; API composes the layers through dependency injection. API references the implementation projects to register them. Application references Domain and also directly references EF Core for query operations, so the boundary is pragmatic rather than fully independent of infrastructure technology. Repository interfaces expose `IQueryable`, which lets Application compose EF-translatable queries and therefore also couples those use cases to EF behavior.

Dependency injection is grouped into `AddApplication`, `AddInfrastructure`, and `AddPersistence` extension methods. Services, repositories, and integration implementations are registered scoped. ASP.NET Core creates a scoped `AksharaManeDbContext`, which repositories share within the request scope.

## 4. Backend Architecture

### API

`Program.cs` registers controllers, Swagger, the three layer registrations, CORS, JWT bearer authentication, authorization, model-state response formatting, a fixed-window rate limit policy, and a database health check. The HTTP pipeline enables Swagger/UI unconditionally, maps `/health`, installs global exception handling, redirects HTTPS, serves static files, applies CORS, authenticates, authorizes, applies rate limiting, and maps controllers. It then invokes the admin seeder before the app runs.

Controllers are thin adapters. They bind route/query/body/form inputs, call Application services, and return `ApiResponse<T>` or standard MVC results. Routes found in source include:

| Route | Behavior and access shown in code |
|---|---|
| `POST /api/admin/auth/login` | Explicitly anonymous admin login |
| `/api/admin/dashboard` | Admin role required |
| `/api/admin/orders` and `/api/admin/orders/{id}` | Admin role required; list and detail |
| `PATCH /api/admin/orders/{id}/status` | Admin role required; update order status |
| `/api/admin/books` and `/api/admin/books/{id}` | CRUD and status toggle; **controller has no `[Authorize]`** |
| `/api/admin/categories` and `/api/admin/categories/{id}` | CRUD and status toggle; **controller has no `[Authorize]`** |
| `GET /api/books`, `GET /api/books/{id}` | Public catalog |
| `GET /api/categories`, `GET /api/categories/{id}` | Public active categories |
| `POST /api/orders`, `/track`, `/cancel` | Explicitly anonymous; each has the public order rate-limit policy |

The absence of backend authorization on book/category controllers is a material difference from the frontend `ProtectedRoute`. A browser route guard is only a user-interface control and does not protect the API. This should be the first security fix before treating the admin CRUD operations as protected.

### Middleware, responses, and status codes

`GlobalExceptionMiddleware` maps application `BadRequestException`, `UnauthorizedException`, `NotFoundException`, and `ConflictException` to 400, 401, 404, and 409. Other exceptions become 500. It logs unhandled exceptions as errors and known request failures as warnings, and returns `application/problem+json` with a trace ID. For 500 responses outside Development, it replaces the detail with a generic message; non-500 application exception messages are still sent to clients. `[ApiController]` model validation errors are formatted as `ValidationProblemDetails` with 400 and a trace ID.

Success results generally use `ApiResponse<T>` with HTTP 200. Creates use 201 (`CreatedAtAction` for books/categories and `Created` for orders), deletes use 204, and the rate limiter rejects with 429. The exact response wrapper is defined in `Application/Common/ApiResponse.cs`.

Swagger is available in all environments in the current code, and documents a Bearer JWT scheme. A health check at `/health` includes an EF DbContext check. There is no separate liveness/readiness split. The fixed-window policy allows 10 requests per remote-IP partition per minute with no queue and is applied to order create, track, and cancel. Admin login is not rate-limited in the current code. Forwarded-header configuration is not present, so deployment proxy/IP behavior should be verified before relying on remote-IP partitioning.

CORS allows localhost Vite HTTP/HTTPS and the configured `Frontend:Url` origin, with any request header and method. It does not enable credentials. There is no wildcard origin in the shown policy. Exact origin matching means a trailing slash in the configured value can break browser CORS matching; repository deployment notes say this occurred.

### Application layer

Application contains `BookService`, `CategoryService`, `OrderService`, `AdminAuthService`, `DashboardService`, and `OrderEmailTemplateService`, plus interfaces, request/response DTOs, pagination models, and application exceptions. Services own use-case decisions, normalize some strings, query repositories, map entities to DTOs, and use injected boundaries for persistence and external effects.

Validation is mixed: request DTOs use data annotations and `[ApiController]` automatic model-state handling; services add rules that need data lookups or state transitions. There is no FluentValidation registration or mapping framework. Book/category/order DTOs express the HTTP contract instead of returning EF entities directly. Most async service/repository APIs accept cancellation tokens.

Book use cases include public/admin catalog filtering, pagination (page size normalized to 1–100, defaulting to 10), details, create/update, active toggle, and hard delete. Public book queries filter inactive books and inactive categories. Admin queries may include inactive entries. Search currently covers title, author, and publisher; the backend DTO does not define the frontend’s `minimumPrice`, `maximumPrice`, `isAvailable`, or sort parameters, so those frontend query parameters are not implemented by the shown backend service.

Category use cases return active categories for the public catalog and all categories for admin, enforce unique names in the service and database, support activate/deactivate, and hard delete. Deleting a referenced category is caught and translated to 409.

Order use cases create COD orders, track and cancel through order number plus a matching email or normalized phone, list/filter/sort/paginate admin orders, and change status. Status transitions are constrained: Placed → Confirmed or Cancelled; Confirmed → Shipped or Cancelled; Shipped → Delivered; terminal Delivered and Cancelled cannot change. Cancellation restores stock. Order creation captures the current price as `UnitPrice`, calculates quantity × price, reduces stock, saves, and attempts email notification. Email exceptions are logged and swallowed by `SendEmailSafelyAsync` so a notification failure does not undo an already-saved order.

### Domain layer

Domain defines `Book`, `Category`, `Order`, and `AdminUser`, the `OrderStatus` and `PaymentMethod` enums, and `BaseEntity` with integer ID and created/updated timestamps. Entities describe bookstore concepts and navigation relationships. `OrderStatus` has Placed, Confirmed, Shipped, Delivered, and Cancelled; the only payment method enum member is CashOnDelivery. There are no separate value objects or rich domain methods: most use-case rules currently live in Application services.

The model communicates a Category’s collection of Books, a Book’s Category and Orders, and an Order’s Book. The current explicit order relationship configuration uses `WithMany()` while `Book` also exposes `Orders`; the current model snapshot has a second optional `BookId1` relationship. That mismatch is a schema-model concern to resolve with a reviewed migration, not something to conceal in an interview.

### Infrastructure

Infrastructure implements `IJwtTokenService` with a JWT containing subject, name identifier, name, email, role, and JTI claims, signed with HMAC SHA-256. `PasswordHasherService` uses ASP.NET Core `PasswordHasher<object>` and accepts both Success and SuccessRehashNeeded verification results. `LocalFileStorageService` accepts JPG/JPEG/PNG/WEBP by extension up to 5 MB, generates a GUID filename, stores under webroot `uploads/<folder>`, and returns a relative URL. It deletes the old image after replacement and deletes images after book deletion.

Email is sent by `MailKitEmailService` using configured SMTP settings; order emails are HTML templates created in Application. The template encodes customer name, book title, address, and status where inserted. SMTP settings are validated at send time. Infrastructure has no cloud object-storage adapter, payment integration, queue, or external identity provider in the source.

### Configuration and logging

Configuration is read through `IConfiguration`, `IOptions<T>`, and the standard ASP.NET Core configuration providers. JWT values are read from the `Jwt` section; the default SQL connection is read as `ConnectionStrings:DefaultConnection`; SMTP values come from `EmailSettings`; production frontend origin is read from `Frontend:Url`. Environment variables can override hierarchical settings using the standard double-underscore form. The repository documentation says production values are set in App Service configuration, but those external settings cannot be verified from source. Default ASP.NET Core logging plus injected `ILogger<T>` is used; no explicit structured logging sink or telemetry SDK registration is in the pipeline source.

## 5. Frontend Architecture

`src/main.jsx` loads React, `BrowserRouter`, Bootstrap CSS/JS, Toastify CSS, global CSS, and `AuthProvider`, then renders `App`. `App.jsx` defines customer routes, `/admin/login`, nested admin routes behind `ProtectedRoute`, a `/home` redirect, and a not-found route. Customer routes include home, categories, books, book detail, buy, order success, and track order. Admin routes include dashboard, categories, books, and orders.

The UI has shared `BookCard`, `CategorySidebar`, and `LoadingSpinner` components, customer/admin layouts, and page components. Styling is Bootstrap plus a custom classic-window/panel theme in `global.css`. It is not a Tailwind application. The current favicon is `/favicon.svg`, an open-book SVG in `public/` linked by `index.html`. Static Web Apps configuration rewrites SPA navigation to `/index.html` while excluding common static extensions.

`src/config/appConfig.js` reads `VITE_API_BASE_URL` and `VITE_FILE_BASE_URL`, defaulting to local HTTPS API/file roots. `.env.example` has empty values. Vite is configured with the React plugin and dev port 5173. `VITE_*` variables are compiled into the browser bundle, so they are public configuration, not secret storage. The repository has a local `.env` file, but its values are intentionally not reproduced here.

### API services and UI state

Axios is configured in `httpClient.js` with a 30-second timeout and JSON Accept header. A request interceptor reads the admin token from localStorage and adds a Bearer header. A response interceptor clears localStorage on 401, redirects from non-login admin routes, and converts API validation/problem details into an `Error` for toast display. Helpers unwrap `ApiResponse` and flexible paged payload shapes.

Dedicated services expose auth, books, categories, orders, and dashboard calls. Normalizers accommodate a few possible property-name shapes. Forms use React component state and native HTML constraints plus explicit checks for phone, pincode, and stock in the buy page. Pages commonly show a spinner and Toastify messages. Some pages only use `.finally()` without a `.catch()` (for example the categories page, and several admin initial loads), so failures may not be rendered consistently. There is no shared global query/cache state library.

Customer pages do not require an account. The admin login result is stored in localStorage through `AuthContext`; the route guard checks token presence, role if supplied, and expiration at initial app load. The token is not stored in an HttpOnly cookie. A 401 interceptor clears persisted values, but it does not directly update React Context state before navigation/reload behavior.

## 6. Database Architecture

`AksharaManeDbContext` exposes `AdminUsers`, `Categories`, `Books`, and `Orders`, and applies entity configurations from the Persistence assembly. SQL Server is configured from `DefaultConnection`. Current migrations are `InitialCreate`, `AddOrderModule`, `UpdateAdminAuthentication`, and `AddOrderCancellationFields`; `UpdateAdminAuthentication` has empty `Up` and `Down` methods.

| Table | Key fields and constraints from configuration/migrations |
|---|---|
| `AdminUsers` | Identity integer PK; required name, email, password hash, role; unique email index; `IsActive`; base timestamps |
| `Categories` | Identity integer PK; required name (max 100), optional description (max 500); unique name index; `IsActive`; timestamps |
| `Books` | Identity integer PK; title, author, category FK, decimal(18,2) price, stock, language, optional pages/publisher/description/image, `IsActive`; Category FK uses Restrict; index on CategoryId |
| `Orders` | Identity integer PK; unique order number; Book FK uses Restrict; quantity, unit price/total decimal(18,2), customer/contact/address, payment and status stored as strings, optional cancellation reason/time, timestamps; FK index on BookId |

Conceptually, one Category can have many Books; each Book has one Category and can be referenced by Orders; each Order points to a Book. The code does not model multi-line orders: one Order has one BookId and one quantity. There is no soft-delete column or `DeletedAt`; book/category visibility is represented by `IsActive`, while delete methods physically remove rows. `CreatedAt` and nullable `UpdatedAt` are audit-style timestamps, but there is no general SaveChanges interceptor; services set `UpdatedAt` in relevant updates.

Unique indexes are explicit for admin email, category name, and order number. Foreign-key indexes are generated/configured. No other custom performance indexes are visible. No stored procedures or explicit transaction blocks are present. `SaveChangesAsync` provides EF Core’s normal transaction behavior for a save operation; order creation and stock decrement share the scoped context. There is no explicit concurrency token/row-version check, so simultaneous stock orders need a concurrency strategy before high-volume use.

The migration history/model snapshot includes optional `Orders.BookId1` plus its index and relationship, alongside the intended required `BookId` relationship. Current entity configuration and repository queries use `BookId`. This is an identified model/migration consistency weakness; verify the deployed schema and create a safe corrective migration after understanding existing data.

Repositories use `AsNoTracking()` for read-only paths such as public categories, admin query lists, dashboard metrics, and order lookup by order number. Update paths request tracked entities; book/order query helpers include the needed Category or Book navigation. `GetQueryable()` lets Application use LINQ projection, filtering, sorting, count, skip, and take in SQL. There is no separate generic repository or Unit of Work abstraction.

## 7. Authentication Flow

```text
AdminLoginPage
  → AuthContext.login
  → authService.loginAdmin
  → POST /api/admin/auth/login
  → AdminAuthController
  → AdminAuthService: normalize email, find active admin, verify hash
  → JwtTokenService: issue signed claims and expiry
  → response DTO (token + admin details)
  → localStorage + React Context
  → Axios Bearer header on later API requests
  → JWT bearer middleware validates signature/issuer/audience/lifetime
  → [Authorize(Roles = "Admin")] checks role where applied
```

JWT validation checks issuer, audience, expiry, and signing key, with zero clock skew. Token lifetime is configured in minutes. The frontend guard improves navigation UX, but authorization must be enforced by each backend endpoint. The dashboard and order controllers enforce the Admin role. The admin book and category controllers currently do not, which means their API operations are not protected by the frontend guard.

The seeder creates one initial admin only when the admin table is empty and hashes the initial password through the password hasher service. The UI also contains prefilled demo credentials. Those values are deliberately omitted from this document; they should not be treated as production credentials. No user registration, customer authentication, password-reset, refresh-token, or lockout workflow is shown.

## 8. Important Application Flows

### Catalog browsing

```text
HomePage / BooksPage
  → bookService.getBooks[ Paged ] + categoryService
  → Axios GET /api/books and /api/categories
  → BooksController / CategoriesController
  → BookService / CategoryService
  → repository LINQ query, AsNoTracking, filters and paging
  → EF Core SQL Server query
  → ApiResponse/PagedResult JSON
  → page normalizes DTOs and renders cards/details
```

The public catalog returns active books whose categories are active. Search is title/author/publisher and category filtering is supported by backend code. A detail page requests one book by ID and hides it as not found if the book or category is inactive.

### COD order placement

```text
BuyBookPage loads book and collects address/contact/quantity
  → frontend phone, pincode, and stock checks
  → orderService.createOrder
  → POST /api/orders (anonymous, fixed-window rate limit)
  → [ApiController] DTO validation
  → OrderService loads active book/category, checks stock
  → creates COD/Placed order and decrements stock
  → SaveChangesAsync writes both tracked changes
  → service reloads order + Book and attempts confirmation email
  → 201 + OrderResponseDto
  → UI shows OrderSuccessPage and order number
```

The backend is authoritative for book price and total calculation. Email failure is logged and does not fail the order response after the database save. The order number combines a UTC date with a random numeric suffix, with a unique database index as the final collision guard.

### Tracking and customer cancellation

The public form posts the order number plus email or phone. The service normalizes the order number and matches the supplied email case-insensitively or phone after removing non-digits. A missing order and a mismatch both return the same not-found response. Customer cancellation is allowed only before shipping; the service sets cancellation reason/time, restores book stock, saves, then attempts a status email. Tracking/cancellation endpoints are rate-limited by IP.

### Admin status update

The protected admin orders page calls `PATCH /api/admin/orders/{id}/status` with an enum numeric value. The service validates the status transition, restores stock when an order is cancelled, saves, reloads the order, attempts a status email, and returns the DTO. Shipped orders can move only to Delivered; delivered and cancelled orders are terminal.

### Admin book/category management

Admin pages call CRUD/toggle endpoints and refresh their lists after writes. Book creation/update sends multipart form data, including optional cover image. Application validates category existence, normalizes fields, and calls local storage. Category writes enforce duplicate names and reject hard deletion when books reference the category. These API controllers need backend authorization attributes; a React-only guard is insufficient.

## 9. Azure Architecture

The root README and existing deployment notes describe this topology:

```text
Browser → Azure Static Web Apps (React dist)
                   │ HTTPS API calls
                   ▼
          Azure App Service (ASP.NET Core API)
                   │ SQL connection from runtime config
                   ▼
               Azure SQL
```

The repository documentation names Azure Static Web Apps for the frontend, Linux Azure App Service for the API, Azure SQL, an Azure DevOps service connection, and Workload Identity Federation. The YAML confirms the Static Web Apps and App Service deployment tasks, API app name, and service connection name. WIF mode, resource-group permissions, SQL firewall, exact SQL identity mode, app settings, monitoring, and actual live resource state are externally configured and **not confirmed from the repository configuration itself**. README notes say Application Insights was connected for a learning/monitoring exercise and later disconnected; no active Application Insights package/configuration appears in the checked-in pipeline or API source.

No deployment slots, blue/green setup, scale rules, automatic rollback, Key Vault reference, or managed identity SQL configuration is declared in YAML. They are good interview recommendations, not implemented pipeline facts.

## 10. CI/CD Architecture

`azure-pipelines.yml` triggers on `main` and uses `ubuntu-latest`. Its actual steps are:

1. `UseDotNet@2` installs .NET `10.x`.
2. Restore the backend solution.
3. Build Release with `--no-restore`.
4. Test Release with `--no-build`.
5. Publish the API with `--no-build --no-restore` into the artifact staging `api` directory.
6. Publish a pipeline artifact named `aksharamane-api`.
7. Install Node.js `20.x`.
8. Run `npm ci`, `npm run lint`, and `npm run build` in `AksharaMane-Frontend`.
9. Pass `VITE_API_BASE_URL` and `VITE_FILE_BASE_URL` pipeline variables into the frontend build.
10. Deploy the prebuilt `dist` directory to Azure Static Web Apps using a pipeline token variable.
11. Deploy the staged API folder to the named Linux App Service using an Azure service connection.

The frontend is not separately published as a pipeline artifact; its `dist` is sent directly to the Static Web Apps deployment task. YAML refers to secret variable names, not their values. Availability, secret flags, approvals, environments, service connection identity details, and permission scope are externally configured and not declared in this file. There is no SQL migration step, post-deploy smoke test, deployment slot swap, or explicit rollback task. A failed earlier task normally stops later tasks because there are no `continueOnError` settings.

`Jenkinsfile` is also present. It runs backend restore/build/test/publish on `agent any` using Windows `bat` commands and archives the publish folder. It does not build or deploy the React app in the shown file. It is a separate alternative; the Azure YAML is the one that contains the Azure deployment flow.

## 11. Security

### Implemented in source

- JWT bearer signature, issuer, audience, and lifetime validation; Admin role claims and role checks on dashboard/order controllers.
- Password hashes use ASP.NET Core `PasswordHasher<object>` rather than storing the raw password in the admin row.
- CORS is restricted to localhost and one configured frontend origin.
- DTO annotations and service-level checks validate required data, order quantities, stock, order ownership match, and status transitions.
- Public order endpoints are fixed-window limited to 10 per minute per remote-IP partition.
- Production 500 problem details hide exception detail and include a trace ID; server logs receive the exception.
- Uploaded book images have an extension allow-list and 5 MB size limit, with generated filenames.
- Order tracking hides whether an order number exists when email/phone does not match.

### Configured externally or documented, not proved by source

- Production SQL/JWT/SMTP/application settings and Azure deployment token should be supplied through deployment settings/pipeline variables. The repository documentation says this is done; the checked-in YAML cannot prove current secret flags, WIF configuration, or App Service settings.
- HTTPS is redirected by the API and production URLs in documentation use HTTPS. TLS termination and App Service configuration remain Azure-side concerns.
- WIF is described for the Azure service connection, but its federation record and least-privilege assignments live outside the repository.

### Current risks and recommended improvements

- Add `[Authorize(Roles = "Admin")]` to book/category admin controllers and verify all admin routes with integration tests. Frontend route protection is not an API security boundary.
- Remove demo credential defaults from the login UI and seeder for production; provision an initial admin through a controlled, one-time process and rotate any shared/demo credential.
- Store JWT/SMTP/SQL secrets in a managed secret store or secure App Service settings; rotate values that have ever been committed or shown. Never put a secret in `VITE_*` because it is public browser code.
- Consider HttpOnly, Secure, SameSite cookies or another XSS-aware token strategy; localStorage tokens can be stolen by injected script.
- Rate-limit login and consider account lockout/monitoring. Validate forwarded client IP handling behind Azure proxy infrastructure.
- Verify image content/type, not only extension; use durable object storage for multi-instance deployments and constrain deletion paths.
- Add order concurrency controls (row version or atomic stock reservation) and consider a stronger order-number generator/retry strategy.
- Public tracking and cancellation expose order PII after a two-factor-like pair of order number plus email/phone; add abuse monitoring and review returned fields. Admin order DTOs include customer address/contact fields.
- Review exception logging and non-500 details for personal data. Avoid logging full request bodies or tokens.
- Reconcile the `BookId1` model snapshot relationship and run a reviewed migration plan.

## 12. Testing

The test project uses xUnit 2.9.2, Microsoft.NET.Test.Sdk, and the Visual Studio runner. Its only source file is `UnitTest1.cs`, containing one `[Fact]` method with an empty body. There are no meaningful unit tests, no integration tests, no mocks, and no scenario coverage in the repository. `coverlet.collector` is referenced, but the pipeline does not collect or publish coverage.

Do not claim order, JWT, controller, repository, or UI behavior is test-covered. A strong next step is to test order rules and book stock boundaries with repository/service fakes, token validation and password hashing, API authorization/validation with `WebApplicationFactory`, EF mapping/migration behavior against a test database, and frontend forms/API error paths with a frontend test runner.

## 13. Real Deployment Problems

The root README and existing deployment notes describe these as issues encountered and fixed. They are repository-documented history, not independently backed here by deployment logs:

| Problem | Cause described in repo | Fix described in repo | Prevention / interview explanation |
|---|---|---|---|
| API App Service startup/503 | Required production configuration was absent; deployment notes specifically discuss missing JWT configuration | Add required App Service settings | Validate required settings at startup, review App Service logs, and add a post-deploy `/health` smoke test. Explain that a missing required JWT key currently throws during startup. |
| Azure SQL connectivity | SQL authentication/connectivity settings needed correction | Correct Azure SQL and App Service configuration | Verify server/database/user mode, firewall/network access, runtime connection string, and health-check result without printing credentials. |
| React deep route returned 404 | Static host treated a React route such as `/admin/login` as a physical file | Add `public/staticwebapp.config.json` navigation fallback to `/index.html` | Test a direct refresh at a nested route after deployment. |
| Production browser called localhost | Vite `VITE_*` settings were embedded during the build using local defaults | Supply production Vite variables to `npm run build` in the pipeline | Inspect the built bundle/network request host; treat Vite variables as public build-time values. |
| Browser CORS failure | Frontend origin setting had a trailing slash and did not match browser origin | Configure exact frontend origin without trailing slash | Compare the browser `Origin` header to the configured origin exactly; inspect preflight and API response headers. |

The repository’s docs mention monitoring practice with Application Insights, but also say it was disconnected. Do not claim active Insights telemetry unless verified in Azure.

## 14. Troubleshooting Scenarios

Use a sequence of evidence checks rather than jumping straight to code changes.

### API returns 503 after deploy

- **Problem:** API host is unavailable or unhealthy.
- **Likely repository-supported cause:** required runtime settings are missing; startup explicitly throws for missing JWT configuration and SQL connection configuration.
- **Identify:** check App Service availability/diagnostic logs, startup exception, deployment result, `/health`, and app settings names. Do not expose values in logs or screenshots.
- **Fix:** correct required App Service settings and restart/redeploy if necessary; verify SQL reachability separately.
- **Prevent:** startup config validation, health probe, smoke test, and deployment checks.
- **Interview answer:** “I first separate deployment failure from application startup failure. I use App Service logs and the health endpoint, then compare required configuration keys and SQL access. The code fails fast if JWT or the connection string is missing, so I correct settings and verify health before changing application logic.”

### Login returns 401

Check the login request payload and API response; confirm the seeded/admin row exists, account is active, and the password verifies. A 401 may mean invalid credentials/inactive account, or protected calls may fail JWT validation due issuer/audience/key/expiry mismatch. Check API logs and token claims without printing the token. Confirm that the endpoint’s authorization attributes are present.

### Login or another API call returns 500

Look at trace ID, server logs, DTO validation response, startup/runtime configuration, DB availability, and SMTP behavior. Order email exceptions are caught and logged after persistence, so an SMTP issue should not itself make order placement fail in this code. Avoid treating every 500 as an auth failure.

### Frontend loads but API calls fail

Use browser Network tools to identify the actual request URL, response code, and `Origin`. Confirm `VITE_API_BASE_URL` was set during `npm run build` and API CORS includes that exact origin. Check backend health and, for book images, `VITE_FILE_BASE_URL` and API static-file serving.

### Frontend calls localhost in production

Vite has local HTTPS defaults and embeds `VITE_*` variables at build time. Ensure the Azure pipeline receives production values before `npm run build`, rebuild, and deploy the new `dist`; changing App Service runtime settings does not rewrite an existing JS bundle.

### CORS error

Confirm the request reaches the correct API, inspect preflight/response headers, compare exact origin including scheme/host/port and no trailing slash, and verify `Frontend:Url` in runtime config. CORS is a browser policy; it is different from API authentication or network reachability.

### Deep React route is 404

Confirm the deployed static asset exists and the Static Web Apps fallback is deployed. The current config rewrites navigation to `/index.html` and excludes static file extensions. Test a direct URL refresh.

### SQL connection fails after deployment

Check the API’s runtime connection-string setting name, whether SQL credentials/identity mode is correct, Azure SQL firewall/network rules, server/database availability, and `/health`/startup logs. Never paste the connection string into pipeline logs. The repository does not configure SQL access rules or migrations in YAML.

### Pipeline passes build but deployment fails

Separate build artifact problems from Azure authorization/deployment problems. Verify artifact staging paths, task inputs, SWA token availability, service connection authorization, target names, and deployment task logs. The current YAML has no slot or rollback step. Redeploy a known-good artifact only after confirming the target and configuration.

### Application is slow

Measure first: request duration, SQL query plans, row counts, and dependency timing. Current book/order paging caps lists at 100 and uses server-side LINQ, but there are multiple separate dashboard aggregate queries and no cache. Add targeted indexes/caching only after identifying a measured bottleneck.

## 15. Project Interview Questions

### Q1. Explain AksharaMane.

**Answer:** It is a small full-stack online bookstore. React provides public catalog and COD checkout pages plus an admin area. ASP.NET Core exposes catalog, order, and admin endpoints; Application services hold use-case rules; EF Core persists to SQL Server. Customers can track/cancel an order using its number and matching contact information without a customer account.

### Q2. What problem does it solve?

It gives a small bookstore a catalog and a basic online order workflow with COD, while allowing an administrator to maintain catalog data and process orders. It does not implement online payment or customer registration.

### Q3. What technologies did you use?

Name only the repository-backed stack in Section 2. Mention .NET 10 as target/SDK, EF Core with SQL Server, React/Vite/Router/Axios/Bootstrap, JWT for admin APIs, and the Azure pipeline tasks.

### Q4. What was your role?

Individual authorship/ownership is **not confirmed from the repository**. A truthful answer should describe only work you personally did. You can say, “I contributed to the implementation and deployment work I personally owned; the repository shows the overall system, but I would separate my contribution from team or tutorial work.” Replace this with your real tasks before an interview; do not claim sole ownership based only on Git contents.

### Q5. Explain the architecture.

Use the diagram in Section 3. API depends on Application use cases; Application uses interfaces and DTOs; Persistence implements repository interfaces; Infrastructure implements JWT/password/email/file integrations; Domain holds entities/enums. Note the Application-to-EF Core dependency and `IQueryable` repository boundary as pragmatic coupling.

### Q6. Why ASP.NET Core?

It provides controller routing, model binding/validation, dependency injection, authentication middleware, configuration, health checks, and an async API host in one platform. In this project those features support the REST API and the `Program.cs` pipeline.

### Q7. Why React?

React’s component/state model fits the catalog, forms, admin pages, and route-level layouts. React Router handles SPA routes and Context carries the small admin session state. This is the implementation choice shown; no claim about a measured benchmark is needed.

### Q8. Why SQL Server?

The domain is relational: categories own books, orders reference books, and admin emails/order numbers/category names have uniqueness constraints. EF Core SQL Server is configured in Persistence and the repository documents Azure SQL deployment.

### Q9. Why Azure?

The repository documents Static Web Apps for static React hosting, App Service for the API, Azure SQL for persistence, and Azure DevOps for pipeline automation. Explain operational separation, but state that exact Azure settings are external to the repository.

## 16. ASP.NET Core Questions

### What does `Program.cs` do?

It composes services and middleware: controllers/Swagger, layer registration, CORS, JWT validation, authorization, model-state response formatting, order rate limiting, DB health check, exception middleware, HTTPS/static files, auth, limiter, controller routes, and initial admin seeding.

### What is middleware and why does order matter?

Middleware wraps request processing. Exceptions are installed before downstream handling so they can format thrown errors. CORS runs before authentication/authorization endpoints; authentication establishes `HttpContext.User` before authorization checks it. Rate limiting is in the endpoint pipeline before mapped controllers.

### How does model validation work?

DTO attributes such as Required, EmailAddress, Range, StringLength, Phone, and RegularExpression are evaluated by MVC. `[ApiController]` triggers an automatic 400, and the configured factory returns `ValidationProblemDetails`. Services add cross-record/state checks like active book and available stock.

### How are status codes chosen?

Controller success methods use 200/201/204. Application exceptions are mapped globally to 400/401/404/409; unexpected exceptions map to 500. Rate-limit rejection is 429. These choices communicate validation, authentication, absence, conflict, and server outcomes consistently.

### Is Swagger protected or environment gated?

No environment condition is present: Swagger and Swagger UI are always enabled. The document advertises a Bearer JWT scheme. A production hardening decision could gate or otherwise protect documentation if required.

### Are there health checks?

Yes. `/health` includes `AddDbContextCheck<AksharaManeDbContext>()`, which exercises the database context. There are no separate liveness/readiness routes shown.

### Is rate limiting comprehensive?

No. The fixed-window policy is applied only to public order create, track, and cancel endpoints. Login and other routes do not use this policy in source.

## 17. C#/.NET Questions

### Why `async`/`await`?

Database, SMTP, file copy, and HTTP operations are I/O-bound. Async methods allow the server thread to return to the pool while waiting. The Application and Persistence APIs pass `CancellationToken` down many calls so aborted requests can stop work.

### What is an interface doing here?

`IBookRepository`, `IOrderRepository`, and service interfaces let Application express what it needs without constructing EF repositories or integrations. `AddApplication`, `AddInfrastructure`, and `AddPersistence` bind those contracts to implementations.

### What is LINQ used for?

Application builds composable filters and projections for books and admin orders; EF Core translates supported expression trees to SQL. Dashboard repository uses LINQ aggregate queries. `IQueryable` must remain composed before enumeration to keep work server-side.

### How are exceptions used?

Application throws domain/use-case exceptions for invalid, unauthorized, missing, or conflicting operations. Global middleware translates these into HTTP problem details. A weakness is that non-500 exception messages are returned to callers, so messages must avoid internal or sensitive details.

### Nullable reference types?

Projects enable nullable analysis. Optional fields such as publisher, description, image URL, cancellation reason, and update timestamp use nullable types; required strings are initialized to empty and EF relationships use null-forgiving initialization where EF populates them.

### Where is SOLID visible?

There are separate service/repository/integration interfaces, constructor injection, and focused service classes. It is not perfect isolation: Application references EF Core and repository interfaces return `IQueryable`. Explain concrete examples rather than claiming every SOLID principle is fully achieved.

### Records or classes?

Entities, DTOs, and service implementations are classes. No C# record-based domain model is visible.

## 18. EF Core Questions

### What is the DbContext?

`AksharaManeDbContext` represents a unit of work/session with four DbSets and applies configurations from its assembly. DI registers it with SQL Server. The same scoped instance is shared by repositories in one API scope.

### Why use migrations?

Migrations version schema changes in code. The repository has four migration classes, including initial tables, order module changes, an empty authentication migration, and cancellation fields. Apply them deliberately to each environment; the pipeline does not apply them automatically.

### How are entities related?

Category has many Books; Book belongs to Category. Order has a BookId/Book reference; delete behavior is Restrict. A current model snapshot also contains an extra optional BookId1 relation, so this relationship should be reconciled before relying on schema drift assumptions.

### What is `AsNoTracking` for?

Read-only listing, lookup, and dashboard queries do not need change tracking; no-tracking avoids tracking overhead. Update paths opt into tracked entities so setting stock/status and calling SaveChanges persists changes.

### Where is `Include` used?

Book repository includes Category; order repository includes Book. Application maps related names/images and validates category activity without separate explicit lookups in those paths.

### Are there explicit transactions?

No `BeginTransaction` is present. EF Core wraps a single `SaveChangesAsync` in a transaction when needed. Because repositories share one scoped context, order and stock changes are saved together. There is no concurrency token or explicit retry strategy for stock races.

### What about query performance?

Lists project to DTOs and use server-side count/page operations. Unique and FK indexes exist. There is no caching; dashboard makes multiple aggregate queries; search uses `Contains`; and no custom indexes for search/date/status are shown. Measure plans before adding indexes.

## 19. SQL Questions

### What are the main tables?

AdminUsers, Categories, Books, and Orders. Each has an integer identity primary key. Orders store customer contact/address and a single book/quantity; they are not split into Order and OrderLine tables.

### Explain the joins.

Book joins to Category through `CategoryId`; Order joins to Book through `BookId`. The admin list includes Book to show title/image. The category-to-books and book-to-orders relationships are protected by Restrict deletes.

### What indexes are present?

Unique indexes for AdminUsers.Email, Categories.Name, and Orders.OrderNumber. The CategoryId and BookId foreign keys are indexed. The model snapshot also has an index on BookId1 due to the extra relationship.

### Are stored procedures used?

No stored procedures are referenced. Data access is EF Core LINQ.

### Is the model normalized?

Catalog and order references avoid repeating book/category definitions in every order. Orders do snapshot UnitPrice and TotalAmount so later book price changes do not change historical order totals. Customer address/contact are stored on each order. There is no normalized customer account table because customers do not authenticate.

## 20. React Questions

### How are components organized?

Top-level routing is in `App.jsx`; shared page chrome is in customer/admin layouts; feature screens are grouped by customer/admin; reusable book card/category sidebar/loading spinner components sit in `components`; API calls live in service modules.

### What state management is used?

Local `useState` per page for forms/loading/results and React Context for admin auth. There is no Redux, Zustand, React Query, or global data cache.

### How are routes protected?

`ProtectedRoute` reads `isAuthenticated` from Context and redirects to `/admin/login`, preserving a return pathname. It protects client navigation only. The backend must independently authorize every admin controller.

### How are forms validated?

Native required/type/min/max attributes plus explicit frontend phone/pincode/stock checks. Backend DTO annotations and use-case validation are authoritative. Error interceptor extracts ProblemDetails/validation errors into toast messages.

### What does Vite do here?

Vite serves the SPA at port 5173 and creates the production static bundle. `VITE_*` variables are embedded at build time; correct production values must be supplied in the pipeline environment. The public directory is copied to `dist`.

### How are errors and loading states presented?

Many pages display `LoadingSpinner` while waiting and use Toastify for API errors/success. Error handling is inconsistent in initial category/admin load functions, where a rejected promise may not be caught by the page.

### Is there a cart?

No cart flow is implemented. The buy page purchases a selected book with a quantity of 1–10 and captures delivery details for COD.

## 21. Azure Questions

### What runs where?

Per repository docs and YAML: React static build to Static Web Apps, ASP.NET Core API to Linux App Service, SQL Server database to Azure SQL. The browser calls the API over HTTPS.

### Where do settings come from?

The API reads standard configuration sections for SQL, JWT, email, and frontend origin. Repository docs say production settings live in App Service configuration; the YAML passes two public Vite build variables and deployment credentials by variable reference. Actual current Azure values are not visible in Git and must never be guessed or printed.

### Is there a slot or automatic rollback?

Not in checked-in YAML. Slots, approvals, environment checks, backup, and rollback are recommendations, not implemented steps. API rollback and schema rollback are separate because a binary rollback does not reverse an applied SQL migration safely.

### How would you monitor it?

Use App Service startup/runtime logs and `/health`, Azure SQL metrics, and browser/network checks. The docs say an Application Insights exercise was done and disconnected; verify a current telemetry resource/SDK before claiming production monitoring is active.

## 22. Azure DevOps Questions

### CI vs CD?

CI is the automated restore/build/test/lint/build validation. CD is the deployment of the API artifact and frontend `dist` to Azure targets. In this YAML, both are in one main-branch pipeline.

### What is the artifact?

The API publish directory is staged and published as `aksharamane-api`. The frontend `dist` is passed directly to its deployment task rather than published as a named pipeline artifact.

### What is build-time vs runtime configuration?

Vite values are compiled into JS during `npm run build`, so they must be set in the pipeline before the build. API settings are read at runtime from ASP.NET Core providers such as App Service application settings. Never put secrets in a frontend variable.

### What authentication does the service connection use?

The README/deployment notes describe an `AksharaMane-Azure` service connection using Workload Identity Federation. The YAML references the connection but does not declare the external federation setup. WIF exchanges workload identity for short-lived Azure access and avoids repository-stored long-lived Azure client secrets; authorization scope still needs least-privilege setup.

### What happens when a task fails?

No `continueOnError` or custom condition is set. By default later dependent sequential steps do not proceed after a failed task. The YAML has no explicit approval gate, environment, post-deployment check, or rollback action.

## 23. Scenario-Based Questions

### 1. API works locally but returns 503 in Azure. What do you check?

Check App Service startup logs and deployment result first, then required settings (`Jwt`, SQL connection, and any email/frontend configuration needed by a path), SQL health/connectivity, runtime stack, and `/health`. The repository documents missing production configuration as an incident and startup has fail-fast JWT/connection-string checks. Correct the external setting, restart/redeploy, and confirm health. Do not print secret values.

### 2. Frontend loads but API calls fail. What do you check?

Inspect Network request URL and status. Confirm the Vite production variables were passed during the build, then compare the browser origin with API CORS configuration and check API health. A local URL embedded in a production bundle is a documented project issue.

### 3. Browser shows a CORS error. What is happening?

The browser is enforcing cross-origin response rules. Check exact Origin and preflight response, allowed origin including scheme and hostname, and whether the API response includes CORS headers. A missing/incorrect origin is separate from 401 auth. Project notes document a trailing-slash mismatch.

### 4. React route works locally but returns 404 in production.

The static host must route unknown SPA paths back to `index.html`. Verify `staticwebapp.config.json` reached the deployed artifact and directly refresh the route. Do not change API routes to fix a static-host fallback problem.

### 5. Frontend calls localhost after deployment.

Check the built JS and request URL. `appConfig.js` has local defaults and Vite embeds variables at build time. Add/repair public production API/file-base variables in pipeline build environment, rebuild `dist`, deploy, and verify in Network tools.

### 6. Pipeline passes but deployment fails.

Build success only proves code compilation. Inspect the failing Azure task, target path/name, service connection authorization, WIF/service principal role, and SWA deployment token variable availability. Confirm permission scopes and artifact paths; do not rotate or expose credentials without evidence.

### 7. Build passes but app crashes after deploy.

Check App Service startup logs, runtime settings, target framework/runtime stack, missing app settings, database reachability, and migration/schema compatibility. Build artifacts do not contain external production configuration.

### 8. Database works locally but fails in Azure.

Verify server/database endpoint, runtime connection string key, firewall/network rules, authentication mode/identity, and SQL health check. Compare setting names, not secret values. YAML does not configure database network access or run migrations.

### 9. Login returns 401.

Determine whether `/login` rejected credentials/account state or a later bearer request failed token validation. Inspect request, response, active admin record, token issuer/audience/expiry, and signing configuration. Check `[Authorize]` on the endpoint. Avoid recording password or JWT contents.

### 10. Login returns 500.

Use server log trace and startup/runtime exceptions. Missing or invalid database/JWT configuration can fail startup; DB errors can fail lookup. The login action itself validates required fields through DTO annotations. Distinguish 500 configuration/runtime fault from expected 401 credential rejection.

### 11. Application suddenly becomes slow.

Measure endpoint latency and DB duration, then inspect SQL plans, data volume, dashboard aggregate queries, and network dependencies. Current app has no cache; do not add one before finding a hot path.

### 12. Deployment introduced a production bug.

Stop further rollout, identify commit/artifact and blast radius, compare runtime config/schema, and use logs/health and a reproducible symptom. The checked-in pipeline has no automatic rollback. Redeploy the last known-good artifact if compatible; treat schema rollback separately.

### 13. How would you roll back?

Use a known-good API artifact and frontend build, confirm compatibility with current DB schema and settings, redeploy, then smoke-test. Recommend slots and an explicit release/rollback runbook, but do not say they exist in the YAML.

### 14. How would you secure pipeline secrets?

Use secret variables or a secret store for deployment tokens and runtime credentials; limit pipeline permissions and service-connection scope; prefer WIF; prevent secret echoing; keep `VITE_*` limited to non-secret public config; rotate any exposed values.

### 15. How would you improve production readiness?

First secure all admin API controllers, remove demo credential defaults, add meaningful tests, reconcile EF relationship/migrations, and make uploads durable. Then add order concurrency protection, login abuse controls, observability/alerts, and smoke/rollback gates.

## 24. 30-Second Project Answer

“AksharaMane is a full-stack bookstore built with React and an ASP.NET Core API. Customers browse books and place Cash on Delivery orders without an account, then track or cancel eligible orders using their order number and contact details. The API uses Application services, EF Core, and SQL Server; admins have catalog and order workflows with JWT-based access on some controllers. The repository includes an Azure DevOps pipeline for backend and frontend build and deployment. I’m careful to distinguish what the code implements from what the Azure deployment notes describe.”

## 25. 1-Minute Project Answer

“AksharaMane is a small online bookstore with a React/Vite UI and an ASP.NET Core Web API targeting .NET 10. The frontend has public category/book browsing, book details, COD checkout, order success, and order tracking/cancellation screens. It also has admin login, dashboard, book/category management, and order management.

“The backend is split into API, Application, Domain, Infrastructure, Persistence, and Tests. Application services enforce catalog and order rules; EF Core repositories persist to SQL Server. An order stores the selected book and price, checks stock, decrements inventory, and sends an email best-effort. JWT protects the dashboard and admin-order endpoints. The Azure pipeline restores/builds/tests and publishes the API, builds React with Vite environment values, and deploys to App Service and Static Web Apps. The most important improvement I identified is ensuring every admin API controller has server-side authorization; frontend route guards alone do not secure endpoints.”

## 26. 2-Minute Project Answer

“AksharaMane solves a basic bookstore workflow: customers can browse a catalog, see book details, place a COD order with delivery information, and track or cancel an eligible order without registering. Administrators can manage books and categories, view dashboard summaries, and move orders through Placed, Confirmed, Shipped, Delivered, or Cancelled.

“The frontend is React 18 with React Router, Axios, Bootstrap and custom CSS. `App.jsx` defines customer and admin routes. Auth Context keeps admin session state, and Axios adds the Bearer token. API calls are split into service files. The backend is ASP.NET Core with a thin controller layer, Application services and DTOs, a Domain model, Infrastructure implementations for JWT/password hashing/email/local image storage, and Persistence repositories/EF Core/SQL Server.

“For order creation, the API validates the request, loads an active book and category, checks available stock, calculates the total from the stored book price, creates a Placed COD order, and decrements stock in the same EF save. It then tries to send email; SMTP failure is logged without undoing the saved order. Tracking and cancellation require order number and matching email or phone. The database has unique indexes for admin email, category name, and order number and restrictive foreign keys.

“The YAML pipeline runs backend restore/build/test/publish, frontend npm install/lint/build, and Azure deployment tasks. The repository documents Static Web Apps, App Service, Azure SQL and WIF, but external Azure settings are not all verifiable from YAML. In a production review I would close the missing authorization on book/category controllers, replace demo bootstrap credentials, add real tests and concurrency protection, and resolve the extra `BookId1` relationship in the EF snapshot.”

## 27. 5-Minute Technical Explanation

Start at the user experience: the customer home and book pages load active catalog data from the API. `bookService` and `categoryService` call Axios, which uses `VITE_API_BASE_URL`; a separate file base URL builds image links. The order page loads one book, collects customer details, checks phone/pincode/stock in the browser, and posts a create-order DTO. The API repeats validation because browser validation is not trusted. No customer account or cart is involved.

On the backend, controllers bind request DTOs and call Application interfaces. `[ApiController]` handles annotation failures as 400 ProblemDetails. Application services query repository contracts. Those contracts are implemented in Persistence with EF Core. `AksharaManeDbContext` applies configuration classes and uses SQL Server. The order service loads a tracked book, ensures it and its category are active, checks stock, stores a price snapshot and COD/Placed values, decrements stock, adds the order, and calls SaveChanges. Since the repositories share a scoped context, both tracked changes are included in the save. The order is reloaded with its Book for the response and email. SMTP is best-effort: errors are logged and swallowed after the order is saved.

Customer tracking/cancellation is anonymous but requires both an order number and either email or phone. The backend normalizes the order number, compares email case-insensitively or phone digits, and returns the same not-found result on mismatch. Cancellation is blocked for shipped/delivered/already-cancelled orders, records cancellation data and restores stock. A fixed-window limiter applies to the three public order endpoints.

For admin login, the API finds an active admin, verifies the password hash, and issues an HMAC-SHA256 JWT with identity and role claims. Bearer middleware validates signature, issuer, audience and lifetime. The React Context stores token/admin in localStorage; Axios sends a Bearer header. This improves UX but localStorage is exposed to XSS. More critically, the frontend guard is not sufficient: Dashboard and Orders controllers have `[Authorize(Roles="Admin")]`, but AdminBooksController and AdminCategoriesController do not. That gap needs fixing at the API layer.

The database has AdminUsers, Categories, Books and Orders. Relationships are Category-to-Books and Book-to-Orders with restrictive delete behavior. Unique indexes protect email, category name and order number. `IsActive` implements visibility; deletes are physical. Migrations exist, but the current snapshot has an extra optional BookId1 relationship alongside BookId, so schema and model history need reconciliation. There are no meaningful tests; the only xUnit fact is empty.

Deployment YAML triggers on `main` using Ubuntu, .NET 10 and Node 20. It restores, builds, tests, publishes the API artifact, runs npm ci/lint/build, passes two Vite variables, deploys `dist` to Static Web Apps, and deploys the API to Linux App Service using an Azure connection. The repo docs describe Azure SQL and WIF. Build-time Vite URLs differ from runtime API settings, and neither deployment task automatically proves correct configuration. The docs record issues with missing config/503, SQL connectivity, SPA fallback, localhost URLs and exact CORS origin; describe these as documented incidents, not things inferred from code logs.

## 28. My Contribution

Individual contribution cannot be attributed from the repository alone. Use the structure below only after replacing each item with work you personally performed:

| Area | Evidence-backed project work to discuss | Personal ownership |
|---|---|---|
| Backend | API controllers, Application use cases, DTOs, exception middleware, JWT, email, file handling | Not confirmed from repository; state your actual role |
| Frontend | React routes/pages, auth context, Axios services, catalog/admin screens, Vite config | Not confirmed from repository; state your actual role |
| Database | EF Core entities/configuration, SQL Server mappings, migrations and repositories | Not confirmed from repository; state your actual role |
| Azure | YAML deploy tasks target Static Web Apps and App Service; docs describe Azure SQL | External Azure changes require your own confirmation |
| CI/CD | Pipeline YAML and a backend Jenkinsfile are present | Not confirmed from repository; do not claim pipeline authorship unless true |
| Troubleshooting | Repository notes describe config/503, SQL, SPA routing, localhost build config and CORS incidents | Explain only issues you personally investigated |
| Testing | xUnit project exists, but currently contains only an empty fact | Do not claim meaningful automated coverage |
| Security | JWT/password hash and some role checks exist; admin book/category API authorization is missing | Describe your review/fix only if personally performed |

An honest interview answer can be: “I worked on [specific work I personally did]. The wider project includes [brief system description]. One issue I learned from was [incident I personally verified], and I can explain the exact diagnosis and fix.”

## 29. Production Improvement Questions

| Current implementation | Why improve it | Recommended improvement | Interview answer |
|---|---|---|---|
| Book/category admin API controllers lack `[Authorize]` | Direct API requests bypass frontend route guards | Require Admin role server-side and test 401/403 plus successful admin calls | “I treat frontend guards as UX only and enforce authorization at every backend endpoint.” |
| Demo admin values appear in seeding/UI | Shared defaults are unsafe for production bootstrap | Remove UI prefill/demo display; provision and rotate a one-time credential via secure process | “Bootstrap credentials should be temporary, secret, and rotated.” |
| One empty xUnit fact | Business rules have no regression protection | Add service unit tests, API integration tests and frontend form/error tests | “I would start with stock, transition, and access-control boundaries.” |
| Extra `BookId1` in migration snapshot | Relationship/schema drift may produce confusing data or migrations | Reconcile inverse navigation/configuration and generate a reviewed corrective migration | “I compare model, snapshot, and database before applying a fix.” |
| No explicit order concurrency token | Two requests can observe the same stock and oversell | Add row version or atomic conditional stock update and retry/conflict behavior | “Stock correctness requires concurrency, not just a pre-check.” |
| Local disk image uploads | App Service instances/files may be ephemeral or inconsistent when scaled | Use durable object storage, validate file content, and manage cleanup | “Persistent user media belongs in shared durable storage.” |
| Login has no shown rate limit/lockout | Public credential endpoint can be brute-forced | Add login throttling, lockout policy, monitoring and safe error policy | “Rate limiting should include authentication endpoints.” |
| Swagger enabled unconditionally | Public API discovery may be undesirable in some deployments | Gate by environment or protect access according to threat model | “Documentation exposure is a deployment decision; current code enables it everywhere.” |
| Only generic `/health`, no smoke/rollback in YAML | A successful deploy task does not prove the service works | Add post-deploy smoke test, readiness distinction, alerting and rollback procedure | “Deployment success and application health are separate signals.” |
| No Key Vault/managed identity declaration | Secret lifecycle and SQL credential handling remain external/manual | Prefer managed identity for Azure SQL where supported and Key Vault references | “These are recommendations; they are not configured in this repo.” |
| No deployment slots or explicit rollback | Releases may have downtime and recovery is manual | Add staging slot, health gate, swap and documented artifact rollback | “Slots are a future improvement, not a current pipeline feature.” |
| Dashboard performs multiple aggregate queries; no cache | Could become expensive as data grows | Measure SQL plans; add targeted indexes/cache only after profiling | “I would tune based on metrics rather than assume a bottleneck.” |
| Frontend stores JWT in localStorage | Script injection can expose tokens | Consider secure HttpOnly cookie-based auth with CSRF protections, or harden XSS controls | “Storage choice must balance SPA flow and XSS/CSRF threats.” |
| Search uses contains and only basic indexes | Large catalog search may scan | Add appropriate indexes/full-text search after measuring representative queries | “The current catalog size does not prove a performance problem.” |
| CORS has one configurable origin and localhost | Deployment misconfiguration can block UI; broadening to `*` is unsafe | Validate production origin in deployment smoke checks; keep exact origins | “CORS is an origin allow-list, not an authorization system.” |
| Migrations are not run or checked by pipeline | App and schema could diverge at deploy time | Plan expand/contract migrations and gated migration execution with backup/rollback plan | “Schema changes have a separate lifecycle from application artifact rollback.” |

### Resume / interview talking points

- Built or contributed to a React and ASP.NET Core bookstore application, describing only your verified contribution.
- Discussed catalog, admin CRUD, COD order, order tracking and cancellation use cases.
- Used EF Core repositories, SQL Server entity configuration, relational constraints and migrations.
- Implemented or reviewed JWT admin authentication, password hashing, role-based access, and API security boundaries.
- Integrated local book-cover upload and SMTP order/status notifications through interfaces.
- Worked with Azure DevOps YAML for .NET restore/build/test/publish and React npm/lint/build plus Azure deployment tasks.
- Diagnosed or studied documented deployment issues: missing App Service configuration, SQL access, SPA deep-link fallback, Vite localhost URL, and exact CORS origin.
- Be transparent that the current test class is empty and name the tests you would add; do not claim coverage that is not present.

## 30. 50+ Rapid-Fire Questions

1. **Q: What does AksharaMane sell?** A: Books through a small catalog and COD order flow.
2. **Q: Does a customer need an account?** A: No customer login is implemented.
3. **Q: Is there a cart?** A: No; the buy page orders one selected book with a quantity.
4. **Q: Which payment method exists?** A: Cash on Delivery only.
5. **Q: What is the API framework?** A: ASP.NET Core Web API targeting .NET 10.
6. **Q: What is the frontend?** A: React 18 with Vite.
7. **Q: Which router is used?** A: React Router.
8. **Q: Which HTTP client is used?** A: Axios.
9. **Q: Which database?** A: SQL Server through EF Core.
10. **Q: What are the backend projects?** A: API, Application, Domain, Infrastructure, Persistence and Tests.
11. **Q: Where are use cases?** A: Application services.
12. **Q: Where are entities?** A: Domain.
13. **Q: Where is `DbContext`?** A: Persistence.
14. **Q: What is the context called?** A: `AksharaManeDbContext`.
15. **Q: Which DbSets exist?** A: AdminUsers, Categories, Books and Orders.
16. **Q: What does the order store?** A: One book, quantity, price snapshot, total, customer and delivery data, payment and status.
17. **Q: How is order total calculated?** A: Book price multiplied by requested quantity in `OrderService`.
18. **Q: When is stock reduced?** A: During COD order creation before the shared SaveChanges call.
19. **Q: When is stock restored?** A: When customer/admin cancellation succeeds.
20. **Q: What is the initial order status?** A: Placed.
21. **Q: What are valid order states?** A: Placed, Confirmed, Shipped, Delivered and Cancelled.
22. **Q: Can a shipped order be cancelled?** A: No, the service rejects cancellation after shipping.
23. **Q: How does customer tracking identify an order?** A: Order number plus matching email or phone.
24. **Q: How is phone match normalized?** A: Non-digit characters are removed before comparison.
25. **Q: What protects public order calls?** A: Fixed-window, per-remote-IP rate limit of 10 requests/minute.
26. **Q: Is login rate-limited?** A: No login rate-limit attribute/policy is shown.
27. **Q: How is password verification implemented?** A: ASP.NET Core `PasswordHasher<object>`.
28. **Q: How are JWTs signed?** A: HMAC SHA-256 with symmetric key configuration.
29. **Q: What JWT checks are enabled?** A: Issuer, audience, expiry and signing key.
30. **Q: What claims are added?** A: Subject, identifier, name, email, role and JTI.
31. **Q: Where does React store the admin token?** A: localStorage.
32. **Q: Does ProtectedRoute secure API endpoints?** A: No; it only guards client-side navigation.
33. **Q: Which admin endpoints have role authorization?** A: Dashboard and order controllers.
34. **Q: Which admin controllers lack `[Authorize]`?** A: Books and categories.
35. **Q: What does `[ApiController]` provide?** A: Binding conventions and automatic 400 for invalid model state.
36. **Q: What does global exception middleware do?** A: Maps application exceptions to problem details and status codes.
37. **Q: How is a not-found application error returned?** A: HTTP 404.
38. **Q: How is a conflict returned?** A: HTTP 409.
39. **Q: What status does rate limiting return?** A: HTTP 429.
40. **Q: Is Swagger environment-gated?** A: No; current `Program.cs` enables it unconditionally.
41. **Q: What does `/health` check?** A: It includes an EF DbContext database check.
42. **Q: How are admin email/category/order numbers protected from duplicates?** A: Unique database indexes.
43. **Q: What is the category delete behavior?** A: Restrict while books reference the category.
44. **Q: Is soft delete implemented?** A: No; `IsActive` hides records and delete methods physically remove them.
45. **Q: What is the image size limit?** A: 5 MB.
46. **Q: Which image extensions are allowed?** A: JPG, JPEG, PNG and WEBP.
47. **Q: Where are images stored?** A: Local webroot under `uploads/books`.
48. **Q: Does the app send order emails?** A: Yes, via SMTP/MailKit; send failures are logged and swallowed.
49. **Q: What is the frontend loading UX?** A: A shared spinner plus page-local state.
50. **Q: How are user-facing API errors shown?** A: Axios converts API errors and pages commonly show Toastify messages.
51. **Q: What are the public catalog routes?** A: `/api/books` and `/api/categories` routes.
52. **Q: What is Vite’s API URL default?** A: A local HTTPS API URL; production should pass `VITE_API_BASE_URL` at build time.
53. **Q: Are Vite variables secrets?** A: No; they are embedded in public frontend output.
54. **Q: How are SPA deep links handled?** A: Static Web Apps config falls back to `/index.html`.
55. **Q: What triggers Azure Pipelines?** A: Push/change on `main` per YAML trigger.
56. **Q: Which hosted agent is used?** A: `ubuntu-latest`.
57. **Q: What Node version does YAML request?** A: Node.js 20.x.
58. **Q: What does the pipeline publish as artifact?** A: The API publish directory as `aksharamane-api`.
59. **Q: Is frontend `dist` published as a named artifact?** A: No; it is deployed directly by the SWA task.
60. **Q: What Azure targets are in YAML?** A: Static Web Apps and Linux App Service.
61. **Q: Does YAML apply EF migrations?** A: No.
62. **Q: Does YAML include a rollback task?** A: No.
63. **Q: Is WIF configured in YAML?** A: The docs describe it; YAML references a service connection but does not declare federation setup.
64. **Q: What backend tests exist?** A: One empty xUnit fact; no meaningful behavior is covered.
65. **Q: Are there integration tests?** A: None are present in the test project.
66. **Q: Are there explicit transaction blocks?** A: No; EF SaveChanges supplies its normal transaction behavior.
67. **Q: Is stock concurrency handled?** A: No row-version/atomic reservation strategy is visible.
68. **Q: What extra relationship is in the model snapshot?** A: An optional `BookId1` order-to-book relationship in addition to `BookId`.
69. **Q: Is Application fully independent of EF?** A: No; it references EF Core and repository interfaces expose `IQueryable`.
70. **Q: What is a safe first security improvement?** A: Add backend Admin authorization to book/category admin controllers and test it.

## 31. Final Interview Revision

Remember these distinctions:

- **Implemented:** React catalog/admin UI; ASP.NET Core controllers/services; SQL Server EF model; JWT issuance/validation; some role-protected endpoints; COD orders, tracking/cancellation, local book image upload, SMTP email; fixed-window public order limiter; Swagger and DB health check; Azure YAML build and deployment tasks.
- **Documented externally/history:** Azure SQL/App Service/Static Web Apps resources, WIF, Application Insights exercise, and the reported deployment incidents. Verify current Azure state before saying it is active.
- **Not implemented or not proven:** customer accounts, online payments, cart, meaningful automated tests, API authorization on book/category admin controllers, order concurrency protection, object storage, Key Vault/managed identity declaration, deployment slots, rollback task, pipeline migration step, active Application Insights integration.
- **High-priority review findings:** missing backend authorization on admin books/categories; demo bootstrap credential workflow; empty test; `BookId1` model-snapshot relationship; local disk file durability; no stock concurrency token; localStorage token exposure; incomplete login throttling and production smoke/rollback checks.
- **Interview discipline:** speak to the source, separate recommendations from shipped features, do not quote secrets, and describe personal contributions only when you can confirm them.

### Suggested closing answer

“The project gave me a practical way to connect frontend workflows, API use cases, relational persistence, authentication, and deployment. I can explain the request path and where each rule lives. I also reviewed the gaps honestly: a frontend guard is not backend authorization, the test project is not yet meaningful, and production configuration/deployment reliability needs explicit verification. My next steps would be to close the admin API access gap, add tests for order and auth boundaries, and reconcile the EF model/migrations before expanding the system.”

