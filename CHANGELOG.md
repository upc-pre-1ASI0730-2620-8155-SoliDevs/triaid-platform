# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [2.0.0] - 2026-11-28

Stable release of the Tri-Aid API: the complete emergency triage flow, from admission to the patient portal, for many institutions.

### Added
- Patient portal endpoints (`/api/v1/portal/overview`, `/portal/queue`) and patient sign-in (`/api/v1/auth/patient/login`).
- Sealed QR vouchers: `POST /vouchers/referral/{id}/issue`, `GET /vouchers/verify/{code}`, and delivery by e-mail (`POST /vouchers/referral/{id}/email`) with the QR embedded.
- Incidents bounded context (renamed from Alerting) with acknowledge and escalation to Trauma Shock.
- Staff accounts with roles and shifts, institution registration with trial subscription, plans and renewals.
- Institution isolation: every list, queue and report is scoped to the signed-in institution; DNI and e-mail are unique per institution.
- Localization of API messages in Spanish and English, selected by the `Accept-Language` header.
- Every operation documented for Scalar (summary, description, response types) and JWT Bearer security scheme.
- Project `README.md` and `LICENSE.md`.

### Changed
- Context mapping through ports: Patient Registration, Triage Classification, Specialty Assignment and IAM exchange flat summaries (`IClassificationLookup`, `IReferralLookup`, `IAdmissionLookup`, `ITriageLookup`, `IReferralCloser`, `IPatientDirectory`); no aggregate crosses a context boundary.
- Vouchers are auditable (`CreatedAt` / `UpdatedAt`); classification state `Assigned` lets the staff accept the suggestion before confirming.
- Referrals carry the institution of the signed-in staff member; the Institutional plan is no longer offered.

### Fixed
- Behind Render's TLS proxy the OpenAPI document advertises the public `https` address, so Scalar "Try it out" works from the deployed documentation.
- Invalid incident transitions answer `409` instead of `500`.


### Fixed after the release candidate (30/11)
- `PUT /episodes/{id}` only replaces the vital signs, as its documentation now states: the body must be a `vitals` object (any other shape answers `400` instead of being silently ignored), the state changes through the dedicated endpoints, and an episode of another institution answers `404`.
- `POST /specialty-assignment/episode/{id}/refer` accepts an optional `reason`: when the staff justifies choosing a specialty other than the suggested one, the referral is created with that justification instead of answering `409`. Without a reason the clinical rule still applies.

## [1.15.0] - 2026-11-28

### Added
- Project `README.md` (overview, DDD architecture, bounded contexts and endpoints, technologies, setup, structure) and `LICENSE.md` (MIT).

---

## [1.14.0] - 2026-11-28

### Added
- Every endpoint (74) documents its summary, description and response types for the OpenAPI document, so Scalar shows what each operation does and what it returns.

---

## [1.13.1] - 2026-11-28

### Fixed
- Scalar and the OpenAPI document advertise `https://triaid-api.onrender.com` behind Render's proxy instead of a mixed-content `http` address, so "Try it out" works from the deployed documentation.

---

## [1.13.0] - 2026-11-28

### Changed
- Bounded contexts no longer use each other's repositories. Attending an episode closes its referral through `IReferralCloser`; the voucher scanner and the voucher e-mail resolve the admission through `IAdmissionLookup`; referring a patient asks triage for the level through `ITriageLookup`. Subscriptions and the portal read the session through the Shared helpers. No API changes.

---

## [1.12.0] - 2026-11-28

### Changed
- The patient portal overview is assembled by `PortalOverviewService` (Patient Registration) through two outbound ports: `IClassificationLookup` (implemented by Triage Classification) and `IReferralLookup` (implemented by Specialty Assignment). The controller no longer touches other contexts' repositories; contexts exchange flat summaries instead of entities. No API changes.

---

## [1.11.0] - 2026-11-28

### Added
- Vouchers record `CreatedAt` / `UpdatedAt` (auditable), and the user stories and ADR decisions of the Specialty Assignment context are documented in code.

---

## [1.10.0] - 2026-11-28

### Added
- **Localized API messages:** the REST layer resolves the message of every error by key from `Shared/Resources/Messages/ApiMessages.resx` (English) and `ApiMessages.es.resx` (Spanish), following the request culture (`Accept-Language`, then `?culture=`). The domain keeps its own messages as fallback. Covers the thirty inline controller messages and the typed errors of specialty assignment, classification, registration, incidents and IAM.

---

## [1.9.0] - 2026-11-28

### Removed
- The Institutional plan. Its features (multi-site, hospital API integration, SLA) are not part of the product; the catalog now offers the Essential and Professional plans only.

---

## [1.8.0] - 2026-11-28

### Added
- `POST /api/v1/vouchers/referral/{id}/email` delivers the sealed voucher by e-mail (Resend, HTML with the QR) and can store the address as the patient's e-mail. Credentials come from `Resend__ApiKey` / `Resend__From`; without them the endpoint answers `503`.

