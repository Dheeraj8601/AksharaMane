# DevOps-28 — Troubleshooting & Real-World DevOps Scenarios

## 1. The most important troubleshooting rule

When something fails, don't randomly change configuration.

Use:

```text
Observe
   ↓
Identify the layer
   ↓
Check logs/error
   ↓
Find root cause
   ↓
Fix
   ↓
Verify
```

The key question is:

> **At which layer did the failure happen?**

---

## 2. Think in layers

For AksharaMane:

```text
Developer
   ↓
GitHub
   ↓
Azure DevOps
   ↓
Build Agent
   ↓
Frontend / Backend
   ↓
Azure Hosting
   ↓
Database
   ↓
User
```

When something breaks, locate the layer first.

For example:

```text
Pipeline failed
```

is very different from:

```text
Pipeline succeeded
but API returns 500
```

---

## 3. Scenario 1 — Pipeline doesn't trigger

Suppose you push:

```bash
git push origin main
```

but Azure DevOps doesn't start.

### What should you check?

First:

```text
GitHub
   ↓
Did push actually happen?
```

Then:

```text
Azure DevOps
   ↓
Pipeline
   ↓
Trigger configuration
```

Check:

```yaml
trigger:
- main
```

Possible causes:

- Wrong branch
- Trigger disabled
- Wrong repository connection
- GitHub integration problem
- YAML not found/updated
- Pipeline pointing to a different repository

### Troubleshooting mindset

Don't start debugging C#.

The application hasn't even reached the build stage.

---

## 4. Scenario 2 — Pipeline starts but restore fails

Example:

```text
dotnet restore
       ↓
❌ Failed
```

Possible causes:

```text
NuGet package unavailable
Invalid package version
Network issue
Incorrect project/solution path
SDK incompatibility
```

First check the actual error.

For example:

```text
NU1101
NU1301
```

These error codes provide useful clues.

---

## 5. Scenario 3 — Build fails

Example:

```text
Restore ✅
Build ❌
```

Now the problem is likely in:

```text
C# source
Project configuration
SDK
Package compatibility
```

Look at the compiler error.

For example:

```text
CS0103
CS0246
CS1061
```

Don't investigate Azure App Service yet.

Why?

Because the application hasn't reached Azure.

---

## 6. Scenario 4 — Tests fail

Example:

```text
Restore ✅
Build ✅
Test ❌
```

This means:

> The application can compile, but one or more automated tests failed.

Possible causes:

```text
Business logic changed
Test expectation is outdated
Database/test dependency issue
Mock configuration issue
Environment-dependent behavior
```

The correct response is not:

> "Ignore the test and deploy."

The test is acting as a quality gate.

---

## 7. Scenario 5 — Pipeline succeeds but deployment fails

Now we have:

```text
Build ✅
Test ✅
Publish ✅
Deployment ❌
```

This is a different layer.

Check:

```text
Azure service connection
Azure resource
Deployment task
App name
Package/artifact
Azure permissions
```

For example:

```text
AzureWebApp@1
```

may fail if:

```text
appName
```

is incorrect.

---

## 8. Scenario 6 — Deployment succeeds but API returns 503

This is a very important real-world problem.

You deploy successfully:

```text
Deployment ✅
```

but:

```text
API → 503 Service Unavailable
```

Don't assume deployment failed.

The deployment may have succeeded but the application may not have started.

Possible causes:

```text
Application startup exception
Missing configuration
Invalid connection string
Runtime mismatch
App Service problem
Port/startup issue
Dependency failure
```

---

## 9. What happened to us?

We experienced this type of problem with AksharaMane.

Initially:

```text
Azure deployment
       ↓
503
```

We investigated logs and discovered configuration/runtime issues.

One important issue was:

```text
JWT key is missing
```

The application started reading configuration and couldn't find the required JWT key.

Therefore:

```text
App Service
    ↓
Application startup
    ↓
Missing JWT configuration
    ↓
Startup failure
    ↓
503
```

### Lesson

> A successful deployment does not guarantee a successfully running application.

---

