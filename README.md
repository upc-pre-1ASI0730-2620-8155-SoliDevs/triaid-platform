# Tri-Aid Platform

[![Release](https://img.shields.io/badge/release-v1.14.0-blue.svg)](CHANGELOG.md)
[![.NET](https://img.shields.io/badge/.NET-10.0-purple.svg)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-14.0-blue.svg)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![Render](https://img.shields.io/badge/API-Render-4646eb.svg)](https://triaid-api.onrender.com/scalar/v1)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.md)

## Project Overview

The **Tri-Aid Platform** is the backend of Tri-Aid, a web system for triage and referral in hospital emergency services. It registers patients at admission, captures their vital signs, computes the **NT-158** triage priority level, assigns them to a specialty queue, issues a sealed **QR voucher**, records clinical incidents and lets each patient follow their care from the **Patient Portal**.

Built with **.NET 10** and **C# 14**, it follows **Domain-Driven Design** tactical patterns: seven business **Bounded Contexts** plus a technical **Shared Kernel**, each one with its own Domain, Application, Infrastructure and Interfaces layers. Contexts never touch each other's model; they communicate through **outbound ports** that the owning context implements.

The API is multi-institution: every patient, episode, referral and incident belongs to an institution, and each institution only sees its own data.

---

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Domain-Driven Design (DDD) Concepts](#domain-driven-design-ddd-concepts)
3. [Key Features & Best Practices](#key-features--best-practices)
4. [Bounded Contexts](#bounded-contexts)
   * [IAM (Identity & Access Management)](#iam-identity-and-access-management)
   * [Subscription](#subscription)
   * [Patient Registration](#patient-registration)
   * [Devices](#devices)
   * [Triage Classification](#triage-classification)
   * [Specialty Assignment](#specialty-assignment)
   * [Incidents](#incidents)
5. [Technologies Used](#technologies-used)
6. [Getting Started](#getting-started)
   * [Prerequisites](#prerequisites)
   * [Setup Instructions](#setup-instructions)
7. [Project Structure](#project-structure)
8. [Documentation](#documentation)
9. [Contributing & Changelog](#contributing--changelog)

---

## Architecture Overview

The platform follows **Domain-Driven Design (DDD)** with a separated write and read side inside each context:

* **Domain Layer**: Aggregates (`IAggregateRoot`), entities, value objects, domain events and repository contracts. Contains zero outward dependencies; state only changes through intention-revealing methods (`patient.EnablePortal()`, `episode.MarkAttended()`, `referral.MarkAttended()`).
* **Application Layer**: **Command Services** (write side) and **Query Services** (read side), plus **Outbound Services**: the ports a context declares to ask other contexts for data (`IClassificationLookup`, `IAdmissionLookup`, `ITriageLookup`, `IReferralCloser`, `IPatientDirectory`) and the adapters the owning context implements.
* **Infrastructure Layer**: Entity Framework Core persistence (MySQL), the shared `AppDbContext`, per-context schema bootstrapping, BCrypt hashing, the AES-GCM `VoucherCodeCipher` and the Resend e-mail sender.
* **Interfaces Layer (Presentation)**: Thin REST controllers under `/api/v1` with resource assemblers, `[EndpointSummary]` / `[EndpointDescription]` / `[ProducesResponseType]` documentation and localized error messages.

---

## Domain-Driven Design (DDD) Concepts

* **Bounded Contexts**: Seven business domains (`IAM`, `Subscription`, `PatientRegistration`, `Devices`, `TriageClassification`, `SpecialtyAssignment`, `Incidents`) and a technical `Shared` kernel. One top-level folder per context; nothing else.
* **Aggregates & Invariant Protection**: `Patient`, `TriageEpisode`, `Classification`, `Referral`, `Voucher`, `Incident`, `User`, `Subscription`, `Device`, `VitalSignsReading` guard their own state and transitions.
* **Value Objects**: `Sex`, `EEpisodeState`, `ETriageLevel`, `EClassificationState`, `VitalSignsSummary`, `EDeviceType`, `IncidentMetric`, `ClinicId`.
* **Domain Events**: `PatientRegisteredEvent`, `ClassificationConfirmedEvent`, `ClassificationModifiedEvent`, `ReferralCreatedEvent`, `ReferralReassignedEvent`, `IncidentCreatedEvent`, `UserRegisteredEvent`.
* **Context Mapping through Ports (Customer–Supplier + Published Language)**: the client context declares an interface and a flat summary record (`ReferralSummary`, `AdmissionSummary`, `TriageSummary`, `ClassificationSummary`); the supplier implements it with its own repositories. No aggregate crosses a boundary.
* **Result Pattern**: Command services return `Result<T>` with typed errors instead of throwing, and controllers map outcomes to status codes.
* **Multi-tenancy by institution**: `HttpContext.StaffInstitution()` resolves the tenant from the session and every list, queue and counter is filtered by it.

---

## Key Features & Best Practices

* **NT-158 triage engine**: `NT158Engine` summarizes the captured vital signs into a suggested priority level; the staff confirms or overrides it with a justification.
* **Specialty suggestion and referral queues**: coded symptom catalog, `SpecialtyRules`, per-specialty waiting queues per institution and a live queue position computed from the real referrals.
* **Sealed QR vouchers**: the voucher QR carries an opaque AES-256-GCM token (`VoucherCodeCipher`, PBKDF2-derived key) instead of patient data; `GET /api/v1/vouchers/verify/{code}` resolves it on the server with a staff session.
* **Voucher by e-mail**: HTML voucher with an embedded QR (QRCoder) delivered through Resend; the patient's e-mail can be attached to the record.
* **Patient Portal**: read-only endpoints scoped to the signed-in patient (`/api/v1/portal/*`); patients authenticate with DNI or e-mail plus the access code issued at admission.
* **Clinical incidents**: one incident per patient, acknowledge and escalate to Trauma Shock; metrics stored as language-neutral keys and translated in the UI.
* **Institution isolation and unique identities per institution**: DNI and e-mail are unique inside an institution, not globally; indexes are swapped at startup by `RegistrationSchema`.
* **Internationalization (i18n)**: `ApiMessages.resx` / `ApiMessages.es.resx` through `IStringLocalizer`; the API answers in the language of the `Accept-Language` header.
* **Interactive Scalar OpenAPI Documentation**: `Microsoft.AspNetCore.OpenApi` + `Scalar.AspNetCore` at `/scalar/v1`, all 74 operations documented with summary, description and response types, JWT Bearer scheme via `BearerSecuritySchemeTransformer`.
* **Cloud-ready**: `ForwardedHeaders` so the OpenAPI document advertises the public https address behind Render's TLS proxy.

---

## Bounded Contexts

### IAM (Identity and Access Management)
* **Scope**: Staff and patient authentication, JWT issuance, sessions and staff accounts.
* **Aggregates**: `User`, `Session`, `PatientSession`
* **Domain Events**: `UserRegisteredEvent`
* **Outbound Ports**: `IPatientDirectory` (implemented by Patient Registration)
* **RESTful Endpoints**:
  * `POST /api/v1/auth/register` — Institution sign-up (`201 Created`)
  * `POST /api/v1/auth/login` — Staff sign-in, returns the JWT (`200 OK`)
  * `GET /api/v1/auth/me` — Current staff user
  * `POST /api/v1/auth/logout` — Close the current staff session
  * `POST /api/v1/auth/patient/login` — Patient sign-in for the portal (`200 OK`)
  * `GET /api/v1/auth/patient/me` — Current patient
  * `GET|POST|DELETE /api/v1/sessions` — Staff sessions
  * `GET|POST|PUT /api/v1/users` — Staff accounts

### Subscription
* **Scope**: Plans, institutions and their subscriptions (trial, renewal, auto-charge).
* **Aggregates**: `Subscription`, `Plan`, `Institution`
* **RESTful Endpoints**:
  * `GET|POST /api/v1/institutions` — Institutions
  * `GET /api/v1/plans` — Plans (`200 OK`)
  * `GET|POST /api/v1/subscriptions`, `PUT /api/v1/subscriptions/{id}` — Subscriptions
  * `POST /api/v1/subscriptions/{id}/renew` — Renew a subscription
  * `POST /api/v1/subscriptions/{id}/auto-charge` — Toggle automatic charging

### Patient Registration
* **Scope**: Admission with or without identity document, triage episodes and their state machine, the Patient Portal read model.
* **Aggregates**: `Patient`, `TriageEpisode`
* **Value Objects**: `Sex`, `EEpisodeState`
* **Domain Events**: `PatientRegisteredEvent`
* **Outbound Ports**: `IClassificationLookup`, `IReferralLookup` (portal read model), `IReferralCloser` — implemented by Specialty Assignment and Triage Classification
* **RESTful Endpoints**:
  * `GET|POST /api/v1/patients`, `GET /api/v1/patients/{id}`, `GET /api/v1/patients/dni/{dni}` — Patients
  * `POST /api/v1/patients/temporary` — Emergency temporary profile (`201 Created`)
  * `PUT /api/v1/patients/{id}/identity`, `PUT /api/v1/patients/{id}/contact` — Regularize identity, update contact
  * `POST /api/v1/patients/{id}/portal` — Enable the portal, returns the access code once (`201 Created`)
  * `GET|POST /api/v1/episodes`, `GET /api/v1/episodes/{id}`, `GET /api/v1/episodes/patient/{patientId}` — Episodes
  * `PUT /api/v1/episodes/{id}`, `/start-triage`, `/attended`, `/referred` — Episode transitions
  * `GET /api/v1/portal/overview`, `GET /api/v1/portal/queue` — Patient Portal (`[AuthorizePatient]`)

### Devices
* **Scope**: Catalog of clinical devices and the vital-sign readings they send.
* **Aggregates**: `Device`, `VitalSignsReading`
* **RESTful Endpoints**:
  * `GET|POST|PUT|DELETE /api/v1/devices` — Device catalog
  * `GET|POST /api/v1/vitalsignsreadings` — Readings

### Triage Classification
* **Scope**: NT-158 priority suggestion, confirmation and modification.
* **Aggregates**: `Classification`
* **Value Objects**: `ETriageLevel`, `EClassificationState`, `VitalSignsSummary`
* **Domain Events**: `ClassificationConfirmedEvent`, `ClassificationModifiedEvent`
* **Outbound Ports (implemented)**: `IClassificationLookup` (Patient Registration), `ITriageLookup` (Specialty Assignment)
* **RESTful Endpoints**:
  * `POST /api/v1/triage-classifications/episode/{episodeId}` — Suggest the level from the vitals (`201 Created`)
  * `POST /api/v1/triage-classifications/{id}/confirm`, `/modify` — Confirm or override
  * `GET /api/v1/triage-classifications/episode/{episodeId}`, `GET /api/v1/triage-classifications` — Queries

### Specialty Assignment
* **Scope**: Specialty catalog, symptom-coded suggestion, referral queues, rooms and vouchers.
* **Aggregates**: `Referral`, `Specialty`, `Voucher`
* **Domain Events**: `ReferralCreatedEvent`, `ReferralReassignedEvent`
* **Outbound Ports**: `IAdmissionLookup`, `ITriageLookup` (declared), `ReferralLookup`, `ReferralCloser` (implemented for Patient Registration)
* **RESTful Endpoints**:
  * `GET /api/v1/specialty-assignment/specialties` — Specialties with waiting counts
  * `POST /api/v1/specialty-assignment/suggest` — Suggest a specialty
  * `POST /api/v1/specialty-assignment/episode/{episodeId}/refer` — Refer a classified episode (`201 Created`)
  * `POST /api/v1/specialty-assignment/referrals/{id}/reassign` — Move a waiting referral
  * `GET /api/v1/specialty-assignment/episode/{episodeId}/referral`, `GET /api/v1/specialty-assignment/referrals` — Referrals
  * `GET /api/v1/symptoms` — Coded symptom catalog
  * `POST /api/v1/vouchers/referral/{id}/issue` — Issue the sealed QR token
  * `GET /api/v1/vouchers/verify/{code}` — Resolve a scanned voucher into its patient
  * `POST /api/v1/vouchers/referral/{id}/email` — Send the voucher by e-mail

### Incidents
* **Scope**: Clinical incidents raised from out-of-range vitals or triage conditions; acknowledge, escalate, close.
* **Aggregates**: `Incident`, `IncidentAudit`
* **Value Objects**: `IncidentMetric`, `EIncidentStatus`, `EIncidentLevel`, `ClinicId`
* **Domain Events**: `IncidentCreatedEvent`
* **RESTful Endpoints**:
  * `GET /api/v1/incidents`, `GET /api/v1/incidents/{id}` — Incidents of the institution
  * `POST /api/v1/incidents` — Record an incident (`201 Created`)
  * `PUT /api/v1/incidents/{id}` — Acknowledge, escalate or close

---

## Technologies Used

* **.NET 10** & **C# 14**: Core runtime and language.
* **ASP.NET Core**: Web API framework.
* **Entity Framework Core** + **MySql.EntityFrameworkCore**: ORM and MySQL provider.
* **MySQL**: Primary database (Aiven in production).
* **Scalar.AspNetCore** & **Microsoft.AspNetCore.OpenApi**: Interactive OpenAPI documentation.
* **BCrypt.Net-Next**: Staff and patient password hashing.
* **System.IdentityModel.Tokens.Jwt**: JWT generation and validation.
* **QRCoder**: QR generation for e-mail vouchers.
* **Resend** (HTTPS API): Transactional e-mail.
* **Microsoft.Extensions.Localization**: Multi-language API messages.

---

## Getting Started

### Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/)
* [Docker](https://www.docker.com/) (for the MySQL container) or a local MySQL instance
* JetBrains Rider or Visual Studio 2026 / VS Code

### Setup Instructions

1. **Clone the repository:**
   ```bash
   git clone https://github.com/upc-pre-1ASI0730-2620-8155-SoliDevs/TriAid-Platform.git
   cd TriAid-Platform
   ```

2. **Start MySQL and create the database:**
   ```bash
   docker run -d --name triaid-mysql -p 3306:3306 -e MYSQL_ROOT_PASSWORD=triaid2026 -e MYSQL_DATABASE=triaid_platform mysql:8
   ```

3. **Configure the connection string** in `TriAidPlatform.API/appsettings.json` (`ConnectionStrings:DefaultConnection`). The schema and the seed data (plans, specialties, symptoms, admin user) are created automatically at startup.

4. **Restore and build:**
   ```bash
   dotnet restore
   dotnet build
   ```

5. **Run the application:**
   ```bash
   dotnet run --project TriAidPlatform.API
   ```

6. **Explore Interactive API Reference:**
   * Scalar Documentation: [http://localhost:5090/scalar/v1](http://localhost:5090/scalar/v1)
   * OpenAPI Specification: [http://localhost:5090/openapi/v1.json](http://localhost:5090/openapi/v1.json)
   * Production: [https://triaid-api.onrender.com/scalar/v1](https://triaid-api.onrender.com/scalar/v1)

7. **Optional environment variables** (e-mail delivery): `RESEND__ApiKey` and `RESEND__From`. Without them the voucher e-mail endpoint answers `503`.

---

## Project Structure

```
TriAidPlatform.API/
├── Iam/                     # IAM Bounded Context
│   ├── Application/         # Sign-in services, outbound ports (IPatientDirectory)
│   ├── Domain/              # User, Session, PatientSession aggregates, events
│   ├── Infrastructure/      # Token service, request authorization middleware
│   ├── Interfaces/REST/     # Authentication, PatientAuthentication, Sessions, Users
│   └── Resources/           # IAM localization resources
├── Subscription/            # Subscription Bounded Context
│   ├── Application/         # Command/Query services
│   ├── Domain/              # Subscription, Plan, Institution aggregates
│   ├── Infrastructure/      # Repositories
│   └── Interfaces/REST/     # Subscriptions, Plans, Institutions controllers
├── PatientRegistration/     # Patient Registration Bounded Context
│   ├── Application/         # Registration/episode services, PortalOverviewService, ports & adapters
│   ├── Domain/              # Patient, TriageEpisode aggregates, commands, events
│   ├── Infrastructure/      # Repositories, RegistrationSchema, BCrypt hasher
│   └── Interfaces/REST/     # Patients, TriageEpisodes, PatientPortal controllers
├── Devices/                 # Devices Bounded Context
│   ├── Domain/              # Device, VitalSignsReading
│   ├── Infrastructure/      # Repositories
│   └── Interfaces/REST/     # Devices, VitalSignsReadings controllers
├── TriageClassification/    # Triage Classification Bounded Context
│   ├── Application/         # NT-158 engine services, ClassificationLookup / TriageLookup adapters
│   ├── Domain/              # Classification aggregate, ETriageLevel, events
│   ├── Infrastructure/      # Repositories
│   └── Interfaces/REST/     # Classifications controller
├── SpecialtyAssignment/     # Specialty Assignment Bounded Context
│   ├── Application/         # Referral/voucher services, ReferralLookup / ReferralCloser adapters
│   ├── Domain/              # Referral, Specialty, Voucher aggregates, SpecialtyRules
│   ├── Infrastructure/      # Repositories
│   └── Interfaces/REST/     # SpecialtyAssignment, Symptoms, Vouchers controllers
├── Incidents/               # Incidents Bounded Context
│   ├── Application/         # Incident services
│   ├── Domain/              # Incident, IncidentAudit aggregates, IncidentMetric
│   ├── Infrastructure/      # Repositories, IncidentsSchema
│   └── Interfaces/REST/     # Incidents controller
├── Shared/                  # Shared Kernel & Infrastructure
│   ├── Application/         # Result<T>, SeedService
│   ├── Domain/              # IAggregateRoot, base repository interfaces, UoW
│   ├── Infrastructure/      # AppDbContext, VoucherCodeCipher, ResendEmailSender, OpenApi transformers
│   ├── Interfaces/          # TenantHttpContext, RoutePrefixConvention
│   └── Resources/Messages/  # ApiMessages (.resx, .es.resx)
├── Program.cs               # Startup configuration and DI registrations
└── appsettings.json         # Connection string, JWT and token settings
```

---

## Documentation

* **Interactive API reference**: `/scalar/v1` (every operation documents its summary, description, parameters and response types).
* **Changelog with release history**: [`CHANGELOG.md`](CHANGELOG.md)
* **Web application (Vue 3)**: [`SoliDevs-WebApplication_Tri-aid`](https://github.com/upc-pre-1ASI0730-2620-8155-SoliDevs/SoliDevs-WebApplication_Tri-aid)
* **Project report (C4, class diagrams, ERD, user stories)**: [`project-report`](https://github.com/upc-pre-1ASI0730-2620-8155-SoliDevs/project-report)

---

## Contributing & Changelog

* Gitflow: work on `feature/*` branches, merge into `develop` with `--no-ff`, one merge per version, tag on the merge commit (`vX.Y.Z`), and close each version with a `docs(changelog): add version X entry` commit.
* See [`CHANGELOG.md`](CHANGELOG.md) for version release notes.

---

## License

This project is licensed under the **MIT License**. See [`LICENSE.md`](LICENSE.md) for details.

Academic project of the course **Application Web Development (1ASI0730)**, UPC — ciclo 2026-20, team **SoliDevs**.