---

## [1.7.0] - 2026-11-28

### Changed
- The DNI and the e-mail of a patient are unique **per institution** instead of system-wide: a person may hold a record at several institutions, each with its own history. The schema upgrade swaps both indexes on startup.
- The patient portal sign-in resolves the record by access code when the same DNI exists at more than one institution.

---

## [1.6.0] - 2026-11-28

### Added
- Patients and triage episodes now carry the institution of the staff member that registered them; the schema upgrade adds the column on startup.

### Changed
- **Tenant isolation:** patients, episodes, classifications, referrals and incidents lists only return the records of the signed-in staff member's institution, and waiting queues and portal queue positions are counted within the institution. Records created before this version must be tagged with their institution.

---

## [1.5.0] - 2026-11-27

### Fixed
- Referrals created from the triage flow now carry the institution of the signed-in staff member. Before they were stored with an empty institution, so the web client's tenant-scoped reads hid them and the panel, patients and reports kept showing the episode as not referred.

---

## [1.4.0] - 2026-11-27

### Added
- Classification state `Assigned`: the staff can accept the system suggestion before confirming it. Before, the state was collapsed into `Suggested`, so an approved suggestion came back as pending on the next read.

---

## [1.3.0] - 2026-11-27

### Fixed
- The specialty seed now includes Trauma Shock (TS-1), so a fresh database supports the critical-care escalation instead of relying on a manual insert.

---

## [1.2.0] - 2026-11-26

### Added
- **Patient portal access:** patients sign in from admission with a one-time access code (or an optional email) through `POST /api/v1/auth/patient/login`, receiving a 12-hour token scoped to their own record and isolated from the staff session.
- **Portal read endpoints:** `GET /api/v1/portal/overview` returns the patient, episode, classification, referral, vitals and sealed voucher token; `GET /api/v1/portal/queue` computes the live queue position for the same priority and specialty.
- **Sealed voucher QR:** voucher codes are sealed with AES-GCM before being shown or printed, so no patient data travels in clear; verification opens the sealed token and still accepts legacy codes.
- **Scanned admission:** a scanned voucher or episode code resolves to the patient for the admission desk.
- `POST /api/v1/patients/{id}/portal` regenerates the access code; `POST /api/v1/patients` returns it on registration.

### Changed
- Attending an episode closes its open referral, so the queue position reflected in the portal advances on its own.
- `VouchersController` now requires a staff session; anonymous and patient tokens are rejected.

### Security
- Voucher verification answers a uniform `404` for tampered codes and `401` for missing or invalid sessions.

---

## [1.1.0] - 2026-11-26

### Added
- **Incidents bounded context (renamed from Alerting):** `IncidentsController` manages the clinical lifecycle of incidents under `/api/v1/incidents`, with `IncidentId` as a strongly typed identifier, `IncidentsError` for failure reporting, audit timestamps on the aggregate and command services returning `Result<T>`.
- **Schema upgrade on startup:** `IncidentsSchema` renames the legacy `alert` table to `incidents`, adds the audit columns and backfills them, so existing deployments keep their rows without manual steps.

### Changed
- **REST path:** alerts are now served from `/api/v1/incidents`; `/api/v1/alerts` no longer exists. The web client was updated to the new path in the same release.
- Invalid state transitions (resolving an escalated incident) answer `409` instead of `500`.

### Fixed
- Restored the value-conversion persistence of value objects (JSON metric, `clinic_id` and `status` columns) that the refactor had swapped for owned types, and the ORM constructor that built value objects during row hydration.

---

## [1.0.0] - 2026-11-12

### Added
- **First Stable Release:**
  - Seven bounded contexts and a shared kernel serving the complete clinical workflow: patient registration, vital signs recording, NT-158 triage classification, automatic alerting, specialty referral, voucher issuance, subscriptions, and device inventory.
  - Full web client contract alignment (ADR-010): session management, anonymous staff registration, string episode identifiers, specialty-by-name referrals, and institution-scoped resources.
- **Release Engineering:**
  - Merge-based version history from 0.1.0 to 0.11.0, with one annotated tag per feature merge into `develop` and this changelog as the release record.

### Changed
- Nothing yet.

### Fixed
- **Approval Flow:**
  - Preserved the client approval state between the approve and confirm steps of classification updates, ensuring alerts are generated exactly once per confirmed classification.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.11.0] - 2026-11-11

### Added
- **Devices Bounded Context:**
  - Domain layer: `Device` aggregate with `EDeviceType`, online state, triage episode linking (`LinkedEpisodeId`) and institution tagging; `VitalSignsReading` aggregate for captured measurements.
  - Application layer: `CreateDeviceCommand` and `UpdateDeviceCommand` accepting the frontend device record on create.
  - Infrastructure layer: `DeviceRepository` and `VitalSignsReadingRepository` with `DeviceConfiguration` and `VitalSignsReadingConfiguration` EF Core mappings; conversion of the last-use timestamp between the frontend time format and the stored date.
  - Interfaces layer: `DevicesController` with `PUT /api/v1/devices/{id}` to update the full device record and `DELETE /api/v1/devices/{id}` to remove a device from the inventory.
