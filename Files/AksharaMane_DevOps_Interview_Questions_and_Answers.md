# DevOps-29 — Interview Questions & Answers
## Azure DevOps + AksharaMane + Real-World Scenarios

This document contains interview questions and answers related to:

- Azure DevOps
- CI/CD
- Azure App Service
- Azure Static Web Apps
- Azure SQL
- YAML pipelines
- Service connections
- Secrets and configuration
- Deployment slots
- Rollback
- Monitoring
- Troubleshooting
- AksharaMane project
- Real-world DevOps scenarios

---

# Part 1 — Core DevOps Interview Questions

## Q1. What is DevOps?

### Answer

DevOps is a combination of development and operations practices that helps teams deliver software faster and more reliably through automation, collaboration, continuous integration, continuous delivery, monitoring and feedback.

### Project Example

For AksharaMane:

```text
GitHub
   ↓
Azure DevOps
   ↓
CI/CD
   ↓
Azure
   ↓
Monitoring
```

---

## Q2. What is Continuous Integration?

### Answer

Continuous Integration is the practice of automatically validating code changes when developers integrate them into a shared repository.

Typical CI steps include:

```text
Restore
   ↓
Build
   ↓
Test
   ↓
Lint
   ↓
Publish
```

In AksharaMane, a push to `main` triggers the Azure DevOps pipeline.

---

## Q3. What is Continuous Delivery?

### Answer

Continuous Delivery means automatically preparing validated software so that it is ready to be deployed to an environment, with production deployment potentially requiring approval.

Example:

```text
Build
 ↓
Test
 ↓
Artifact
 ↓
Staging
 ↓
Approval
 ↓
Production
```

---

## Q4. What is Continuous Deployment?

### Answer

Continuous Deployment means successfully validated changes are automatically deployed to production without a manual approval step.

---

## Q5. CI vs CD?

| CI | CD |
|---|---|
| Validates code | Delivers code |
| Restore | Deployment |
| Build | Environment management |
| Test | Release |
| Creates artifacts | Deploys artifacts |

Simple explanation:

> CI makes sure the code is good. CD gets the good code where it needs to go.

---

## Q6. What is a CI/CD pipeline?

### Answer

A CI/CD pipeline is an automated workflow that builds, tests, packages and deploys software.

In Azure DevOps, the workflow is defined using:

```text
azure-pipelines.yml
```

---

## Q7. Why use YAML pipelines?

### Answer

YAML pipelines define CI/CD as code.

Advantages:

- Version controlled
- Reviewable
- Repeatable
- Easy to reproduce
- Changes can be reviewed through Git

Example:

```yaml
trigger:
- main
```

This configures the pipeline to trigger when changes are pushed to `main`.

---

# Part 2 — Azure DevOps Pipeline Questions

## Q8. What is an Azure DevOps agent?

### Answer

An agent is the machine that executes pipeline tasks.

AksharaMane uses:

```yaml
pool:
  vmImage: 'ubuntu-latest'
```

Azure DevOps provides the hosted build machine.

The agent executes commands such as:

```text
dotnet restore
dotnet build
dotnet test
npm ci
npm run build
```

---

## Q9. What is the difference between Microsoft-hosted and self-hosted agents?

### Microsoft-hosted

Microsoft provides and manages the build machine.

### Self-hosted

The organization manages the machine and installs the Azure DevOps agent.

Self-hosted agents can be useful when an organization needs:

- Private network access
- Custom software
- Special hardware
- Internal dependencies
- Specific tooling

---

## Q10. What is a pipeline artifact?

### Answer

An artifact is the deployable output produced by the build.

For AksharaMane:

```text
dotnet publish
      ↓
aksharamane-api
      ↓
Azure App Service
```

The artifact represents the output that will be deployed.

---

## Q11. Why should we deploy an artifact instead of rebuilding during deployment?

### Answer

Building once and deploying the same artifact improves:

- Consistency
- Reproducibility
- Traceability
- Rollback

Example:

```text
Build
 ↓
Artifact v1
 ↓
Staging
 ↓
Production
```

The exact same artifact can move between environments.

---

## Q12. What happens if the build fails?

### Answer

The pipeline should stop before deployment.

Example:

```text
Restore ✅
Build ❌
   ↓
Pipeline stops
   ↓
Deployment doesn't happen
```