## 10. Scenario 7 — API returns 500

Suppose:

```text
POST /api/admin/auth/login
        ↓
500 Internal Server Error
```

This means the server encountered an unexpected error.

Check:

```text
Application logs
Application Insights
Exception details
Stack trace
Database connectivity
Configuration
External dependencies
```

Don't immediately assume the frontend is broken.

The API itself may have thrown an exception.

---

## 11. Scenario 8 — Database connection fails

Suppose:

```text
API
 ↓
SQL
 ↓
❌ Connection failed
```

Check:

```text
Connection string
SQL server
Database name
Username/password
Firewall
Authentication mode
Database availability
Network access
```

Our own deployment encountered Azure SQL connectivity issues.

There was also a situation involving:

```text
Microsoft Entra-only authentication
```

and the application's SQL authentication approach.

The important lesson:

> Authentication configuration on the database server must match the authentication method used by the application.

---

## 12. Scenario 9 — API works locally but not in Azure

This is one of the most common problems.

Locally:

```text
localhost
   ↓
Everything works
```

Azure:

```text
Azure App Service
   ↓
❌
```

Why?

Because environments are different.

Compare:

```text
Local Configuration
        VS
Azure Configuration
```

Check:

```text
Connection strings
JWT settings
CORS
Environment variables
External URLs
Database
Runtime
Secrets
```

### Important rule

> "Works on my machine" is not a deployment diagnosis.

---

## 13. Scenario 10 — Frontend loads but API calls fail

Example:

```text
React page
   ↓
Loads successfully ✅

API request
   ↓
Fails ❌
```

Possible causes:

```text
Wrong API URL
CORS
HTTPS issue
API unavailable
Authentication
Network issue
```

First inspect the browser:

```text
Developer Tools
    ↓
Network
    ↓
Request URL
    ↓
Status code
    ↓
Response
```

---

## 14. Scenario 11 — Frontend calls localhost in production

This happened to us.

Production frontend was deployed, but the built JavaScript contained:

```text
https://localhost:7120/api
```

Therefore:

```text
User's Browser
      ↓
localhost:7120
      ↓
User's own computer
```

The request never reaches Azure.

### Root cause

The production Vite environment variables weren't being supplied during the build.

### Fix

Use pipeline variables:

```text
VITE_API_BASE_URL
VITE_FILE_BASE_URL
```

during:

```text
npm run build
```

### Lesson

> Frontend environment variables are build-time configuration.

---

## 15. Scenario 12 — CORS error

Suppose browser says:

```text
Access to XMLHttpRequest has been blocked by CORS policy
```

Think:

```text
Browser
   ↓
API
   ↓
Origin allowed?
```

Check:

```text
Frontend URL
API CORS configuration
App Service environment variable
Protocol
Hostname
Port
Trailing slash
```

We encountered this too.

The frontend URL configuration had a trailing `/`.

The expected origin was:

```text
https://ashy-flower-05e6a5300.5.azurestaticapps.net
```

not an origin value with an extra trailing slash.

### Lesson

Configuration values sometimes need to match the expected format exactly.

---

## 16. Scenario 13 — React route returns 404

Suppose:

```text
/
```

works.

But:

```text
/admin/login
```

returns:

```text
404
```

The API may be perfectly healthy.

The issue is SPA routing.

React expects:

```text
/admin/login
```

to be handled by React Router.

But the hosting service may look for a physical file:

```text
/admin/login
```

and not find one.

Solution:

```text
staticwebapp.config.json
```

with navigation fallback to:

```text
/index.html
```

### Lesson

> A React route is not necessarily a physical server route.

---

## 17. Scenario 14 — Authentication fails

Suppose login returns:

```text
401 Unauthorized
```

or JWT validation fails.

Check:

```text
JWT key
Issuer
Audience
Expiration
Authorization header
Token format
```

If the application generates a token but another request rejects it, compare:

```text
Token issuer
       vs
Configured issuer
```

and:

```text
Token audience
       vs
Configured audience
```

Also verify the signing key is consistent.

---

## 18. 401 vs 403