- **Endpoint Documentation:**
  - Documented parameters and responses of the device endpoints.

### Changed
- **Resource Mapping:**
  - Moved device resource mapping to a resource-from-entity assembler.
  - Made the device serial number optional and stamped the registration date when a device is created.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.10.0] - 2026-11-11

### Added
- **Alerting Queries & Commands:**
  - Domain layer: `CreateAlertCommand`, `UpdateAlertCommand`, `AcknowledgeAlertCommand` and `EscalateAlertCommand` implementing the severity state machine; `GetActiveAlertsQuery`, `ListAllAlertsQuery` and `GetAlertByIdQuery`.
  - Application layer: `AlertCommandService` and `AlertQueryService` handlers; `ListAsync` and `GetByIdAsync` methods on `IAlertRepository`.
  - Interfaces layer: enriched `AlertResource` with patient details and severity representation.
- **RESTful Alert Endpoints:**
  - Added `AlertsController` with full CRUD under `/api/v1/alerts`, plus input resources (`CreateAlertResource`, `UpdateAlertResource`, `EscalateAlertResource`) and the command assemblers (`AlertCommandFromResourceAssemblers`, `AcknowledgeAlertCommandFromResourceAssembler`, `EscalateAlertCommandFromResourceAssembler`, `AlertResourceFromEntityAssembler`).

### Changed
- Nothing yet.

### Fixed
- **Query Reliability:**
  - Evaluated active alert queries in memory to avoid Entity Framework Core translation errors on complex filters.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.9.0] - 2026-11-11

### Added
- **Voucher Persistence & Symptom Catalog:**
  - Domain layer: `Voucher` aggregate with `IVoucherRepository`.
  - Infrastructure layer: `VoucherRepository` with EF Core configuration.
  - Interfaces layer: `VouchersController` for voucher issuance and `SymptomsController` exposing the sixteen-symptom clinical catalog under `/api/v1/symptoms`.
- **Referral Records for the Web Client:**
  - Exposed referral records under `/api/v1/specialty-assignment/referrals`, accepting the specialty by name plus symptom and institution data.

### Changed
- **Contract Alignment:**
  - Aligned triage classification episode identifiers with the web client (string identifiers).
  - Opened subscription endpoints to the web client contract.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.8.0] - 2026-11-11

### Added
- **Session Management:**
  - Domain layer: `Session` aggregate for work sessions.
  - Interfaces layer: `SessionsController` with `GET /api/v1/sessions`, `POST /api/v1/sessions` and `DELETE /api/v1/sessions/{id}` for web client session handling.
  - Anonymous staff registration and plain password exposure scoped to the course authentication model.

### Changed
- **Web Client Contract:**
  - Opened staff endpoints to the web client contract.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.7.0] - 2026-11-11

### Changed
- **API Conventions:**
  - Applied a global `api/v1` route prefix through `RoutePrefixConvention`, with camelCase enum serialization via `JsonStringEnumConverter` for all resources.

### Fixed
- **Startup:**
  - Ensured the database schema is created before seeding on startup.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Added
- Nothing yet.

### Security
- Nothing yet.

---

## [0.6.0] - 2026-11-11

### Added
- **Cross-Context Integration:**
  - Integrated the Triage Classification, Specialty Assignment, Devices, and Subscription bounded contexts into `develop`.
  - Added `VitalSignsReadingAssembler` mapping helper for device-to-triage vital sign transformation.

### Changed
- Nothing yet.

### Fixed
- **Merge Hygiene:**
  - Resolved `Program.cs` and `AppDbContext` conflicts across bounded contexts during the integration branch.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.5.0] - 2026-11-10

### Added
- **Subscription Bounded Context:**
  - Domain layer: `Subscription` and `Institution` aggregates with `ISubscriptionRepository` and `IInstitutionRepository`.
  - Domain services: `IPaymentGateway` port.
  - Infrastructure layer: `SubscriptionRepository`, `PlanRepository`, `InstitutionRepository` and the `SimulatedPaymentGateway`.
  - Application layer: `SubscriptionCommandService` and `SubscriptionQueryService`.
  - Interfaces layer: `SubscriptionsController`, `PlansController` and `InstitutionsController` with the subscription REST facade compatible with the web client.
- **IAM REST Facade:**
  - Interfaces layer: `UsersController` with IAM REST resources, assemblers and controllers, with role-based access control.

### Changed
- **Host Composition:**
  - Wired JWT authentication and the database context in the host.
  - Consolidated EF model configuration across bounded contexts after the devices merge.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- **Endpoint Protection:**
  - Authenticated subscription endpoints through the IAM middleware.