This prevents known-bad code from reaching the deployment environment.

---

## Q13. What happens if tests fail?

### Answer

Tests should act as a quality gate.

```text
Build ✅
Test ❌
   ↓
Deployment should not proceed
```

The failure should be investigated rather than simply bypassing the test.

---

## Q14. What is a pipeline trigger?

### Answer

A trigger defines when a pipeline should run.

Example:

```yaml
trigger:
- main
```

A push to `main` can therefore trigger the pipeline.

---

# Part 3 — AksharaMane CI/CD Questions

## Q15. Explain the complete CI/CD architecture of AksharaMane.

### Answer

> AksharaMane uses GitHub as the source repository and Azure DevOps for CI/CD. A push to the `main` branch triggers the Azure Pipeline. The backend pipeline installs .NET 10, restores dependencies, builds the solution, runs tests and publishes the ASP.NET Core API as a pipeline artifact. The frontend pipeline installs Node.js, runs `npm ci`, linting and the Vite production build. Production API URLs are supplied through Vite build variables. The frontend is deployed to Azure Static Web Apps and the backend artifact is deployed to Azure App Service. The backend connects to Azure SQL through runtime configuration stored in App Service.

---

## Q16. What is the backend CI flow in AksharaMane?

### Answer

```text
Push
 ↓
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

The artifact is then used for backend deployment.

---

## Q17. What is the frontend CI flow?

### Answer

```text
Install Node.js
 ↓
npm ci
 ↓
npm run lint
 ↓
npm run build
 ↓
dist/
```

The `dist` output is deployed to Azure Static Web Apps.

---

## Q18. Where is the AksharaMane frontend deployed?

### Answer

Azure Static Web Apps.

Production URL:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

Admin login:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net/admin/login
```

---

## Q19. Where is the AksharaMane backend deployed?

### Answer

Azure App Service.

Production API:

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net
```

Swagger:

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/swagger
```

Health endpoint:

```text
https://aksharamane-api-2026-dmdyhae6cjhwc4gb.centralindia-01.azurewebsites.net/health
```

---

## Q20. Where is the database hosted?

### Answer

Azure SQL.

The architecture is:

```text
React
  ↓
ASP.NET Core API
  ↓
EF Core
  ↓
Azure SQL
```

The frontend does not connect directly to SQL.

---

# Part 4 — Azure Service Connections

## Q21. What is an Azure DevOps service connection?

### Answer

A service connection allows Azure DevOps pipelines to authenticate to and access external resources such as Azure.

AksharaMane uses:

```text
AksharaMane-Azure
```

Conceptually:

```text
Azure DevOps
      ↓
Service Connection
      ↓
Azure
```

---

## Q22. Service connection vs database connection string?

### Answer

They solve different problems.

### Service connection

```text
Azure DevOps
      ↓
Azure
```

Used by the pipeline.

### Database connection string

```text
ASP.NET Core API
      ↓
Azure SQL
```

Used by the running application.

---

## Q23. What authentication method was used for the Azure service connection?

### Answer

Workload Identity Federation was used.

It avoids relying on a long-lived client secret for the Azure DevOps-to-Azure authentication flow.

---

## Q24. What is least privilege?

### Answer

Least privilege means giving a user, application or pipeline only the permissions required for its job.

For example, a pipeline deploying one application should not automatically have administrator access to the entire Azure subscription.

---

# Part 5 — Configuration and Secrets

## Q25. Where should application secrets be stored?

### Answer

Secrets should not be committed to Git.

Possible approaches include:

- Azure App Service configuration
- Azure DevOps secret variables
- Azure Key Vault
- Managed Identity-based access

The correct choice depends on the architecture and security requirements.

---

## Q26. What configuration does AksharaMane use at runtime?

Examples include:

```text
Jwt__Key
Jwt__Issuer
Jwt__Audience
Frontend__Url
DefaultConnection
```

These are provided through Azure App Service configuration rather than hard-coded into the application source.

---

## Q27. What are Vite environment variables?

Variables beginning with:

```text
VITE_
```

are exposed to the frontend during the Vite build.

AksharaMane uses:

```text
VITE_API_BASE_URL
VITE_FILE_BASE_URL
```

These are build-time values.

---

## Q28. Why shouldn't a database password be stored in a VITE_ variable?

### Answer

Because the React application runs in the browser.

