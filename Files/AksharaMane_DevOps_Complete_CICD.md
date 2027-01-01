# DevOps-26 — Complete AksharaMane CI/CD

Today we connect everything into **one complete real-world CI/CD pipeline**.

No practical work today. Focus on understanding **what happens from the moment you write code until users access the application**.

---

## 1. The complete flow

For AksharaMane:

```text
Developer
   ↓
Git
   ↓
GitHub
   ↓
Azure DevOps Pipeline
   ↓
────────────────────────
        CI
────────────────────────
   ↓
Restore
   ↓
Build
   ↓
Test
   ↓
Publish
   ↓
Artifact
   ↓
────────────────────────
       CD
────────────────────────
   ↓
Frontend Deployment ──→ Azure Static Web App
   │
   └──→ Backend Deployment ──→ Azure App Service
                                      ↓
                                  Azure SQL
```

This is the complete picture you should be able to explain in an interview.

---

## 2. Step 1 — Developer writes code

Suppose you add a new API:

```text
POST /api/categories
```

You modify:

```text
AksharaMane.API
AksharaMane.Application
AksharaMane.Domain
AksharaMane.Infrastructure
```

And perhaps React:

```text
AksharaMane-Frontend
```

At this point, nothing has been deployed.

Everything is still local.

---

## 3. Step 2 — Developer commits

You create a Git commit:

```bash
git add .
git commit -m "Add category API"
```

Conceptually:

```text
Working Directory
       ↓
Git Commit
```

Git tracks the change.

---

## 4. Step 3 — Push to GitHub

```bash
git push origin main
```

Now:

```text
Local Computer
      ↓
    GitHub
```

The source code is available remotely.

---

## 5. Step 4 — Azure DevOps detects the push

Your pipeline contains:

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
Pipeline triggered
```

This is the **trigger**.

Important interview concept:

> A pipeline does not necessarily run continuously. It runs when a configured trigger/event occurs.

---

## 6. Step 5 — Build agent starts

Azure DevOps needs a machine to execute your pipeline.

You configured:

```yaml
pool:
  vmImage: 'ubuntu-latest'
```

Azure DevOps provides a hosted build agent.

Think:

```text
Azure DevOps
     ↓
Temporary Build Machine
     ↓
Execute YAML
```

The agent performs the pipeline tasks.

---

## 7. Step 6 — Install .NET

Your project targets .NET 10.

Therefore the pipeline installs the required SDK:

```yaml
- task: UseDotNet@2
```

Conceptually:

```text
Build Agent
    ↓
.NET 10 SDK
```

Now the agent can execute:

```text
dotnet restore
dotnet build
dotnet test
dotnet publish
```

---

## 8. Step 7 — Restore dependencies

The pipeline runs:

```text
dotnet restore
```

This downloads/resolves NuGet dependencies.

For example:

```text
ASP.NET Core
EF Core
Swagger
xUnit
Moq
etc.
```

Flow:

```text
.csproj
   ↓
NuGet dependencies
   ↓
Restore
```

If restore fails:

```text
Pipeline ❌
```

Deployment does not continue.

---

## 9. Step 8 — Build

Next:

```text
dotnet build
```

The compiler checks your C# code.

For example:

```text
Program.cs
Controller.cs
Service.cs
Repository.cs
```

become compiled assemblies.

If there is a compilation error:

```text
Build ❌
   ↓
Pipeline stops
```

This is one of the first safety gates.

---

## 10. Step 9 — Tests

Then:

```text
dotnet test
```

Your xUnit tests execute.

For example:

```text
Test 1 ✅
Test 2 ✅
Test 3 ✅
Test 4 ❌
```

If tests fail:

```text
Pipeline
   ↓
STOP
```

The application should not automatically proceed to deployment.

This is the essence of CI.

---

## 11. Step 10 — Publish

If everything succeeds:

```text
dotnet publish
```

creates deployable output.

Conceptually:

```text
Source Code
     ↓
Restore
     ↓
Build
     ↓
Test
     ↓
Publish
     ↓
Deployable Application
```

---

## 12. Step 11 — Create artifact

The published API files are stored as:

```text
aksharamane-api
```

This is the pipeline artifact.

Think of it as:

> **The exact output that will be deployed.**

This is important because you don't want the deployment stage rebuilding the application differently.

Instead:

```text
CI
 ↓
Create artifact
 ↓
CD
 ↓
Deploy artifact
```

---

## 13. Step 12 — Frontend build

The pipeline also handles the React application.

First:

```text
npm ci
```

This installs dependencies from `package-lock.json`.

Then:

```text
npm run lint
```

Then:

```text
npm run build
```

The Vite build creates:

```text
dist/
```

Conceptually:

```text
React Source
     ↓
npm ci
     ↓
Lint
     ↓
Vite Build
     ↓
dist/
```

---

## 14. Why production API URL matters

Your local application may use:

```text
https://localhost:7120/api
```

But production must use the Azure API URL:

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/api
```

Therefore the pipeline supplies:

```text
VITE_API_BASE_URL
VITE_FILE_BASE_URL
```

during the frontend build.

Remember:

> Vite environment variables are embedded into the frontend during build time.

---

## 15. Step 13 — Deploy frontend

The generated:

```text
dist/
```

is deployed to:

```text
Azure Static Web App
```

Architecture:

```text
React
  ↓
Vite build
  ↓
dist
  ↓
Azure Static Web App
```

Users access:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

---

## 16. Step 14 — Deploy backend

The backend artifact:

```text
aksharamane-api
```

is deployed using:

```text
AzureWebApp@1
```

to:

```text
aksharamane-api-2026
```