---

## [0.4.0] - 2026-11-10

### Added
- **Specialty Assignment Bounded Context:**
  - Domain layer: `Specialty`, `Referral` and `Voucher` aggregates; `ReferEpisodeCommand`, `ReassignReferralCommand`; `ReferralCreatedEvent` and `ReferralReassignedEvent`; `SuggestSpecialtyQuery` and `GetReferralByEpisodeQuery`; `SpecialtyRules` clinical referral rules (US30-US33).
  - Application layer: `SpecialtyAssignmentService`.
  - Infrastructure layer: `SpecialtyRepository`, `ReferralRepository` and `VoucherRepository` with EF Core configuration and `SpecialtyCatalogSeed`.
  - Interfaces layer: REST facade with `ReferEpisodeResource` and `ReassignReferralResource`.

### Changed
- Nothing yet.

### Fixed
- **Alerting Persistence:**
  - Corrected the alerting owned-type configuration while wiring the specialty assignment services.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.3.0] - 2026-11-10

### Added
- **Triage Classification Bounded Context:**
  - Domain layer: `Classification` aggregate with `ETriageLevel`, `EClassificationState` and `VitalSignsSummary` value objects; `NT158Engine` normative triage engine with the normative rule table (US19).
  - Commands and queries: `SuggestClassificationCommand`, `ModifyClassificationCommand`, `ConfirmClassificationCommand`, `GetAllClassificationsQuery` and `GetClassificationByEpisodeQuery`.
  - Domain events: `ClassificationConfirmedEvent` and `ClassificationModifiedEvent`.
  - Application layer: `ClassificationCommandService` and `ClassificationQueryService`.
  - Infrastructure layer: `IClassificationRepository` contract and `ClassificationRepository` with EF Core mapping.
  - Interfaces layer: `/triage-classifications` facade in `ClassificationsController` with `ClassificationResource`, `SuggestClassificationResource`, `ModifyClassificationResource` and the resource/command assemblers.

### Changed
- Nothing yet.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.2.0] - 2026-11-06

### Added
- **Alerting Bounded Context:**
  - Domain layer: `Alert` aggregate with clinical context (patient, episode, priority, `EAlertLevel` and `AlertMetric`), `AlertStatus` and `ClinicId` value objects.
  - Commands: `CreateAlertCommand`, `UpdateAlertCommand`, `AcknowledgeAlertCommand` and `EscalateAlertCommand` to retrieve active alerts, acknowledge them, and escalate them to a destination.
  - Infrastructure layer: `IAlertRepository` contract and `AlertRepository` with EF Core persistence configuration.

### Changed
- Nothing yet.

### Fixed
- **Initialization:**
  - Initialized alert metric properties to prevent null reference exceptions.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- **Clinic Data Isolation:**
  - Clinic-scoped alert queries and commands to isolate alert data by clinic.

---

## [0.1.0] - 2026-11-04

### Added
- **API Foundation:**
  - Initial TriAid Platform API with ASP.NET Core and .NET 10 configuration.
  - Data access layer integration with MySQL via Entity Framework Core and database schema auto-creation at startup.
  - OpenAPI support with the interactive Scalar documentation UI for local development.
- **Patient Registration Bounded Context:**
  - Domain layer: `Patient` and `TriageEpisode` aggregates with `Sex` and `EEpisodeState` value objects.
  - Commands: `CreatePatientCommand`, `CreateTemporaryProfileCommand`, `RegularizeIdentityCommand`, `UpdateContactCommand` and `OpenTriageEpisodeCommand`.
  - Domain events: `PatientRegisteredEvent`.
  - Application layer: `PatientRegistrationService` and `TriageEpisodeService` for patient listing, retrieval, DNI lookup, registration flows, temporary profile creation, identity regularization, contact updates, episode opening, patient episode queries, triage start, and attended or referred status transitions.
  - Infrastructure layer: `IPatientRepository`/`ITriageEpisodeRepository` contracts with their EF Core repositories.
- **Shared Kernel:**
  - `AggregateRoot`/`IAggregateRoot`, `Error`, `IEvent`, `IEntityId`, `IAuditableEntity`, `IBaseRepository` and `IUnitOfWork` patterns supporting repository-based persistence and consistent API conventions, plus the `Result` application model.

### Changed
- **Route Conventions:**
  - Standardized API route naming to kebab-case and enabled lowercase URLs for cleaner endpoint conventions.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- **Baseline Configuration:**
  - Baseline configuration for HTTPS redirection and protected API exposure in the ASP.NET Core pipeline.

---

## [2.0.0] - 2026-11-28

Stable release of the Tri-Aid API: the complete emergency triage flow, from admission to the patient portal, for many institutions.