Anything embedded into the frontend bundle can potentially be inspected by the user.

Bad:

```text
VITE_DB_PASSWORD
```

Correct:

```text
React
  ↓
API
  ↓
Database
```

The database credentials remain on the server side.

---

# Part 6 — CORS, SPA Routing and Frontend

## Q29. What is CORS?

### Answer

CORS stands for Cross-Origin Resource Sharing.

It controls which browser origins are allowed to make cross-origin requests to an API.

For AksharaMane:

```text
Frontend
https://ashy-flower-05e6a5300.5.azurestaticapps.net

        ↓

Backend
Azure App Service
```

The API allows the production frontend origin.

---

## Q30. What CORS issue did you encounter?

### Answer

The frontend could reach the deployed API but browser requests were rejected by CORS.

The configured frontend origin did not match the expected origin format.

After correcting:

```text
Frontend__Url
```

to the exact frontend origin, production login worked.

---

## Q31. Why did the frontend initially call localhost in production?

### Answer

The production frontend bundle had been built using the local Vite API URL:

```text
https://localhost:7120/api
```

Since Vite environment variables are embedded at build time, the generated JavaScript contained the localhost URL.

The browser then tried to call localhost on the user's own computer.

The fix was to supply production values during the Azure DevOps frontend build:

```text
VITE_API_BASE_URL
VITE_FILE_BASE_URL
```

---

## Q32. Why did `/admin/login` initially return 404?

### Answer

The React application uses client-side routing.

Azure Static Web Apps initially treated `/admin/login` as a physical server path instead of routing the request to React.

The solution was to add:

```text
staticwebapp.config.json
```

with navigation fallback to:

```text
/index.html
```

Then React Router could handle `/admin/login`.

---

# Part 7 — Authentication and HTTP Status Codes

## Q33. What is JWT authentication?

### Answer

JWT authentication allows the server to issue a signed token after successful authentication.

Flow:

```text
Login
 ↓
Validate credentials
 ↓
Generate JWT
 ↓
Client sends JWT
 ↓
API validates JWT
 ↓
Authorize request
```

---

## Q34. What does 401 mean?

### Answer

401 generally indicates an authentication problem.

Examples:

- Missing token
- Invalid token
- Expired token

---

## Q35. What does 403 mean?

### Answer

403 generally indicates that the client is authenticated but doesn't have permission to access the requested resource.

Simple distinction:

```text
401 → Authentication problem
403 → Authorization problem
```

---

## Q36. What is the difference between 400 and 422?

### 400

The request is invalid.

Example:

```text
Malformed input
Invalid request format
```

### 422

The request can be understood, but business or validation rules prevent processing.

Example:

```text
Product doesn't exist
Business rule failed
```

---

## Q37. What does 500 mean?

### Answer

500 indicates an unexpected server-side error.

Possible causes:

- Application exception
- Database failure
- Configuration problem
- External dependency failure

---

## Q38. What does 503 mean?

### Answer

503 means the service is currently unavailable or unhealthy.

In Azure App Service, possible causes include:

- Application startup failure
- Missing configuration
- Runtime issue
- Dependency failure
- Service availability problem

---

# Part 8 — Monitoring

## Q39. What is Application Insights?

### Answer

Application Insights is an Azure monitoring and observability service that can collect telemetry such as:

- Requests
- Failures
- Response times
- Exceptions
- Dependency information

It helps determine what is happening inside a production application.

---

## Q40. What would you monitor in production?

I would monitor:

```text
Request count
Error rate
Response time
Exceptions
Dependency failures
Availability
Database performance
Infrastructure resource usage
```

The goal is to detect and diagnose issues quickly.

---

# Part 9 — Deployment Slots and Rollback

## Q41. What are deployment slots?

### Answer

Deployment slots provide separate running environments for an App Service.

Example:

```text
Production
Staging
```

A new version can be deployed to staging, tested and then swapped into production.

```text
New Version
    ↓
Staging
    ↓
Test
    ↓
Swap
    ↓
Production
```

---

## Q42. What is rollback?

### Answer

Rollback means returning the application to a known-good version after a problematic deployment.

Possible approaches:

```text
Previous artifact
       ↓
Redeploy
```

or:

```text
Production
     ↑
Swap back
     ↑
Previous slot
```

---

## Q43. Why is database rollback different from application rollback?