### 401 Unauthorized

Usually means:

> The client isn't properly authenticated.

Examples:

```text
No token
Invalid token
Expired token
```

### 403 Forbidden

Usually means:

> The client is authenticated but doesn't have permission.

Example:

```text
User authenticated
        ↓
Admin endpoint
        ↓
User isn't admin
        ↓
403
```

Remember:

```text
401 → Authentication problem
403 → Authorization/permission problem
```

---

## 19. Scenario 15 — Application starts but database queries fail

This is different from startup failure.

Example:

```text
Application starts ✅
Health endpoint works ✅

GET /api/products
        ↓
500 ❌
```

Possible cause:

```text
Database connection
Database permissions
Missing table
Migration problem
SQL query problem
```

This suggests:

> The application itself is running, but a dependency or operation is failing.

---

## 20. Scenario 16 — Deployment is slow

Suppose:

```text
Pipeline
   ↓
45 minutes
```

Possible bottlenecks:

```text
npm install
NuGet restore
Large frontend build
Large artifacts
Tests
Deployment
```

Optimization techniques include:

```text
Caching
Parallel jobs
Smaller artifacts
Efficient builds
Dependency optimization
```

But don't optimize before measuring.

---

## 21. Scenario 17 — Deployment succeeds but old version is visible

Possible reasons:

```text
Browser cache
CDN/cache
Static Web App propagation
Incorrect deployment
Old frontend bundle
```

First verify:

```text
Which version is actually deployed?
```

Don't immediately redeploy repeatedly.

---

## 22. Scenario 18 — Production suddenly becomes slow

Check the chain:

```text
Browser
   ↓
Frontend
   ↓
API
   ↓
Database
```

Where is the latency?

For example:

```text
Frontend → API = 100 ms
API → SQL = 3000 ms
```

Then the problem is probably closer to the database layer.

Possible causes:

```text
Slow SQL query
Missing index
Large result set
Database load
Connection issues
External dependency
```

Monitoring helps identify the bottleneck.

---

## 23. Scenario 19 — Pipeline works yesterday, fails today

Don't assume your code changed.

Possible causes:

```text
Dependency changed
Hosted agent changed
SDK version changed
Package registry problem
Azure service issue
External service unavailable
Secret expired
Certificate expired
```

This is why reproducible builds matter.

Pin important versions where appropriate.

---

## 24. Scenario 20 — Production deployment failed halfway

Don't immediately start another deployment.

First determine:

```text
What was successfully deployed?
What failed?
What version is running?
Is production healthy?
```

Then:

```text
Investigate
   ↓
Determine state
   ↓
Recover
   ↓
Verify
```

This prevents making the situation worse.

---

# 25. Universal troubleshooting framework

Whenever you see a problem:

### Step 1 — What exactly failed?

```text
Trigger?
Build?
Test?
Deploy?
Startup?
Request?
Database?
```

### Step 2 — Where did it fail?

```text
GitHub
Azure DevOps
Build Agent
Static Web App
App Service
SQL
Browser
```

### Step 3 — What does the error say?

Don't ignore the actual error.

### Step 4 — Check logs

```text
Pipeline logs
Application logs
Browser console
Network tab
Application Insights
Azure logs
```

### Step 5 — Compare environments

```text
Local
   VS
Azure
```

### Step 6 — Fix the root cause

Not just the symptom.

### Step 7 — Verify

```text
Fix
 ↓
Redeploy/retest
 ↓
Confirm
```

---

# 26. Important HTTP status codes

| Code | Meaning | Typical interpretation |
|---|---|---|
| 200 | OK | Request succeeded |
| 201 | Created | Resource created |
| 400 | Bad Request | Invalid input |
| 401 | Unauthorized | Authentication problem |
| 403 | Forbidden | Permission problem |
| 404 | Not Found | Resource/route doesn't exist |
| 409 | Conflict | State conflict, e.g. duplicate |
| 422 | Unprocessable Entity | Validation/business-rule failure |
| 500 | Internal Server Error | Server-side failure |
| 502 | Bad Gateway | Gateway/upstream problem |
| 503 | Service Unavailable | Service unavailable/not healthy |