### Added
- Patient portal endpoints (`/api/v1/portal/overview`, `/portal/queue`) and patient sign-in (`/api/v1/auth/patient/login`).
- Sealed QR vouchers: `POST /vouchers/referral/{id}/issue`, `GET /vouchers/verify/{code}`, and delivery by e-mail (`POST /vouchers/referral/{id}/email`) with the QR embedded.
- Incidents bounded context (renamed from Alerting) with acknowledge and escalation to Trauma Shock.
- Staff accounts with roles and shifts, institution registration with trial subscription, plans and renewals.
- Institution isolation: every list, queue and report is scoped to the signed-in institution; DNI and e-mail are unique per institution.
- Localization of API messages in Spanish and English, selected by the `Accept-Language` header.
- Every operation documented for Scalar (summary, description, response types) and JWT Bearer security scheme.
- Project `README.md` and `LICENSE.md`.

### Changed
- Context mapping through ports: Patient Registration, Triage Classification, Specialty Assignment and IAM exchange flat summaries (`IClassificationLookup`, `IReferralLookup`, `IAdmissionLookup`, `ITriageLookup`, `IReferralCloser`, `IPatientDirectory`); no aggregate crosses a context boundary.
- Vouchers are auditable (`CreatedAt` / `UpdatedAt`); classification state `Assigned` lets the staff accept the suggestion before confirming.
- Referrals carry the institution of the signed-in staff member; the Institutional plan is no longer offered.

### Fixed
- Behind Render's TLS proxy the OpenAPI document advertises the public `https` address, so Scalar "Try it out" works from the deployed documentation.
- Invalid incident transitions answer `409` instead of `500`.


### Fixed after the release candidate (30/11)
- `PUT /episodes/{id}` only replaces the vital signs, as its documentation now states: the body must be a `vitals` object (any other shape answers `400` instead of being silently ignored), the state changes through the dedicated endpoints, and an episode of another institution answers `404`.
- `POST /specialty-assignment/episode/{id}/refer` accepts an optional `reason`: when the staff justifies choosing a specialty other than the suggested one, the referral is created with that justification instead of answering `409`. Without a reason the clinical rule still applies.
- `POST /api/v1/auth/register` now also persists the `Institution` entity together with its trial subscription in a single transaction, so `GET /api/v1/institutions` lists every contracting hospital instead of returning an empty catalog.
- Linking a device to a triage episode validates that the episode exists through the new `IEpisodeLookup` port (answered by Patient Registration), answering `404 episode-not-found` instead of leaving a dangling device-to-episode reference.
- Staff credentials are stored only as BCrypt hashes: the plain-text password formerly kept alongside the hash is removed from the `User` aggregate, so no user response exposes it anymore.

## [1.15.0] - 2026-11-28

### Added
- Project `README.md` (overview, DDD architecture, bounded contexts and endpoints, technologies, setup, structure) and `LICENSE.md` (MIT).

---

## [1.14.0] - 2026-11-28

### Added
- Every endpoint (74) documents its summary, description and response types for the OpenAPI document, so Scalar shows what each operation does and what it returns.

---

## [1.13.1] - 2026-11-28

### Fixed
- Scalar and the OpenAPI document advertise `https://triaid-api.onrender.com` behind Render's proxy instead of a mixed-content `http` address, so "Try it out" works from the deployed documentation.

---

## [1.13.0] - 2026-11-28

### Changed
- Bounded contexts no longer use each other's repositories. Attending an episode closes its referral through `IReferralCloser`; the voucher scanner and the voucher e-mail resolve the admission through `IAdmissionLookup`; referring a patient asks triage for the level through `ITriageLookup`. Subscriptions and the portal read the session through the Shared helpers. No API changes.

---

## [1.12.0] - 2026-11-28

### Changed
- The patient portal overview is assembled by `PortalOverviewService` (Patient Registration) through two outbound ports: `IClassificationLookup` (implemented by Triage Classification) and `IReferralLookup` (implemented by Specialty Assignment). The controller no longer touches other contexts' repositories; contexts exchange flat summaries instead of entities. No API changes.

---

## [1.11.0] - 2026-11-28

### Added
- Vouchers record `CreatedAt` / `UpdatedAt` (auditable), and the user stories and ADR decisions of the Specialty Assignment context are documented in code.

---

## [1.10.0] - 2026-11-28

### Added
- **Localized API messages:** the REST layer resolves the message of every error by key from `Shared/Resources/Messages/ApiMessages.resx` (English) and `ApiMessages.es.resx` (Spanish), following the request culture (`Accept-Language`, then `?culture=`). The domain keeps its own messages as fallback. Covers the thirty inline controller messages and the typed errors of specialty assignment, classification, registration, incidents and IAM.

---

## [1.9.0] - 2026-11-28

### Removed
- The Institutional plan. Its features (multi-site, hospital API integration, SLA) are not part of the product; the catalog now offers the Essential and Professional plans only.

---

## [1.8.0] - 2026-11-28

