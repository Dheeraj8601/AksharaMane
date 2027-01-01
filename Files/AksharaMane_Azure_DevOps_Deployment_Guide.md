# AksharaMane — Azure DevOps Deployment Guide

## Purpose

Complete record of the Azure DevOps CI/CD deployment performed for AksharaMane, from GitHub source code through Azure DevOps to the final Azure frontend and backend.

## 1. Source Repository

- GitHub: `https://github.com/Dheeraj8601/AksharaMane.git`
- Branch: `main`
- Local project: `C:\Project\AksharaMane`

## 2. Azure Resources

- Resource Group: `rg-aksharamane-devops`
- Region: Central India
- Backend App Service: `aksharamane-api-2026`
- Frontend Static Web App: `aksharamane-frontend`
- Azure SQL Server: `aksharamane.database.windows.net`
- Azure SQL Database: `free-sql-db-6254670`

## 3. Final Production URLs

### Frontend

https://ashy-flower-05e6a5300.5.azurestaticapps.net

Admin login:

https://ashy-flower-05e6a5300.5.azurestaticapps.net/admin/login

### Backend

API:

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net

Swagger:

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/swagger

Health:

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/health

## 4. Azure DevOps Setup

- Organization: `dheerudheerajs517`
- Project: `AksharaMane`
- GitHub connection: `github.com_Dheeraj8601`
- Azure service connection: `AksharaMane-Azure`
- Authentication: Workload Identity Federation
- Azure service connection scope: `rg-aksharamane-devops`

The architecture is:

```text
GitHub
   ↓
Azure DevOps Pipeline
   ↓
Azure service connection
   ↓
Azure resources
```

## 5. Backend CI

The pipeline performs:

```text
Install .NET 10
   ↓
dotnet restore
   ↓
dotnet build --configuration Release
   ↓
dotnet test
   ↓
dotnet publish
   ↓
Pipeline Artifact
```

Solution:

```text
AksharaMane-Backend/AksharaMane.sln
```

API project:

```text
AksharaMane-Backend/src/AksharaMane.API/AksharaMane.API.csproj
```

Artifact:

```text
aksharamane-api
```

## 6. Frontend CI

The pipeline performs:

```text
Install Node.js 20
   ↓
npm ci
   ↓
npm run lint
   ↓
npm run build
```

Frontend directory:

```text
AksharaMane-Frontend
```

Production Vite variables are supplied by Azure DevOps:

```text
VITE_API_BASE_URL
VITE_FILE_BASE_URL
```

Production values:

```text
VITE_API_BASE_URL=https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/api

VITE_FILE_BASE_URL=https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net
```

The build step passes them into Vite:

```yaml
- script: npm run build
  displayName: 'Build frontend'
  workingDirectory: 'AksharaMane-Frontend'
  env:
    VITE_API_BASE_URL: $(VITE_API_BASE_URL)
    VITE_FILE_BASE_URL: $(VITE_FILE_BASE_URL)
```

Important: `VITE_*` values are build-time values and are embedded into the frontend bundle.

## 7. SPA Routing Fix

The Static Web App initially returned 404 for React routes such as `/admin/login`.

Added:

```text
AksharaMane-Frontend/public/staticwebapp.config.json
```

Content:

```json
{
  "navigationFallback": {
    "rewrite": "/index.html",
    "exclude": [
      "/*.{css,js,png,gif,jpg,jpeg,svg,ico,webp,woff,woff2,ttf,eot}"
    ]
  }
}
```

This allows Azure Static Web Apps to serve `index.html` for React Router routes.

## 8. Frontend Deployment

The pipeline deploys the already-built `dist` directory:

```yaml
- task: AzureStaticWebApp@0
  displayName: 'Deploy frontend to Azure Static Web App'
  inputs:
    azure_static_web_apps_api_token: '$(SWA_DEPLOYMENT_TOKEN)'
    app_location: 'AksharaMane-Frontend/dist'
    skip_app_build: true
```

`SWA_DEPLOYMENT_TOKEN` is stored as a secret pipeline variable and must never be committed or printed.

## 9. Backend Deployment

The published API artifact is deployed with:

```yaml
- task: AzureWebApp@1
  displayName: 'Deploy API to Azure App Service'
  inputs:
    azureSubscription: 'AksharaMane-Azure'
    appType: 'webAppLinux'
    appName: 'aksharamane-api-2026'
    package: '$(Build.ArtifactStagingDirectory)/api'
```

Flow:

```text
dotnet publish
   ↓
aksharamane-api artifact
   ↓
AzureWebApp task
   ↓
aksharamane-api-2026
```

## 10. Backend Runtime Configuration

Azure App Service configuration contains:

```text
Frontend__Url
Jwt__Audience
Jwt__Issuer
Jwt__Key
```

Connection string:

```text
DefaultConnection
```

ASP.NET Core maps:

```text
Jwt__Key        → Jwt:Key
Frontend__Url   → Frontend:Url
```

Production frontend origin:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

It must be configured without a trailing slash.

## 11. Azure SQL

The API uses:

```text
DefaultConnection
```

to connect to:

```text
Server: aksharamane.database.windows.net
Database: free-sql-db-6254670
```

Production database credentials are kept in Azure configuration rather than source code.

## 12. Problems Encountered and Fixes

### App Service startup

The API initially failed to start because required production configuration was missing. App Service settings were configured and the API was brought up successfully.

### Azure SQL

Azure SQL connectivity/authentication issues were resolved through the Azure SQL and App Service configuration.

