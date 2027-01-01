# DevOps-30 — End-to-End Azure DevOps Project

## Final Day of the 30-Day DevOps Learning Plan

Today we bring everything together using **AksharaMane** as the complete case study.

The goal is to make you capable of explaining the entire system from:

**Developer → GitHub → Azure DevOps → Azure → Production → Monitoring → Recovery**

---

# 1. The Complete Architecture

```text
                         DEVELOPER
                             │
                             ▼
                          Git/GitHub
                             │
                             ▼
                    Azure DevOps Pipeline
                             │
                ┌────────────┴────────────┐
                │                         │
                ▼                         ▼
           Backend CI                 Frontend CI
                │                         │
       .NET Restore/Build/Test      npm ci / Lint / Build
                │                         │
           dotnet publish                │
                │                         │
                ▼                         ▼
          API Artifact                 dist/
                │                         │
                │                         ▼
                │                Azure Static Web App
                │                         │
                │                         ▼
                │                      Users
                │
                ▼
        Azure App Service
                │
                ▼
            Azure SQL
```

Monitoring and operational controls sit around the deployed system:

```text
                 Monitoring
                     │
          ┌──────────┴──────────┐
          ▼                     ▼
      Frontend                Backend
                                │
                                ▼
                              SQL
```

---

# 2. Step 1 — Developer Changes Code

Suppose you implement:

```text
New API endpoint
New business logic
New React page
Bug fix
```

The changes exist locally.

```text
Working Directory
       ↓
Git
```

You review the changes and commit them.

```bash
git add .
git commit -m "Implement new feature"
```

---

# 3. Step 2 — Push to GitHub

```bash
git push origin main
```

Now:

```text
Developer
   ↓
GitHub
```

GitHub becomes the source of truth for the repository.

---

# 4. Step 3 — Pipeline Trigger

Your Azure DevOps pipeline contains:

```yaml
trigger:
- main
```

Therefore:

```text
GitHub
   ↓
Push to main
   ↓
Azure DevOps
   ↓
Pipeline starts
```

This is the beginning of CI/CD automation.

---

# 5. Step 4 — Build Agent

Azure DevOps allocates a hosted agent.

Your pipeline specifies:

```yaml
pool:
  vmImage: 'ubuntu-latest'
```

The agent executes your pipeline instructions.

```text
Azure DevOps
     ↓
Build Agent
     ↓
Execute YAML
```

---

# 6. Step 5 — Backend CI

The backend pipeline performs:

```text
Install .NET 10
      ↓
dotnet restore
      ↓
dotnet build
      ↓
dotnet test
      ↓
dotnet publish
```

Each stage provides a quality gate.

---

# 7. Step 6 — Restore

The agent restores NuGet packages.

```text
.csproj
   ↓
NuGet
   ↓
Dependencies
```

If restore fails:

```text
Restore ❌
   ↓
Pipeline stops
```

No deployment should happen.

---

# 8. Step 7 — Build

The compiler builds the application.

```text
C# Source
   ↓
Compiler
   ↓
Assemblies
```

If compilation fails:

```text
Build ❌
```

The pipeline stops.

---

# 9. Step 8 — Automated Tests

The pipeline executes xUnit tests.

```text
Build
 ↓
Tests
 ↓
All pass?
```

If:

```text
Tests ❌
```

deployment should stop.

This is one of the most important principles of CI.

---

# 10. Step 9 — Publish

After successful validation:

```text
dotnet publish
```

creates deployable backend output.

That output becomes:

```text
aksharamane-api
```

the pipeline artifact.

---

# 11. Step 10 — Frontend CI

The React application follows a different build process:

```text
Node.js
   ↓
npm ci
   ↓
npm run lint
   ↓
npm run build
```

The result:

```text
dist/
```

---

# 12. Step 11 — Production Frontend Configuration

The frontend needs to know where the production API lives.

Therefore the pipeline provides:

```text
VITE_API_BASE_URL
VITE_FILE_BASE_URL
```

during the Vite build.

Remember:

> Vite environment variables are build-time configuration.

The production frontend should contain the Azure API URL—not localhost.

---

# 13. Step 12 — Frontend Deployment

The generated:

```text
dist/
```

is deployed to:

```text
Azure Static Web App
```

Production:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

---

# 14. Step 13 — Backend Deployment

The backend artifact is deployed to:

```text
Azure App Service
```

Application:

```text
aksharamane-api-2026
```

Production API:

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net
```

---

# 15. Step 14 — Backend Configuration

When App Service starts the API, it receives runtime configuration such as:

```text
Jwt__Key
Jwt__Issuer
Jwt__Audience
Frontend__Url
DefaultConnection
```

These aren't hard-coded into the application.

The flow is:

```text
Azure App Service
        ↓
Environment configuration
        ↓
IConfiguration
        ↓