### Answer

An application version and database schema may have different compatibility requirements.

For example:

```text
Application v2
Database schema v2
```

If the application is rolled back to v1 while the database remains at v2, v1 may not work correctly.

Therefore database migration and rollback strategies must be planned separately.

---

# Part 10 — Scenario-Based Interview Questions

## Scenario 1 — Pipeline does not trigger after a Git push

### Question

You push code to `main`, but Azure DevOps doesn't start the pipeline. What do you check?

### Answer

I would check:

1. Whether the push actually reached GitHub.
2. Whether the pipeline is configured for the correct repository.
3. Whether the branch trigger is correct.
4. Whether the pipeline trigger is disabled.
5. Whether the GitHub/Azure DevOps integration is healthy.
6. Whether the pipeline is using the expected `azure-pipelines.yml`.

I would not start debugging application code because the pipeline hasn't even started.

---

## Scenario 2 — Restore fails

### Question

The pipeline starts but `dotnet restore` fails. What would you investigate?

### Answer

I would inspect the exact NuGet error and check:

- Solution/project path
- Package versions
- Package availability
- .NET SDK version
- NuGet configuration
- Network/package feed availability

For example, errors such as `NU1101` or `NU1301` can provide clues.

---

## Scenario 3 — Build fails

### Question

Restore succeeds but build fails. What do you do?

### Answer

I would inspect the compiler error and determine whether the problem is:

- C# source code
- Project configuration
- Missing dependency
- SDK incompatibility
- Package compatibility

I would reproduce the problem locally if possible.

---

## Scenario 4 — Tests fail

### Question

Build succeeds but tests fail. Would you deploy anyway?

### Answer

Normally no.

Tests are a quality gate. I would inspect the failing test, determine whether the problem is in the application or test itself, fix the root cause and rerun the tests.

---

## Scenario 5 — Deployment succeeds but API returns 503

### Question

What would you do?

### Answer

I would first verify that deployment completed successfully. Then I would check App Service health and application startup logs.

I would specifically look for:

- Missing configuration
- JWT configuration
- Connection strings
- Runtime mismatch
- Startup exceptions
- Dependency failures

I would verify `/health` after fixing the issue.

---

## Scenario 6 — AksharaMane JWT configuration issue

### Question

What real production-like issue did you encounter with AksharaMane?

### Answer

After deployment, the API experienced a startup problem because the JWT key was missing from the Azure App Service configuration.

The application expected the configuration value, but Azure didn't have it.

The troubleshooting flow was:

```text
Deployment
   ↓
API 503
   ↓
Application logs
   ↓
JWT key missing
   ↓
App Service configuration
   ↓
Fix configuration
   ↓
Verify API
```

---

## Scenario 7 — Frontend calls localhost in production

### Question

The React application is deployed successfully, but users see API failures. Browser Network tools show requests going to `https://localhost:7120/api`. What happened?

### Answer

The production frontend was built with the local Vite API URL.

Because `VITE_*` values are embedded during the build, the production JavaScript contained the localhost URL.

The solution is to provide the production values during `npm run build` in the CI pipeline.

---

## Scenario 8 — CORS error

### Question

The browser reaches the API but reports a CORS error. What do you check?

### Answer

I would check:

```text
Frontend origin
API CORS configuration
Frontend__Url
Protocol
Hostname
Port
Exact origin formatting
```

I would also confirm that the API is actually receiving the request.

---

## Scenario 9 — `/admin/login` returns 404 but `/` works

### Question

What is the likely problem?

### Answer

The React SPA route is not being handled by the hosting service.

I would check the Static Web Apps navigation fallback configuration.

For AksharaMane, adding:

```text
staticwebapp.config.json
```

with a fallback to:

```text
/index.html
```

resolved the issue.

---

## Scenario 10 — API works locally but not in Azure

### Question

How do you troubleshoot it?

### Answer

I would compare the local and Azure environments.

I would check:

```text
Configuration
Connection strings
JWT settings
CORS
Environment variables
Database
Runtime version
Secrets
External service URLs
```

Then I would inspect Azure application logs and test the API independently.

---

## Scenario 11 — Login returns 401

### Question

What would you check?

### Answer

I would check:

```text
Authorization header
JWT token
Token expiration
Issuer
Audience
Signing key
Authentication middleware
```