### Added
- `POST /api/v1/vouchers/referral/{id}/email` delivers the sealed voucher by e-mail (Resend, HTML with the QR) and can store the address as the patient's e-mail. Credentials come from `Resend__ApiKey` / `Resend__From`; without them the endpoint answers `503`.

---

## [1.7.0] - 2026-11-28

### Changed
- The DNI and the e-mail of a patient are unique **per institution** instead of system-wide: a person may hold a record at several institutions, each with its own history. The schema upgrade swaps both indexes on startup.
- The patient portal sign-in resolves the record by access code when the same DNI exists at more than one institution.

---

## [1.6.0] - 2026-11-28

### Added
- Patients and triage episodes now carry the institution of the staff member that registered them; the schema upgrade adds the column on startup.

### Changed
- **Tenant isolation:** patients, episodes, classifications, referrals and incidents lists only return the records of the signed-in staff member's institution, and waiting queues and portal queue positions are counted within the institution. Records created before this version must be tagged with their institution.

---

## [1.5.0] - 2026-11-27

### Fixed
- Referrals created from the triage flow now carry the institution of the signed-in staff member. Before they were stored with an empty institution, so the web client's tenant-scoped reads hid them and the panel, patients and reports kept showing the episode as not referred.

---

## [1.4.0] - 2026-11-27

### Added
- Classification state `Assigned`: the staff can accept the system suggestion before confirming it. Before, the state was collapsed into `Suggested`, so an approved suggestion came back as pending on the next read.

---

## [1.3.0] - 2026-11-27

### Fixed
- The specialty seed now includes Trauma Shock (TS-1), so a fresh database supports the critical-care escalation instead of relying on a manual insert.

---

## [1.2.0] - 2026-11-26

### Added
- **Patient portal access:** patients sign in from admission with a one-time access code (or an optional email) through `POST /api/v1/auth/patient/login`, receiving a 12-hour token scoped to their own record and isolated from the staff session.
- **Portal read endpoints:** `GET /api/v1/portal/overview` returns the patient, episode, classification, referral, vitals and sealed voucher token; `GET /api/v1/portal/queue` computes the live queue position for the same priority and specialty.
- **Sealed voucher QR:** voucher codes are sealed with AES-GCM before being shown or printed, so no patient data travels in clear; verification opens the sealed token and still accepts legacy codes.
- **Scanned admission:** a scanned voucher or episode code resolves to the patient for the admission desk.
- `POST /api/v1/patients/{id}/portal` regenerates the access code; `POST /api/v1/patients` returns it on registration.

### Changed
- Attending an episode closes its open referral, so the queue position reflected in the portal advances on its own.
- `VouchersController` now requires a staff session; anonymous and patient tokens are rejected.

### Security
- Voucher verification answers a uniform `404` for tampered codes and `401` for missing or invalid sessions.

---

## [1.1.0] - 2026-11-26

### Added
- **Incidents bounded context (renamed from Alerting):** `IncidentsController` manages the clinical lifecycle of incidents under `/api/v1/incidents`, with `IncidentId` as a strongly typed identifier, `IncidentsError` for failure reporting, audit timestamps on the aggregate and command services returning `Result<T>`.
- **Schema upgrade on startup:** `IncidentsSchema` renames the legacy `alert` table to `incidents`, adds the audit columns and backfills them, so existing deployments keep their rows without manual steps.

### Changed
- **REST path:** alerts are now served from `/api/v1/incidents`; `/api/v1/alerts` no longer exists. The web client was updated to the new path in the same release.
- Invalid state transitions (resolving an escalated incident) answer `409` instead of `500`.

### Fixed
- Restored the value-conversion persistence of value objects (JSON metric, `clinic_id` and `status` columns) that the refactor had swapped for owned types, and the ORM constructor that built value objects during row hydration.

---

## [1.0.0] - 2026-11-12

### Added
- **First Stable Release:**
  - Seven bounded contexts and a shared kernel serving the complete clinical workflow: patient registration, vital signs recording, NT-158 triage classification, automatic alerting, specialty referral, voucher issuance, subscriptions, and device inventory.
  - Full web client contract alignment (ADR-010): session management, anonymous staff registration, string episode identifiers, specialty-by-name referrals, and institution-scoped resources.
- **Release Engineering:**
  - Merge-based version history from 0.1.0 to 0.11.0, with one annotated tag per feature merge into `develop` and this changelog as the release record.

### Changed
- Nothing yet.

### Fixed
- **Approval Flow:**
  - Preserved the client approval state between the approve and confirm steps of classification updates, ensuring alerts are generated exactly once per confirmed classification.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.11.0] - 2026-11-11

