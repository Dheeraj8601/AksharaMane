# 📚 AksharaMane

**AksharaMane** is a full-stack online bookstore application built with **ASP.NET Core Web API, React, Entity Framework Core, and SQL Server**.

Customers can browse books, search by category, place Cash on Delivery (COD) orders, and track their orders. Administrators can securely manage categories, books, and orders through a JWT-protected dashboard.

The project also includes a complete **Azure DevOps CI/CD pipeline** for automated build, test, frontend build, and deployment to Azure.

---

## 🚀 Features

### 👤 Customer

- Browse books
- Browse books by category
- Search books
- View book details
- Place Cash on Delivery (COD) orders
- Track orders
- Cancel eligible orders

### 🔐 Admin

- Secure JWT-based login
- Role-based authorization
- Admin dashboard
- Manage categories
- Manage books
- Manage orders
- Update order status

---

# 🛠️ Tech Stack

## Backend

- ASP.NET Core Web API
- .NET 10
- C#
- Entity Framework Core
- SQL Server
- JWT Authentication
- Role-based Authorization
- Clean Architecture
- xUnit

## Frontend

- React
- React Router
- Axios
- Vite
- Bootstrap
- React Toastify

## Cloud & DevOps

- Microsoft Azure
- Azure App Service
- Azure Static Web Apps
- Azure SQL Database
- Azure DevOps Pipelines
- GitHub
- Azure Service Connections
- Workload Identity Federation
- CI/CD
- Pipeline Artifacts
- Application Insights

---

# 🏗️ Architecture

The application follows a clean separation between the frontend, backend API, and database.

```text
                         Users
                           │
                           ▼
                Azure Static Web App
                    React Frontend
                           │
                           │ HTTPS / REST API
                           ▼
                  Azure App Service
                  ASP.NET Core API
                           │
                           ▼
                     Azure SQL
                      Database
```

CI/CD:

```text
                         GitHub
                           │
                           │ Push to main
                           ▼
                   Azure DevOps
                      Pipeline
                           │
              ┌────────────┴────────────┐
              │                         │
              ▼                         ▼
        Backend CI                 Frontend CI
              │                         │
       Restore / Build / Test     npm ci / Lint / Build
              │                         │
              ▼                         ▼
       API Pipeline Artifact          dist/
              │                         │
              ▼                         ▼
       Azure App Service       Azure Static Web App
```

---

# 📂 Project Structure

```text
AksharaMane
│
├── global.json
├── azure-pipelines.yml
│
├── AksharaMane-Backend
│   │
│   ├── AksharaMane.sln
│   │
│   ├── src
│   │   ├── AksharaMane.API
│   │   ├── AksharaMane.Application
│   │   ├── AksharaMane.Domain
│   │   ├── AksharaMane.Infrastructure
│   │   └── AksharaMane.Persistence
│   │
│   └── tests
│       └── AksharaMane.Tests
│
└── AksharaMane-Frontend
```

---

# 🧱 Backend Architecture

The backend follows **Clean Architecture** principles.

```text
AksharaMane.API
       │
       ▼
AksharaMane.Application
       │
       ▼
AksharaMane.Domain

Infrastructure
       │
       ▼
External Services

Persistence
       │
       ▼
SQL Server
```

### API

Responsible for:

- Controllers
- HTTP requests/responses
- Authentication configuration
- Middleware
- Dependency injection
- API configuration

### Application

Contains:

- Application/business use cases
- Services
- DTOs
- Interfaces
- Application logic

### Domain

Contains the core business model:

- Entities
- Domain rules
- Domain abstractions

### Infrastructure

Contains infrastructure-related implementations and external integrations.

### Persistence

Contains:

- Entity Framework Core
- `DbContext`
- Database configuration
- Migrations
- Data access

### Tests

Contains automated xUnit tests for validating application behavior.

---

# 🔐 Authentication & Authorization

AksharaMane uses **JWT-based authentication**.

The authentication flow is:

```text
User
  │
  ▼
Login
  │
  ▼
ASP.NET Core API
  │
  ▼
JWT Token
  │
  ▼
Frontend
  │
  ▼
Authenticated API Requests
```

Admin functionality is protected using:

- JWT authentication
- Role-based authorization
- Protected frontend routes
- Protected backend endpoints

Production JWT configuration is stored in Azure App Service configuration rather than committed to source control.

---