I would determine whether the failure occurs during credential validation or JWT validation.

---

## Scenario 12 — Login returns 403

### Question

What does this suggest?

### Answer

It generally means the user is authenticated but doesn't have the required authorization or role.

I would check:

- User role
- Claims
- Authorization policy
- Endpoint permissions

---

## Scenario 13 — API starts but database request returns 500

### Question

What would you investigate?

### Answer

Since the API starts successfully, I would focus on the dependency or operation:

```text
Connection string
SQL availability
Database permissions
Migrations/schema
SQL query
EF Core configuration
```

I would inspect the exception and database-related logs.

---

## Scenario 14 — Production API becomes slow

### Question

How would you identify the bottleneck?

### Answer

I would measure the request path:

```text
Browser
   ↓
Frontend
   ↓
API
   ↓
Database
   ↓
External services
```

Then use monitoring to determine where latency occurs.

For example, if:

```text
Frontend → API = 100 ms
API → SQL = 3000 ms
```

I would investigate the database layer.

---

## Scenario 15 — Pipeline worked yesterday but fails today

### Question

There are no source-code changes. What could have changed?

### Answer

I would investigate:

- Hosted agent changes
- SDK version
- Dependency versions
- Package feed availability
- Azure service health
- Expired secrets
- Expired certificates
- External services

A pipeline can fail because of environmental or external changes even when application code hasn't changed.

---

## Scenario 16 — Production deployment fails halfway

### Question

What should you do?

### Answer

I would not immediately retry blindly.

First determine:

```text
What was deployed?
What failed?
Which version is currently running?
Is production healthy?
```

Then recover to a known-good state if necessary, investigate the root cause and only then attempt another deployment.

---

## Scenario 17 — Deployment is successful but users see an old frontend

### Question

What would you check?

### Answer

I would verify:

- The new deployment actually completed.
- The expected build is present.
- Browser cache.
- CDN/static hosting cache.
- Whether the correct Static Web App was deployed.
- Whether the frontend bundle contains the expected version/configuration.

---

## Scenario 18 — Production deployment needs zero/minimal downtime

### Question

What Azure approach could you use?

### Answer

Deployment slots are one option.

```text
Production
     ↑
   Swap
     ↑
Staging
```

Deploy and validate the new version in staging, then swap it into production.

---

## Scenario 19 — A production deployment introduces a serious bug

### Question

What is your response?

### Answer

I would:

1. Confirm the impact.
2. Stop further deployment.
3. Check whether rollback is appropriate.
4. Return to the previous known-good artifact or slot.
5. Verify production health.
6. Investigate the root cause.
7. Fix the issue.
8. Test the fix.
9. Redeploy safely.

---

## Scenario 20 — How would you secure the pipeline?

### Answer

I would use:

- Least privilege
- Workload Identity Federation
- Secret variables where appropriate
- Azure Key Vault for sensitive secrets
- Protected branches
- Pull requests
- Restricted service connections
- Secure pipeline permissions
- Dependency/security scanning where appropriate

---

# Part 11 — AksharaMane Project Questions

## Q44. Why did you choose Azure Static Web Apps for the React frontend?

### Answer

The frontend is a React/Vite application that produces static build output.

Azure Static Web Apps is appropriate for hosting static frontend assets and supports SPA routing and deployment workflows.

---

## Q45. Why did you choose Azure App Service for the backend?

### Answer

The backend is an ASP.NET Core Web API. Azure App Service provides managed hosting for the API without requiring us to manage the underlying server operating system.

It also integrates well with deployment, configuration and monitoring.

---

## Q46. Why is Azure SQL separate from App Service?

### Answer

The API and database have different responsibilities.

```text
App Service
   ↓
Application/API

Azure SQL
   ↓
Data
```

Separating them makes the architecture easier to manage and allows each service to be scaled and secured independently.

---

## Q47. Why is the frontend not connected directly to Azure SQL?

### Answer

The database should not be exposed to the browser.

The API provides:

- Authentication
- Authorization
- Validation
- Business logic
- Data access

Correct:

```text
React
  ↓
API
  ↓
SQL
```

---

## Q48. How would you improve the current AksharaMane deployment for a more mature production environment?

### Answer

I would consider:

```text
Pull-request validation
        ↓
Build
        ↓
Test
        ↓
Security scanning
        ↓
Artifact
        ↓
Staging
        ↓
Approval
        ↓
Production
        ↓
Monitoring + Alerts
```