### Added
- **Devices Bounded Context:**
  - Domain layer: `Device` aggregate with `EDeviceType`, online state, triage episode linking (`LinkedEpisodeId`) and institution tagging; `VitalSignsReading` aggregate for captured measurements.
  - Application layer: `CreateDeviceCommand` and `UpdateDeviceCommand` accepting the frontend device record on create.
  - Infrastructure layer: `DeviceRepository` and `VitalSignsReadingRepository` with `DeviceConfiguration` and `VitalSignsReadingConfiguration` EF Core mappings; conversion of the last-use timestamp between the frontend time format and the stored date.
  - Interfaces layer: `DevicesController` with `PUT /api/v1/devices/{id}` to update the full device record and `DELETE /api/v1/devices/{id}` to remove a device from the inventory.
- **Endpoint Documentation:**
  - Documented parameters and responses of the device endpoints.

### Changed
- **Resource Mapping:**
  - Moved device resource mapping to a resource-from-entity assembler.
  - Made the device serial number optional and stamped the registration date when a device is created.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.10.0] - 2026-11-11

### Added
- **Alerting Queries & Commands:**
  - Domain layer: `CreateAlertCommand`, `UpdateAlertCommand`, `AcknowledgeAlertCommand` and `EscalateAlertCommand` implementing the severity state machine; `GetActiveAlertsQuery`, `ListAllAlertsQuery` and `GetAlertByIdQuery`.
  - Application layer: `AlertCommandService` and `AlertQueryService` handlers; `ListAsync` and `GetByIdAsync` methods on `IAlertRepository`.
  - Interfaces layer: enriched `AlertResource` with patient details and severity representation.
- **RESTful Alert Endpoints:**
  - Added `AlertsController` with full CRUD under `/api/v1/alerts`, plus input resources (`CreateAlertResource`, `UpdateAlertResource`, `EscalateAlertResource`) and the command assemblers (`AlertCommandFromResourceAssemblers`, `AcknowledgeAlertCommandFromResourceAssembler`, `EscalateAlertCommandFromResourceAssembler`, `AlertResourceFromEntityAssembler`).

### Changed
- Nothing yet.

### Fixed
- **Query Reliability:**
  - Evaluated active alert queries in memory to avoid Entity Framework Core translation errors on complex filters.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.9.0] - 2026-11-11

### Added
- **Voucher Persistence & Symptom Catalog:**
  - Domain layer: `Voucher` aggregate with `IVoucherRepository`.
  - Infrastructure layer: `VoucherRepository` with EF Core configuration.
  - Interfaces layer: `VouchersController` for voucher issuance and `SymptomsController` exposing the sixteen-symptom clinical catalog under `/api/v1/symptoms`.
- **Referral Records for the Web Client:**
  - Exposed referral records under `/api/v1/specialty-assignment/referrals`, accepting the specialty by name plus symptom and institution data.

### Changed
- **Contract Alignment:**
  - Aligned triage classification episode identifiers with the web client (string identifiers).
  - Opened subscription endpoints to the web client contract.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.8.0] - 2026-11-11

### Added
- **Session Management:**
  - Domain layer: `Session` aggregate for work sessions.
  - Interfaces layer: `SessionsController` with `GET /api/v1/sessions`, `POST /api/v1/sessions` and `DELETE /api/v1/sessions/{id}` for web client session handling.
  - Anonymous staff registration and plain password exposure scoped to the course authentication model.

### Changed
- **Web Client Contract:**
  - Opened staff endpoints to the web client contract.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.7.0] - 2026-11-11

### Changed
- **API Conventions:**
  - Applied a global `api/v1` route prefix through `RoutePrefixConvention`, with camelCase enum serialization via `JsonStringEnumConverter` for all resources.

### Fixed
- **Startup:**
  - Ensured the database schema is created before seeding on startup.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Added
- Nothing yet.

### Security
- Nothing yet.

---

## [0.6.0] - 2026-11-11

### Added
- **Cross-Context Integration:**
  - Integrated the Triage Classification, Specialty Assignment, Devices, and Subscription bounded contexts into `develop`.
  - Added `VitalSignsReadingAssembler` mapping helper for device-to-triage vital sign transformation.

### Changed
- Nothing yet.

### Fixed
- **Merge Hygiene:**
  - Resolved `Program.cs` and `AppDbContext` conflicts across bounded contexts during the integration branch.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.5.0] - 2026-11-10

### Added
- **Subscription Bounded Context:**
  - Domain layer: `Subscription` and `Institution` aggregates with `ISubscriptionRepository` and `IInstitutionRepository`.
  - Domain services: `IPaymentGateway` port.
  - Infrastructure layer: `SubscriptionRepository`, `PlanRepository`, `InstitutionRepository` and the `SimulatedPaymentGateway`.
  - Application layer: `SubscriptionCommandService` and `SubscriptionQueryService`.
  - Interfaces layer: `SubscriptionsController`, `PlansController` and `InstitutionsController` with the subscription REST facade compatible with the web client.
- **IAM REST Facade:**
  - Interfaces layer: `UsersController` with IAM REST resources, assemblers and controllers, with role-based access control.