---

# 27. AksharaMane troubleshooting lessons

We encountered several real deployment problems.

### Problem 1 — Azure API → 503

Root cause included application startup/configuration problems.

### Problem 2 — JWT key missing

Cause:

```text
Required Azure App Service setting absent
```

### Problem 3 — Azure SQL unavailable/authentication issue

Cause involved database authentication/configuration.

### Problem 4 — Frontend → localhost API

Cause:

```text
Production Vite configuration wasn't supplied during build.
```

### Problem 5 — Frontend → API CORS error

Cause:

```text
Frontend origin configuration mismatch.
```

### Problem 6 — /admin/login → 404

Cause:

```text
SPA routing fallback missing.
```

These are useful real-world examples because they are problems we actually encountered in the AksharaMane deployment.

---

# 28. DevOps-28 Interview Questions & Answers

## Q1. How would you troubleshoot a failed CI/CD pipeline?

**Answer:**

> I first identify which stage failed—trigger, restore, build, test, artifact creation or deployment. Then I inspect the task logs and exact error message. If it's a build or test issue, I reproduce it locally where possible. If it's a deployment issue, I verify the service connection, target resource, configuration and permissions. After fixing the root cause, I rerun the relevant validation and confirm the deployment.

---

## Q2. Your application works locally but returns 503 after deployment. What do you do?

**Answer:**

> First I confirm that the deployment itself succeeded. Then I check App Service logs and application startup exceptions. I verify runtime configuration such as connection strings, JWT settings and environment variables, and confirm that the deployed runtime matches the application. I also check the App Service health state and dependencies such as Azure SQL. After identifying the root cause, I fix it, redeploy and verify the health endpoint and application functionality.

---

## Q3. Your frontend loads, but API requests fail. How do you troubleshoot it?

**Answer:**

> I open the browser Network tab and inspect the request URL, HTTP status code and response. I verify that the frontend is using the correct production API URL. Then I check CORS, HTTPS, authentication and whether the API itself is reachable. I also test the API independently using Swagger or another API client and inspect backend logs.

---

## Q4. Why can a React application accidentally call localhost in production?

**Answer:**

> Vite environment variables are embedded into the frontend during the build. If the production build uses the local `VITE_API_BASE_URL`, that localhost URL becomes part of the generated JavaScript. When a user opens the application, the browser tries to call localhost on the user's own machine. The fix is to supply the production Vite variables during the CI build.

---

## Q5. What causes a CORS error?

**Answer:**

> A CORS error occurs when a browser makes a cross-origin request and the API doesn't allow the requesting origin. I would check the frontend origin, API CORS configuration, protocol, hostname, port and configuration values. I would also make sure the configured origin exactly matches the actual frontend origin.

---

## Q6. What's the difference between 401 and 403?

**Answer:**

> 401 generally indicates an authentication problem, such as a missing, invalid or expired token. 403 generally means the user is authenticated but doesn't have permission to access the requested resource.

---

## Q7. What's the difference between 500 and 503?

**Answer:**

> 500 means the server encountered an unexpected internal error while processing the request. 503 means the service is currently unavailable, which can happen when the application isn't healthy, hasn't started correctly, or the service is temporarily unavailable.

---

## Q8. The pipeline succeeds, but the application doesn't start. Why?

**Answer:**

> CI and deployment success only prove that the artifact was built and delivered. The application can still fail during runtime startup because of missing configuration, invalid connection strings, incompatible runtime versions, dependency failures or application startup exceptions. I would check the App Service logs and startup exceptions.

---

## Q9. How would you troubleshoot an Azure SQL connection failure?

**Answer:**

> I would verify the connection string, server name, database name and credentials. Then I would check the database authentication mode, firewall or network access, database availability and application configuration. I would also verify that the authentication method configured on the SQL server matches the method used by the application.

---

## Q10. Why does `/admin/login` return 404 while `/` works in a React SPA?

**Answer:**

