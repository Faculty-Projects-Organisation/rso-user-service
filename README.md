# User Microservice In ASP .NET 10 LTS [Cloud computing @ FRI UL]

![Build Status](https://img.shields.io/badge/Build-Passing-brightgreen)

A microservice dedicated to handling user CRUD operations for the advertisement web app "Oglasnik" which serves as the project for the course cloud computing.

## Contributors
- [Aleksander Kovač](https://github.com/shanji97)
- [Urbanus98](https://github.com/urbanus98)

## Docker
[![Docker Hub](https://img.shields.io/badge/Build-Passing-brightgreen)](https://hub.docker.com/r/muchacho3alex/rsouserservice/tags)

## Related Repositories
 [![rso-ad-service](https://img.shields.io/badge/GitHub-rso--ad--service-blue)](https://github.com/Faculty-Projects-Organisation/rso-ad-service)
 [![rso-discussions-service](https://img.shields.io/badge/GitHub-rso--discussions--service-blue)](https://github.com/Faculty-Projects-Organisation/rso-discussions-service)
[![rso-transaction-service](https://img.shields.io/badge/GitHub-rso--transaction--service-blue)](https://github.com/Faculty-Projects-Organisation/rso-transaction-service)
[![kubernetes](https://img.shields.io/badge/GitHub-kubernetes-blue)](https://github.com/Faculty-Projects-Organisation/kubernetes)

## Exercises
For detailed explanations of each exercise that culminated in this project, refer to the [Exercises.md](Exercises.md) file.

## LinkedIn
[![LinkedIn](https://img.shields.io/badge/LinkedIn-Profile-blue)](https://www.linkedin.com/in/aleksander-kova%C4%8D-0662a8156/)


## .NET 10 modernization

The main API remains Carter/ASP.NET Core with EF Core PostgreSQL, JWT and existing DTOs/routes.
The standalone gRPC sample is now included in the root solution and builds on .NET 10 as well.
This change starts from the develop branch's .NET 10 experiment; it does not merge unrelated master history.

Use .NET SDK 10.0.116 or a later stable .NET 10 feature band (including 10.0.405); global.json accepts later .NET 10 feature bands and servicing releases. On SDK 10.0.116/runtime 10.0.16, locked restore, Release build and all 11 isolated tests passed on Windows; the direct/transitive NuGet audit found no vulnerable packages in the four solution projects.

```bash
cd RSOUserMicroServiceAPI
dotnet restore RSOUserMicroServiceAPI.sln --locked-mode
dotnet build RSOUserMicroServiceAPI.sln -c Release --no-restore
dotnet run --project RSOUserMicroService.Tests -c Release --no-build
dotnet package list --project RSOUserMicroServiceAPI.sln --vulnerable --include-transitive
dotnet publish RSOUserMicroService/RSOUserMicroService.csproj -c Release --no-restore
```

The xUnit console runner executes the isolated tests directly; tests replace the business logic
and health-check registrations so no live database, address API or ad service is contacted.
The gRPC sample JSON transcoding route is tested in-memory too.

### Structure

- `RSOUserMicroServiceAPI/`: canonical solution and shared SDK pin, central NuGet versions and restore policy.
- `RSO.Core/`: existing business logic/contracts, repository and entity model, health checks and protocols.
- `RSOUserMicroService/`: existing HTTP API composition, Carter modules, configuration and Dockerfile;
  added `Http/` local-request examples.
- `UserService/`: existing standalone gRPC teaching sample, upgraded without mixing it with the real user API.
- `RSOUserMicroService.Tests/Endpoints/`: new isolated regression test project.
- `packages.lock.json`: per-project resolved dependency graphs; update intentionally alongside package versions.

The old nested solution is retained for compatibility with its corrected project path. The root solution
is the supported build entry point and is the only one that includes the sample and tests.
The existing development Scalar/OpenAPI setup remains; stale NSwag middleware without DI was removed,
and the gRPC sample's previously invalid project and proto imports repaired. No database schema,
HTTP business routes, authentication behavior or container port changes were made.

### Local and Docker

Before running the actual API outside tests, use a disposable PostgreSQL instance and supply safe local
values for ConnectionStrings__UserServicesRSOdB, JwtSecurityTokenConfiguration__Issuer,
JwtSecurityTokenConfiguration__Audience, JwtSecurityTokenConfiguration__SecretKey and
CrossEndpointsFunctionalityConfiguration endpoint settings. Override any external logging sinks.
Never use committed configuration values or production secrets. Use Secret Manager or local
environment variables; do not check them in. For minimal safe metadata/greeting smoke tests use
the local .http examples and Development environment; don't call the health route with live checks.
After configuring those overrides, run `dotnet run --project RSOUserMicroService --launch-profile https`
from the solution directory; the local HTTPS launch profile uses port 7202.

Verification: locked restore, Release build and publish for both executable applications, 11/11
local xUnit checks and zero known NuGet advisory matches across four projects in the tested feed.
Published main API returned HTTP 200 on loopback for the two greetings, OpenAPI and Scalar.
Existing nullable/unused-variable warnings remain. Docker and real integrations were not run.

```bash
docker build -f RSOUserMicroService/RSOUserMicroService/Dockerfile .
```

The Dockerfile targets .NET 10 SDK/runtime and retains the prior exposed ports 8080/443; the
existing deployment workflows are unchanged. The new verify workflow builds and tests without deployment.

### Security limitations before deployment

Dependency remediation is not an application security review. Existing config files contain
nonempty database/JWT secret-like settings: verify whether they are real and rotate/revoke exposed values
as appropriate; removing a file would not remove Git history. Do not copy the existing values.
The current user repository compares stored passwords directly and user CRUD routes do not show explicit
authorization requirements; password hashing/migration, route authorization/ownership checks and
the user data exposure policy require separate design, tests and review. Tests replace authentication-related
business logic and do not establish that the real authentication, database, external APIs or full production
deployment are secure. The old hardcoded external health/address dependencies are not called in the tests.