# 🗄️ Database

The application uses **SQL Server** with **Entity Framework Core**.

Local development can use a local SQL Server configuration.

Production uses:

```text
Azure SQL Database
```

Production database:

```text
free-sql-db-6254670
```

Production SQL Server:

```text
aksharamane.database.windows.net
```

The production connection string is stored securely in Azure App Service configuration.

---

# ⚙️ Local Development

## Prerequisites

Install:

- .NET 10 SDK
- Node.js
- npm
- SQL Server
- Git

---

## Backend Setup

Navigate to:

```bash
cd AksharaMane-Backend
```

Restore dependencies:

```bash
dotnet restore
```

Build:

```bash
dotnet build
```

Run tests:

```bash
dotnet test
```

Apply Entity Framework migrations:

```bash
dotnet ef database update
```

Run the API:

```bash
dotnet run
```

---

## Frontend Setup

Navigate to:

```bash
cd AksharaMane-Frontend
```

Install dependencies:

```bash
npm install
```

Run the development server:

```bash
npm run dev
```

Build the frontend:

```bash
npm run build
```

Run linting:

```bash
npm run lint
```

---

# 🔄 CI/CD with Azure DevOps

AksharaMane uses **Azure DevOps Pipelines** for continuous integration and deployment.

The source repository remains on GitHub.

```text
GitHub
   ↓
Azure DevOps
   ↓
CI/CD Pipeline
   ↓
Azure
```

The pipeline is triggered by changes to:

```text
main
```

---

## 🔨 Backend CI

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
      ↓
Pipeline Artifact
```

The API artifact is:

```text
aksharamane-api
```

---

## ⚛️ Frontend CI

The frontend pipeline performs:

```text
Install Node.js 20
      ↓
npm ci
      ↓
npm run lint
      ↓
npm run build
```

Production Vite configuration is supplied through Azure DevOps pipeline variables:

```text
VITE_API_BASE_URL
VITE_FILE_BASE_URL
```

This is important because Vite embeds `VITE_*` variables into the frontend bundle during the production build.

---

# 🚀 Deployment

## Backend Deployment

The backend is deployed to:

**Azure App Service**

```text
aksharamane-api-2026
```

Deployment flow:

```text
Build
  ↓
Test
  ↓
dotnet publish
  ↓
Pipeline Artifact
  ↓
Azure App Service
```

---

## Frontend Deployment

The frontend is deployed to:

**Azure Static Web Apps**

```text
aksharamane-frontend
```

Deployment flow:

```text
npm ci
  ↓
Lint
  ↓
Vite Build
  ↓
dist/
  ↓