> React Router handles `/admin/login` on the client side, but the hosting service may interpret the URL as a physical server path. Since that physical file doesn't exist, it returns 404. A SPA navigation fallback can rewrite unknown application routes to `/index.html`, allowing React Router to handle the route.

---

## Q11. How do you troubleshoot a slow production API?

**Answer:**

> I first measure where the latency occurs rather than guessing. I would inspect application monitoring, API response times, dependency timings and database performance. Then I would determine whether the bottleneck is in application code, SQL queries, external dependencies, network communication or infrastructure.

---

## Q12. What would you do if a deployment fails halfway?

**Answer:**

> I would first determine the current deployment state and whether production is healthy. I would inspect the deployment logs and identify exactly which step failed. If necessary, I would restore the previous known-good artifact or use a deployment-slot rollback. After recovery, I would investigate the root cause before attempting another deployment.

---

## Q13. Why shouldn't you simply keep retrying a failed pipeline?

**Answer:**

> Repeated retries can hide the real problem and may make a production incident worse. I would first inspect the logs, identify whether the failure is deterministic or transient, understand the root cause, and then retry after correcting or confirming the issue.

---

## Q14. What is the difference between application failure and infrastructure failure?

**Answer:**

> Application failure occurs when the application code or its runtime configuration causes the problem, such as an exception or invalid JWT configuration. Infrastructure failure occurs when the hosting or underlying Azure resource has a problem, such as an unavailable App Service or database service. The logs and monitoring data help distinguish the two.

---

## Q15. What would you check if a pipeline worked yesterday but fails today without code changes?

**Answer:**

> I would check dependencies, SDK or agent changes, external package repositories, Azure service health, expired secrets or certificates, and changes in the pipeline environment. A failure without source-code changes can still be caused by external dependencies or environment changes.

---

## Q16. How do you distinguish a frontend problem from an API problem?

**Answer:**

> I first inspect the browser Network tab. If the request isn't being sent or the URL is wrong, it points toward a frontend configuration issue. If the request reaches the API and returns a server error, I investigate the backend. I can also test the API independently through Swagger or another API client.

---

## Q17. What logs would you check during a production incident?

**Answer:**

> Depending on the failure, I would check Azure DevOps pipeline logs, App Service application logs, browser console and Network logs, Azure SQL diagnostics, and Application Insights. I would choose the log source based on the layer where the failure occurred.

---

## Q18. What is the most important troubleshooting principle?

**Answer:**

> Identify the failing layer first. I don't change random configuration. I start with the exact error, locate where it occurred, inspect the relevant logs, identify the root cause, fix it, and then verify the result.

---

# 29. Quick interview revision

Remember this table:

| Problem | First place to check |
|---|---|
| Pipeline doesn't start | Trigger / GitHub connection |
| Restore fails | NuGet / SDK / path |
| Build fails | Compiler / source code |
| Tests fail | Test output |
| Deployment fails | Service connection / Azure resource |
| 503 | App startup / App Service logs |
| 500 | Application exception / logs |
| SQL connection failure | Connection string / SQL auth/network |
| Frontend API failure | Browser Network tab |
| CORS | API CORS configuration |
| 401 | Authentication/JWT |
| 403 | Authorization |
| React route 404 | SPA fallback |
| Slow API | Monitoring / dependencies / SQL |
| Old frontend visible | Cache / deployed bundle |

---

# 30. DevOps-28 takeaway

Don't memorize 50 errors.

Learn this:

```text
Where did it fail?
       ↓
What does the log say?
       ↓
Which layer owns the problem?
       ↓
What configuration/code caused it?
       ↓
Fix
       ↓
Verify
```

That troubleshooting mindset is **more valuable than memorizing Azure commands**.

---

## Next: DevOps-29

**DevOps Interview Preparation**

We will convert everything learned into actual interview questions and answers covering:

- CI/CD
- Azure DevOps
- YAML
- Git
- App Service
- Static Web Apps
- Azure SQL
- Service Connections
- Secrets
- Environments
- Deployment slots
- Rollback
- Monitoring
- Troubleshooting
- Real-world AksharaMane scenarios