ASP.NET Core
```

---

# 16. Step 15 — Database

The backend communicates with:

```text
Azure SQL
```

The complete request flow:

```text
Browser
   ↓
React
   ↓
ASP.NET Core API
   ↓
EF Core
   ↓
Azure SQL
```

The browser never directly connects to SQL.

---

# 17. Step 16 — CORS

The frontend and backend have different origins.

Therefore the API needs appropriate CORS configuration.

```text
Frontend
https://ashy-flower-05e6a5300.5.azurestaticapps.net

          ↓

Backend
Azure App Service
```

The backend allows the frontend origin.

---

# 18. Step 17 — Authentication

The login flow is:

```text
React
   ↓
Login API
   ↓
Validate credentials
   ↓
Generate JWT
   ↓
Client receives token
   ↓
Protected API request
   ↓
JWT validation
```

JWT configuration includes:

```text
Issuer
Audience
Signing key
Expiration
```

---

# 19. Step 18 — SPA Routing

React has routes such as:

```text
/
/login
/admin
/admin/login
```

Azure Static Web Apps needs to route application paths back to:

```text
/index.html
```

The configuration:

```text
staticwebapp.config.json
```

provides the required navigation fallback.

---

# 20. Step 19 — Monitoring

A production application must be observable.

We want to know:

```text
Request count
Failures
Response time
Exceptions
Dependencies
Availability
```

Application Insights can provide these signals.

---

# 21. Step 20 — Failure Handling

Imagine something goes wrong.

### Build failure

```text
Build ❌
 ↓
Stop
```

### Test failure

```text
Test ❌
 ↓
Stop
```

### Deployment failure

```text
Deployment ❌
 ↓
Investigate
 ↓
Recover
```

### Runtime failure

```text
Deployment ✅
 ↓
Application ❌
 ↓
Monitoring
 ↓
Investigate
 ↓
Fix / Rollback
```

---

# 22. Complete Production Lifecycle

```text
                     DEVELOPER
                         │
                         ▼
                       Git
                         │
                         ▼
                      GitHub
                         │
                         ▼
               Azure DevOps Trigger
                         │
                         ▼
                   Build Agent
                         │
             ┌───────────┴───────────┐
             ▼                       ▼
         Backend                 Frontend
             │                       │
          Restore                 npm ci
             │                       │
           Build                  Lint
             │                       │
           Test                   Build
             │                       │
         Publish                  dist
             │                       │
          Artifact                   │
             │                       │
             └───────────┬───────────┘
                         │
                         ▼
                    DEPLOYMENT
                   /           \
                  ▼             ▼
          Azure App Service   Static Web App
                  │             │
                  ▼             ▼
              Azure SQL      End Users
                  │
                  ▼
              Monitoring
```

---

# 23. Where Security Fits

Security isn't one separate step.

It exists throughout the pipeline.

```text
Git
 ↓
Branch protection
 ↓
Pipeline
 ↓
Service connection
 ↓
Secrets
 ↓
Deployment
 ↓
Runtime
 ↓
Database
```

Important practices:

```text
Least privilege
Workload Identity Federation
Secret variables
Key Vault
HTTPS
Authentication
Authorization
Restricted CORS
```

---

# 24. Where Environments Fit

A mature deployment can look like:

```text
Feature Branch
      ↓
Pull Request
      ↓
CI
      ↓
Development
      ↓
Staging
      ↓
Approval
      ↓
Production
```

Each environment can have different:

```text
URLs
Databases
Secrets
Configuration
Infrastructure
```

---

# 25. Where Deployment Slots Fit

For App Service:

```text
                 App Service
                     │
              ┌──────┴──────┐
              ▼             ▼
           Staging       Production
              │
           New Version
              │
            Test
              │
            Swap
              │
              └──────────────► Production
```

This can support safer deployments and reduced downtime.

---

# 26. Where Rollback Fits

Suppose:

```text
Version 1 → Good
Version 2 → Bad
```

We need:

```text
Version 2
    ↓
Rollback
    ↓
Version 1
```

Possible approaches:

```text
Previous artifact
Deployment slot swap
Previous release
```

But remember:

> Application rollback and database rollback are separate concerns.

---

# 27. Where Troubleshooting Fits

The troubleshooting process is:

```text
Problem
   ↓
Identify layer
   ↓
Read error
   ↓
Check logs
   ↓
Find root cause
   ↓
Fix
   ↓
Verify
```

Examples encountered in AksharaMane:

```text
503
JWT configuration missing
SQL authentication/configuration
localhost API URL
CORS
SPA routing
```

---

# 28. What You Actually Built

You didn't just learn:

> "Azure DevOps is a CI/CD tool."

You created a workflow where:

```text
GitHub
   ↓
Azure DevOps
   ↓
Build
   ↓
Test
   ↓
Artifact
   ↓
Azure Static Web App
   ↓