### Changed
- **Host Composition:**
  - Wired JWT authentication and the database context in the host.
  - Consolidated EF model configuration across bounded contexts after the devices merge.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- **Endpoint Protection:**
  - Authenticated subscription endpoints through the IAM middleware.

---

## [0.4.0] - 2026-11-10

### Added
- **Specialty Assignment Bounded Context:**
  - Domain layer: `Specialty`, `Referral` and `Voucher` aggregates; `ReferEpisodeCommand`, `ReassignReferralCommand`; `ReferralCreatedEvent` and `ReferralReassignedEvent`; `SuggestSpecialtyQuery` and `GetReferralByEpisodeQuery`; `SpecialtyRules` clinical referral rules (US30-US33).
  - Application layer: `SpecialtyAssignmentService`.
  - Infrastructure layer: `SpecialtyRepository`, `ReferralRepository` and `VoucherRepository` with EF Core configuration and `SpecialtyCatalogSeed`.
  - Interfaces layer: REST facade with `ReferEpisodeResource` and `ReassignReferralResource`.

### Changed
- Nothing yet.

### Fixed
- **Alerting Persistence:**
  - Corrected the alerting owned-type configuration while wiring the specialty assignment services.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.3.0] - 2026-11-10

### Added
- **Triage Classification Bounded Context:**
  - Domain layer: `Classification` aggregate with `ETriageLevel`, `EClassificationState` and `VitalSignsSummary` value objects; `NT158Engine` normative triage engine with the normative rule table (US19).
  - Commands and queries: `SuggestClassificationCommand`, `ModifyClassificationCommand`, `ConfirmClassificationCommand`, `GetAllClassificationsQuery` and `GetClassificationByEpisodeQuery`.
  - Domain events: `ClassificationConfirmedEvent` and `ClassificationModifiedEvent`.
  - Application layer: `ClassificationCommandService` and `ClassificationQueryService`.
  - Infrastructure layer: `IClassificationRepository` contract and `ClassificationRepository` with EF Core mapping.
  - Interfaces layer: `/triage-classifications` facade in `ClassificationsController` with `ClassificationResource`, `SuggestClassificationResource`, `ModifyClassificationResource` and the resource/command assemblers.

### Changed
- Nothing yet.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- Nothing yet.

---

## [0.2.0] - 2026-11-06

### Added
- **Alerting Bounded Context:**
  - Domain layer: `Alert` aggregate with clinical context (patient, episode, priority, `EAlertLevel` and `AlertMetric`), `AlertStatus` and `ClinicId` value objects.
  - Commands: `CreateAlertCommand`, `UpdateAlertCommand`, `AcknowledgeAlertCommand` and `EscalateAlertCommand` to retrieve active alerts, acknowledge them, and escalate them to a destination.
  - Infrastructure layer: `IAlertRepository` contract and `AlertRepository` with EF Core persistence configuration.

### Changed
- Nothing yet.

### Fixed
- **Initialization:**
  - Initialized alert metric properties to prevent null reference exceptions.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- **Clinic Data Isolation:**
  - Clinic-scoped alert queries and commands to isolate alert data by clinic.

---

## [0.1.0] - 2026-11-04

### Added
- **API Foundation:**
  - Initial TriAid Platform API with ASP.NET Core and .NET 10 configuration.
  - Data access layer integration with MySQL via Entity Framework Core and database schema auto-creation at startup.
  - OpenAPI support with the interactive Scalar documentation UI for local development.
- **Patient Registration Bounded Context:**
  - Domain layer: `Patient` and `TriageEpisode` aggregates with `Sex` and `EEpisodeState` value objects.
  - Commands: `CreatePatientCommand`, `CreateTemporaryProfileCommand`, `RegularizeIdentityCommand`, `UpdateContactCommand` and `OpenTriageEpisodeCommand`.
  - Domain events: `PatientRegisteredEvent`.
  - Application layer: `PatientRegistrationService` and `TriageEpisodeService` for patient listing, retrieval, DNI lookup, registration flows, temporary profile creation, identity regularization, contact updates, episode opening, patient episode queries, triage start, and attended or referred status transitions.
  - Infrastructure layer: `IPatientRepository`/`ITriageEpisodeRepository` contracts with their EF Core repositories.
- **Shared Kernel:**
  - `AggregateRoot`/`IAggregateRoot`, `Error`, `IEvent`, `IEntityId`, `IAuditableEntity`, `IBaseRepository` and `IUnitOfWork` patterns supporting repository-based persistence and consistent API conventions, plus the `Result` application model.

### Changed
- **Route Conventions:**
  - Standardized API route naming to kebab-case and enabled lowercase URLs for cleaner endpoint conventions.

### Fixed
- Nothing yet.

### Deprecated
- Nothing yet.

### Removed
- Nothing yet.

### Security
- **Baseline Configuration:**
  - Baseline configuration for HTTPS redirection and protected API exposure in the ASP.NET Core pipeline.