Additional improvements could include:

- Azure Key Vault
- Deployment slots
- Automated rollback strategy
- Stronger monitoring and alerting
- Database migration strategy
- Automated backups
- Infrastructure as Code
- Autoscaling
- Dependency/security scanning
- Disaster recovery planning

---

# Part 12 — Rapid-Fire Interview Revision

Try answering these without looking at the answers first.

1. What is DevOps?
2. CI vs CD?
3. What is a pipeline?
4. What is a pipeline trigger?
5. What is an agent?
6. Hosted vs self-hosted agent?
7. What is an artifact?
8. Why use artifacts?
9. What is a service connection?
10. Service connection vs connection string?
11. What is Workload Identity Federation?
12. What is least privilege?
13. Where should secrets be stored?
14. What is Azure Key Vault?
15. What is App Service?
16. What is Static Web Apps?
17. Why separate frontend and backend?
18. What is CORS?
19. Why did AksharaMane have a CORS issue?
20. Why did `/admin/login` return 404?
21. Why did the frontend call localhost in production?
22. What are Vite environment variables?
23. Why can't VITE variables contain secrets?
24. What is JWT?
25. 401 vs 403?
26. 400 vs 422?
27. 500 vs 503?
28. What is Application Insights?
29. What are deployment slots?
30. What is rollback?
31. Why is database rollback different?
32. What is scale-up vs scale-out?
33. How do you troubleshoot a failed pipeline?
34. How do you troubleshoot a 503?
35. How do you troubleshoot a CORS error?
36. How do you troubleshoot a SQL connection failure?
37. How do you troubleshoot an old frontend deployment?
38. What would you monitor in production?
39. How would you secure a CI/CD pipeline?
40. Explain the complete AksharaMane CI/CD architecture.

---

# Part 13 — Best AksharaMane Interview Answer

## "Tell me about your DevOps experience."

A strong answer:

> "In my AksharaMane project, I implemented a CI/CD workflow using GitHub and Azure DevOps. A push to the main branch triggers the Azure Pipeline. For the ASP.NET Core backend, the pipeline installs .NET 10, restores dependencies, builds the solution, runs tests and publishes the API as a pipeline artifact. For the React frontend, it installs Node.js, runs npm ci, linting and the Vite production build.
>
> The frontend is deployed to Azure Static Web Apps and the backend artifact is deployed to Azure App Service. The backend connects to Azure SQL through runtime configuration in App Service. I also configured an Azure service connection using Workload Identity Federation, frontend Vite environment variables, CORS, SPA routing, JWT configuration and secret variables.
>
> During deployment I encountered real issues such as a 503 caused by missing JWT configuration, the production frontend calling localhost because of incorrect build-time configuration, CORS mismatch and SPA routing 404s. I diagnosed these using pipeline logs, browser Network tools, application logs and Azure configuration and fixed the underlying issues.
>
> This gave me hands-on experience with the complete flow from source control through CI, artifact creation, deployment, configuration, troubleshooting and production monitoring."

---

# Final Interview Mindset

Don't try to prove that you know every Azure service.

Instead demonstrate:

```text
I understand the architecture
        ↓
I understand why each component exists
        ↓
I can explain what I implemented
        ↓
I can troubleshoot failures
        ↓
I understand security and configuration
```

Your strongest phrase is:

> **"In my AksharaMane project..."**

Use your actual deployment problems as examples. They demonstrate practical experience much better than memorized definitions.

---

## DevOps-29 Takeaway

The interviewer ultimately wants to know:

> **Can you build it, deploy it, secure it, monitor it and troubleshoot it?**

For AksharaMane, you can now explain the complete journey:

```text
GitHub
   ↓
Azure DevOps Trigger
   ↓
Build Agent
   ↓
Restore
   ↓
Build
   ↓
Test
   ↓
Artifact
   ↓
Frontend Build
   ↓
Azure Static Web App
   ↓
Azure App Service
   ↓
Azure SQL
   ↓
Monitoring
   ↓
Troubleshooting / Rollback
```

# Next — DevOps-30

**End-to-End Azure DevOps Project**

The final day will tie the entire 30-day DevOps journey together into one complete production-style Azure DevOps architecture and workflow, followed by a final revision of the entire course.