Azure App Service
   ↓
Azure SQL
```

You also diagnosed real deployment problems.

That is practical DevOps experience.

---

# 29. Production URLs

### Frontend

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

### Admin Login

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net/admin/login
```

### Backend

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net
```

### Swagger

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/swagger
```

### Health

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/health
```

---

# 30. Complete Azure DevOps Mental Model

```text
                    SOURCE
                      │
                    GitHub
                      │
                      ▼
                    TRIGGER
                      │
                Azure DevOps
                      │
                      ▼
                      CI
                      │
        ┌─────────────┼─────────────┐
        ▼             ▼             ▼
     Restore        Build          Test
        │             │             │
        └─────────────┴─────────────┘
                      │
                      ▼
                   Artifact
                      │
                      ▼
                      CD
                      │
             ┌────────┴────────┐
             ▼                 ▼
        Frontend            Backend
             │                 │
             ▼                 ▼
      Static Web App      App Service
                               │
                               ▼
                           Azure SQL
                               │
                               ▼
                          Monitoring
```

---

# 31. What You Should Now Know

## Git

```text
Branches
Commits
Push
Pull
PR
```

## Azure DevOps

```text
Projects
Pipelines
Agents
Artifacts
Variables
Environments
Approvals
Templates
Conditions
```

## CI/CD

```text
Restore
Build
Test
Publish
Artifact
Deploy
Rollback
```

## Azure

```text
App Service
Static Web Apps
Azure SQL
Service Connections
Application Insights
Deployment Slots
```

## Security

```text
Secrets
Key Vault
Least Privilege
Workload Identity Federation
Managed Identity
HTTPS
CORS
```

## Operations

```text
Logs
Monitoring
Health Checks
Troubleshooting
Scaling
Backup
Recovery
```

---

# 32. Final Interview Question

## "Explain your complete DevOps implementation."

A strong answer:

> "I worked on an AksharaMane application where I used GitHub for source control and Azure DevOps for CI/CD. A push to the main branch triggers the Azure Pipeline. The backend pipeline installs .NET 10, restores dependencies, builds the solution, runs tests and publishes the API as a pipeline artifact. The React frontend is built using Node.js with npm ci, linting and Vite production configuration.
>
> The frontend is deployed to Azure Static Web Apps and the backend artifact is deployed to Azure App Service. The API connects to Azure SQL through runtime configuration. I configured the Azure service connection using Workload Identity Federation and kept sensitive configuration outside source control. I also configured CORS, JWT authentication and SPA routing.
>
> During deployment I handled real issues such as an API 503 caused by missing configuration, a production frontend calling localhost due to incorrect Vite build configuration, CORS configuration issues and SPA routing 404s. I used pipeline logs, application logs, browser Network tools and Azure configuration to identify the root causes.
>
> For a more mature production environment, I would add stronger staging and approval workflows, Key Vault integration, deployment slots, automated monitoring and alerts, security scanning, database migration strategy, backup and disaster recovery planning."

---

# 33. Final DevOps Interview Mindset

Don't say:

> "I know Azure DevOps."

Say:

> "I used Azure DevOps to build and deploy my application."

Don't say:

> "I know CI/CD."

Say:

> "My pipeline restores, builds, tests, publishes an artifact and deploys the application."

Don't say:

> "I know troubleshooting."

Say:

> "When the API returned 503, I checked the application logs, identified missing configuration and fixed the App Service settings."

The second version demonstrates **experience**.

---

# 34. Your 30-Day Journey

You started with:

```text
What is DevOps?
```

You progressed through:

```text
Git
 ↓
Azure DevOps
 ↓
Pipelines
 ↓
CI
 ↓
Artifacts
 ↓
Azure
 ↓
App Service
 ↓
Azure SQL
 ↓
Frontend deployment
 ↓
Environments
 ↓
Approvals
 ↓
Security
 ↓
Monitoring
 ↓
Rollback
 ↓
Troubleshooting
 ↓
Interview preparation
```

And finally:

```text
Complete CI/CD architecture
```

---

# 35. Final Takeaway

The most important DevOps concept is not a specific Azure service.

It is the complete lifecycle:

```text
PLAN
  ↓
CODE
  ↓
COMMIT
  ↓
BUILD
  ↓
TEST
  ↓
PACKAGE
  ↓
DEPLOY
  ↓
MONITOR
  ↓
TROUBLESHOOT
  ↓
RECOVER
  ↓
IMPROVE
```

That is the DevOps mindset.

---

# 🏁 30-Day DevOps Course Completed

You now have a complete project-based story around **AksharaMane** that you can use in interviews.

Your next step should not be learning random Azure services.

It should be:

```text
Revise
   ↓
Practice explaining
   ↓
Troubleshoot scenarios
   ↓
Build confidence
   ↓
Apply for DevOps/.NET roles
```

**DevOps-30 complete.**