which is your Azure App Service.

Flow:

```text
Pipeline Artifact
       ↓
AzureWebApp task
       ↓
Azure App Service
       ↓
ASP.NET Core API
```

---

## 17. Step 15 — Backend starts

Azure App Service starts your ASP.NET Core application.

The application loads:

```text
appsettings.json
       ↓
Environment variables
       ↓
App Service configuration
```

Your runtime configuration includes things such as:

```text
Jwt__Key
Jwt__Issuer
Jwt__Audience
Frontend__Url
DefaultConnection
```

---

## 18. Step 16 — Database connection

When the API needs data:

```text
React
 ↓
API
 ↓
EF Core
 ↓
Azure SQL
```

Azure SQL contains the application data.

The connection information comes from:

```text
DefaultConnection
```

stored in the App Service configuration.

---

## 19. Step 17 — User opens the application

A user opens:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

The Static Web App serves React.

React loads.

The browser needs data.

It calls the API using the production API URL.

---

## 20. Step 18 — CORS

The browser sends:

```text
Origin:
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

The API checks whether this origin is allowed.

Your API has:

```text
Frontend__Url
```

configured to the exact frontend origin.

Therefore:

```text
Browser
   ↓
CORS
   ↓
Allowed ✅
   ↓
API
```

---

## 21. Step 19 — Authentication

Suppose the user logs in.

```text
React
  ↓
POST /api/...
  ↓
ASP.NET Core
  ↓
Validate credentials
  ↓
JWT generated
  ↓
React stores/uses token
```

Subsequent protected requests contain the JWT.

The API validates:

```text
Issuer
Audience
Signature
Expiration
```

---

## 22. Step 20 — Monitoring

Once users start using the application, monitoring becomes important.

We want to know:

```text
Are requests succeeding?
Are requests failing?
How long do requests take?
Are exceptions occurring?
```

Application Insights can provide these signals.

So the complete lifecycle becomes:

```text
Code
 ↓
CI
 ↓
CD
 ↓
Production
 ↓
Monitoring
```

---

## 23. What happens when something fails?

This is extremely important for DevOps.

### Build failure

```text
Build ❌
 ↓
Pipeline stops
```

### Test failure

```text
Tests ❌
 ↓
Deployment doesn't proceed
```

### Deployment failure

```text
Deployment ❌
 ↓
Investigate logs
 ↓
Fix
 ↓
Redeploy
```

### Runtime failure

```text
Deployment succeeded
        ↓
Application fails
        ↓
Monitoring detects problem
        ↓
Rollback / fix
```

---

## 24. Complete lifecycle

You should now visualize this:

```text
                   DEVELOPER
                       │
                       ▼
                    Git Commit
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
          ┌────────────┴────────────┐
          ▼                         ▼
      Backend                    Frontend
          │                         │
      Restore                    npm ci
          │                         │
       Build                      Lint
          │                         │
       Test                       Build
          │                         │
       Publish                     dist
          │                         │
      Artifact                      │
          │                         │
          └────────────┬────────────┘
                       │
                       ▼
                  DEPLOYMENT
                  /         \
                 /           \
                ▼             ▼
       Azure App Service   Static Web App
                │             │
                ▼             ▼
            Azure SQL       React Users
                │
                ▼
            Monitoring
```

---

## 25. The five major areas you learned

You can now divide DevOps into five major areas.

### 1. Source Control

```text
Git
GitHub
Branches
Pull Requests
```

### 2. CI

```text
Restore
Build
Test
Lint
Publish
Artifacts
```

### 3. CD

```text
Deployment
Environments
Approvals
Slots
Rollback
```

### 4. Configuration & Security

```text
Variables
Secrets
Service Connections
Key Vault
Managed Identity
Least Privilege
```

### 5. Operations

```text
Monitoring
Application Insights
Logs
Failures
Troubleshooting
```

---

## 26. Your actual AksharaMane deployment

You have successfully built this:

```text
                  GitHub
                    │
                    ▼
             Azure DevOps
                Pipeline
                    │
        ┌───────────┴───────────┐
        ▼                       ▼
    Backend                  Frontend
        │                       │
 Restore/Build/Test       npm ci/Lint/Build
        │                       │
 Publish Artifact              │
        │                       │
        ▼                       ▼
 Azure App Service      Azure Static Web App
        │
        ▼
    Azure SQL
```

That's a real CI/CD architecture—not just theory.

---

## 27. Interview question

### "Explain your complete CI/CD architecture."

A strong answer:

> "Our source code is hosted in GitHub and Azure DevOps is used for CI/CD. A push to the main branch triggers the Azure Pipeline. The pipeline uses a hosted agent, installs the required .NET SDK and restores, builds and tests the ASP.NET Core solution. After successful validation, the API is published as a pipeline artifact. The React frontend is installed, linted and built using production Vite environment variables. The frontend is deployed to Azure Static Web Apps, while the backend artifact is deployed to Azure App Service. The API uses Azure SQL through runtime configuration stored in App Service. CORS and SPA routing are configured for the production frontend. Secrets are kept outside source control, and monitoring can be provided through Application Insights."

That's the kind of answer that demonstrates **actual hands-on understanding**, rather than simply knowing Azure terminology.

---

## 28. DevOps-26 takeaway

The most important distinction:

```text
CI = Make sure the code is good.
CD = Get the good code to the environment.
Monitoring = Make sure it stays good.
```

And your AksharaMane project now gives you a real example for all three.

---

## Next: DevOps-27

**Production Deployment Review**

We'll review the production architecture, configuration, security, deployment flow, possible weaknesses, and what you would improve before calling AksharaMane a production-ready DevOps setup.