Azure Static Web App
```

The Static Web App uses a deployment token stored securely in Azure DevOps.

---

# 🌐 Production URLs

## Frontend

**Live Application:**

https://ashy-flower-05e6a5300.5.azurestaticapps.net

**Admin Login:**

https://ashy-flower-05e6a5300.5.azurestaticapps.net/admin/login

---

## Backend API

**API:**

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net

**Swagger:**

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/swagger

**Health Check:**

https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/health

---

# ☁️ Azure Resources

Resource Group:

```text
rg-aksharamane-devops
```

Region:

```text
Central India
```

### Backend

```text
Azure App Service
aksharamane-api-2026
```

### Frontend

```text
Azure Static Web App
aksharamane-frontend
```

### Database

```text
Azure SQL
aksharamane.database.windows.net
```

---

# 🔑 Azure DevOps Service Connection

Azure DevOps uses the service connection:

```text
AksharaMane-Azure
```

Authentication uses:

```text
Workload Identity Federation
```

The service connection allows the pipeline to securely deploy to Azure without storing a long-lived Azure password in the repository.

---

# 🔒 Configuration & Secrets

Production configuration is managed outside the source code.

Examples include:

```text
Frontend__Url
Jwt__Audience
Jwt__Issuer
Jwt__Key
DefaultConnection
```

Sensitive values must **not** be committed to:

```text
GitHub
azure-pipelines.yml
appsettings.json
source code
```

Frontend build configuration uses:

```text
VITE_API_BASE_URL
VITE_FILE_BASE_URL
```

These are build-time configuration values and are not treated as secrets.

---

# 🌍 CORS

The backend allows the production frontend origin:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

The origin must be configured without a trailing `/`.

The frontend and backend communicate over HTTPS.

---

# 🧭 React SPA Routing

Azure Static Web Apps requires a fallback configuration for client-side React routes.

The project contains:

```text
AksharaMane-Frontend/public/staticwebapp.config.json
```

This redirects unknown application routes to:

```text
/index.html
```

This allows routes such as:

```text
/admin/login
```

to work correctly after deployment.

---

# 📊 Monitoring

Application Insights was connected to the API during the DevOps learning process to practice production monitoring.

The following telemetry was observed:

- Server requests
- Failed requests
- Response time
- Exceptions

Application Insights was subsequently disconnected after the practical monitoring exercise.

---

# 🧪 CI/CD Validation

Before deployment, the pipeline validates:

### Backend

```text
Restore       ✅
Build         ✅
Tests         ✅
Publish       ✅
```

### Frontend

```text
npm ci        ✅
Lint          ✅
Build         ✅
```

### Deployment

```text
Frontend → Azure Static Web App    ✅
Backend  → Azure App Service      ✅
Database → Azure SQL               ✅
```

---

# 🛠️ Production Issues Solved

During the Azure deployment, several real-world issues were identified and resolved.

### 1. App Service startup failure

Required production configuration was missing.

**Resolution:** configured required App Service settings.

### 2. Azure SQL connectivity

Azure SQL authentication/connectivity configuration required correction.

**Resolution:** corrected Azure SQL and App Service configuration.

### 3. React SPA routing

`/admin/login` initially returned a Static Web Apps 404.

**Resolution:** added `staticwebapp.config.json` with navigation fallback.

### 4. Frontend calling localhost

The production frontend initially called:

```text
https://localhost:7120/api
```

**Cause:** local Vite `.env` values were embedded during the production build.

**Resolution:** added production `VITE_*` variables to Azure DevOps and passed them into the Vite build.

### 5. CORS

After the frontend started calling the Azure API, CORS initially failed.

**Cause:** the configured frontend origin contained a trailing slash.

**Resolution:**

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

---

# 📈 DevOps Deployment Flow

The final deployment lifecycle is:

```text
Developer
    │
    ▼
Feature / Code Changes
    │
    ▼
Git Commit
    │
    ▼
GitHub main
    │
    ▼
Azure DevOps Pipeline
    │
    ├───────────────┐
    │               │
    ▼               ▼
 Backend CI      Frontend CI
    │               │
    ├─ Restore      ├─ npm ci
    ├─ Build        ├─ Lint
    ├─ Test         └─ Build
    └─ Publish
    │               │
    ▼               ▼
 API Artifact      dist/
    │               │
    ▼               ▼
Azure App       Azure Static
Service         Web App
    │               │
    └───────┬───────┘
            ▼
        Production
```

---

# 📋 Deployment Checklist

Before deployment:

- [ ] Code reviewed
- [ ] Backend builds successfully
- [ ] Backend tests pass
- [ ] Frontend dependencies install
- [ ] Frontend lint passes
- [ ] Frontend production build passes
- [ ] No secrets committed
- [ ] Git changes reviewed
- [ ] Correct branch confirmed

Azure DevOps:

- [ ] GitHub connection configured
- [ ] Azure service connection configured
- [ ] Pipeline variables configured
- [ ] Frontend deployment token configured as secret
- [ ] Pipeline triggered successfully
- [ ] Backend artifact generated
- [ ] Frontend deployed
- [ ] Backend deployed

Production:

- [ ] Backend `/health` works
- [ ] Swagger works
- [ ] Frontend loads
- [ ] React routes work
- [ ] Admin login works
- [ ] Frontend calls Azure API
- [ ] CORS works
- [ ] Database connectivity works

---

# 📚 DevOps Concepts Practiced

This project was used to learn and practice:

- Git and GitHub
- Azure DevOps
- Azure Pipelines
- CI/CD
- YAML pipelines
- Pipeline triggers
- Build and test automation
- Pipeline artifacts
- Azure Service Connections
- Workload Identity Federation
- Azure App Service
- Azure Static Web Apps
- Azure SQL
- Application configuration
- Pipeline variables
- Secret management
- CORS
- SPA deployment
- Application monitoring
- Deployment environments
- Deployment approvals
- Deployment slots
- Rollback strategies
- Pipeline conditions
- Least privilege
- Production troubleshooting

---

# 📄 License

This project is created for **learning, portfolio, and educational purposes**.