### SPA routing

`/admin/login` initially returned Static Web Apps 404.

Fixed with `staticwebapp.config.json` navigation fallback.

### Frontend calling localhost

The production Vite bundle initially contained:

```text
https://localhost:7120/api
```

because the local `.env` values were being used during the production build.

Fixed by adding Azure DevOps variables and passing them to `npm run build`.

### CORS

After the frontend started calling Azure correctly, CORS failed because `Frontend__Url` had a trailing slash.

Changed:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net/
```

to:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

Production login then worked.

## 13. Application Insights Practical

Application Insights was temporarily connected to the API for monitoring practice.

Observed telemetry included:

```text
Server requests: 24
Failed requests: 2
Average response time: approximately 640 ms
```

Failures investigated included:

```text
POST Admin/Auth/Login → 500
GET /robots933456.txt → 404
```

Exceptions observed included:

```text
SecurityTokenExpiredException
SmtpProtocolException
BadHttpRequestException
```

After the practical exercise, Application Insights was disconnected from the App Service. The Application Insights resource itself was not deleted.

## 14. Complete Deployment From Start to End

### Step 1 — Develop

Make the application changes locally.

### Step 2 — Validate locally

Backend:

```text
dotnet restore
dotnet build
dotnet test
```

Frontend:

```text
npm ci
npm run lint
npm run build
```

### Step 3 — Review changes

Check:

```text
git status
git diff
git diff --check
```

Do not commit secrets.

### Step 4 — Commit and push

```text
git add .
git commit
git push origin main
```

### Step 5 — GitHub triggers Azure DevOps

The pipeline contains:

```yaml
trigger:
- main
```

So a push to `main` triggers the pipeline.

### Step 6 — Backend CI

```text
Install .NET
→ Restore
→ Build
→ Test
→ Publish
→ Create API artifact
```

### Step 7 — Frontend CI

```text
Install Node
→ npm ci
→ lint
→ Vite build
```

The production `VITE_*` variables are injected during the build.

### Step 8 — Deploy frontend

```text
dist/
   ↓
Azure Static Web App
```

### Step 9 — Deploy backend

```text
API artifact
   ↓
Azure App Service
```

### Step 10 — Verify backend

Open Swagger and test:

```text
/health
```

and important API endpoints.

### Step 11 — Verify frontend

Open:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

Then test:

```text
/admin/login
```

### Step 12 — Verify frontend/API communication

Browser DevTools → Network.

Confirm production requests use:

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/api/...
```

and not `localhost`.

### Step 13 — Verify CORS

Ensure:

```text
Frontend__Url =
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

No trailing slash.

## 15. Complete CI/CD Architecture

```text
Developer
    ↓
Git
    ↓
GitHub main
    ↓
Azure DevOps
    ↓
┌─────────────────────────────┐
│ CI                          │
│                             │
│ Backend:                    │
│ Restore → Build → Test      │
│             ↓               │
│          Publish            │
│                             │
│ Frontend:                   │
│ npm ci → Lint → Vite Build  │
└─────────────────────────────┘
    ↓
┌─────────────────────────────┐
│ CD                          │
│                             │
│ API artifact → App Service  │
│ dist → Static Web App       │
└─────────────────────────────┘
    ↓
Production
    ├── Azure Static Web App
    ├── Azure App Service
    └── Azure SQL
```

## 16. Final Deployment Checklist

- [x] GitHub repository connected
- [x] Azure DevOps project created
- [x] GitHub connection configured
- [x] Azure service connection created
- [x] .NET CI configured
- [x] Backend tests configured
- [x] Backend artifact configured
- [x] Node.js frontend CI configured
- [x] Frontend lint configured
- [x] Frontend build configured
- [x] Production Vite variables configured
- [x] Static Web App created
- [x] Static Web App deployment configured
- [x] SPA routing configured
- [x] App Service created
- [x] API deployment configured
- [x] Azure SQL connected
- [x] App Service runtime settings configured
- [x] CORS configured
- [x] Production frontend verified
- [x] Production API verified
- [x] Frontend-to-backend communication verified
- [x] Application Insights practical completed and disconnected

## 17. Final Links

### Frontend

https://ashy-flower-05e6a5300.5.azurestaticapps.net

### Frontend Admin Login

https://ashy-flower-05e6a5300.5.azurestaticapps.net/admin/login

### Backend

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net

### Backend Swagger

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/swagger

### Backend Health

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/health

## 18. Key Lessons

1. GitHub can remain the source repository while Azure DevOps handles CI/CD.
2. A service connection securely connects the pipeline to Azure.
3. CI should restore, build and test before deployment.
4. Artifacts separate building from deployment.
5. Vite `VITE_*` values are build-time configuration.
6. ASP.NET Core App Service settings are runtime configuration.
7. SPA routing needs a Static Web Apps fallback.
8. CORS must use the exact frontend origin.
9. Deployment success does not guarantee application health.
10. Monitoring helps diagnose production failures.
11. Secrets must not be committed to source control.
12. Workload Identity Federation avoids long-lived deployment secrets.
13. Deployment slots can provide safer releases and rapid rollback.
14. Application rollback and database rollback are separate concerns.
15. A production deployment should always have verification and rollback planning.

## Final Status

AksharaMane was successfully deployed end-to-end using:

```text
GitHub
+
Azure DevOps
+
Azure App Service
+
Azure Static Web Apps
+
Azure SQL
```

The production frontend and backend communicate successfully.
