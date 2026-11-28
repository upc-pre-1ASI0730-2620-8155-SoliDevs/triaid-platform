using TriAidPlatform.API.Shared.Infrastructure.Localization;
using Microsoft.AspNetCore.Mvc;
using TriAidPlatform.API.PatientRegistration.Domain.Model.Aggregates;
using TriAidPlatform.API.PatientRegistration.Domain.Model.Commands;
using TriAidPlatform.API.PatientRegistration.Domain.Model.ValueObjects;
using TriAidPlatform.API.PatientRegistration.Domain.Repositories;
using TriAidPlatform.API.PatientRegistration.Domain.Services;
using TriAidPlatform.API.PatientRegistration.Interfaces.REST.Resources;
using TriAidPlatform.API.PatientRegistration.Interfaces.REST.Transform;
using TriAidPlatform.API.Shared.Application.Patterns;
using TriAidPlatform.API.Shared.Infrastructure.Interfaces.Asp;

namespace TriAidPlatform.API.PatientRegistration.Interfaces.REST;

/// <summary>
/// REST facade of the Patient Registration bounded context (US06, US07, US08).
/// Exposes patient search, registration, temporary profiles and identity regularization under /patients.
/// </summary>
/// <param name="patientRegistrationService">Use cases of the bounded context.</param>
/// <param name="patientRepository">Repository used for read-only listings.</param>
[ApiController]
[Route("patients")]
[Produces("application/json")]
public class PatientsController(
    IPatientRegistrationService patientRegistrationService,
    IPatientRepository patientRepository,
    IApiMessages messages) : ControllerBase
{
    /// <summary>Lists every registered patient.</summary>
    [ProducesResponseType(typeof(IEnumerable<PatientResource>), StatusCodes.Status200OK)]
    [EndpointSummary("Get all patients")]
    [EndpointDescription("Lists the patients of the institution")]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PatientResource>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var tenant = HttpContext.StaffInstitution();
        var patients = await patientRepository.ListAsync(cancellationToken);
        // Staff only see the patients of their own institution.
        return Ok(patients.Where(p => tenant is null || p.Institution == tenant).Select(PatientResourceFromEntityAssembler.ToResourceFromEntity));
    }

    /// <summary>Gets a single patient by its identifier.</summary>
    [ProducesResponseType(typeof(PatientResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Get a patient by its id")]
    [EndpointDescription("Returns one patient")]
    [HttpGet("{patientId:int}")]
    public async Task<ActionResult<PatientResource>> GetById(int patientId, CancellationToken cancellationToken)
    {
        var patient = await patientRepository.FindByIdAsync(patientId, cancellationToken);
        return patient is null
            ? NotFound(new { message = messages["PatientNotFound", patientId] })
            : Ok(PatientResourceFromEntityAssembler.ToResourceFromEntity(patient));
    }

    /// <summary>Searches a patient by DNI to autocomplete the admission form (US06).</summary>
    [ProducesResponseType(typeof(PatientResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Get a patient by DNI")]
    [EndpointDescription("Searches a patient by identity document for the admission form")]
    [HttpGet("dni/{dni}")]
    public async Task<ActionResult<PatientResource>> GetByDniAsync(string dni, CancellationToken cancellationToken)
    {
        var patient = await patientRegistrationService.FindByDniAsync(dni, HttpContext.StaffInstitution() ?? string.Empty, cancellationToken);
        return patient is null
            ? NotFound(new { message = messages["PatientDniNotFound", dni] })
            : Ok(PatientResourceFromEntityAssembler.ToResourceFromEntity(patient));
    }

    /// <summary>Registers a patient with identity document (US06, US08).</summary>
    /// <param name="resource">Patient to register: identity document, names, birth date, sex and contact data.</param>
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EndpointSummary("Create patient")]
    [EndpointDescription("Registers a patient with identity document")]
    [HttpPost]
    public async Task<ActionResult> CreateAsync(
        [FromBody] CreatePatientResource resource, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(resource.Institution)) resource = resource with { Institution = HttpContext.StaffInstitution() };
            var command = PatientCommandFromResourceAssembler.ToCommandFromResource(resource);
            var result = await patientRegistrationService.RegisterAsync(command, cancellationToken);
            return ToCreatedResponse(result);
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { message = e.Message });
        }
    }

    /// <summary>Creates an emergency temporary profile for a patient without document (US07).</summary>
    /// <param name="resource">Temporary profile: estimated age, sex and the reason of arrival.</param>
    [ProducesResponseType(typeof(PatientResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EndpointSummary("Create temporary profile")]
    [EndpointDescription("Creates an emergency profile for a patient without document")]
    [HttpPost("temporary")]
    public async Task<ActionResult<PatientResource>> CreateTemporaryProfileAsync(
        [FromBody] CreateTemporaryProfileResource resource, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(resource.Institution)) resource = resource with { Institution = HttpContext.StaffInstitution() };
            var command = PatientCommandFromResourceAssembler.ToCommandFromResource(resource);
            var result = await patientRegistrationService.CreateTemporaryProfileAsync(command, cancellationToken);
            return result.Fold<ActionResult>(
                patient =>
                {
                    var created = PatientResourceFromEntityAssembler.ToResourceFromEntity(patient);
                    return CreatedAtAction(nameof(GetById), new { patientId = created.Id }, created);
                },
                ToErrorResponse);
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { message = e.Message });
        }
    }

    /// <summary>Assigns the official DNI to a temporary patient (US07, scenario 2).</summary>
    /// <param name="resource">Official identity document and names of the patient.</param>
    [ProducesResponseType(typeof(PatientResource), StatusCodes.Status200OK)]
    [EndpointSummary("Regularize identity")]
    [EndpointDescription("Completes the identity of a temporary patient")]
    [HttpPut("{patientId:int}/identity")]
    public async Task<ActionResult<PatientResource>> RegularizeIdentityAsync(
        int patientId, [FromBody] RegularizeIdentityResource resource, CancellationToken cancellationToken)
    {
        var command = PatientCommandFromResourceAssembler.ToCommandFromResource(resource);
        var result = await patientRegistrationService.RegularizeIdentityAsync(patientId, command, cancellationToken);
        return ToOkResponse(result);
    }

    /// <summary>Updates the contact data of a patient.</summary>
    /// <param name="resource">New phone, address and/or e-mail of the patient.</param>
    [ProducesResponseType(typeof(PatientResource), StatusCodes.Status200OK)]
    [EndpointSummary("Update contact data")]
    [EndpointDescription("Updates phone, address or e-mail of a patient")]
    [HttpPut("{patientId:int}/contact")]
    public async Task<ActionResult<PatientResource>> UpdateContactDataAsync(
        int patientId, [FromBody] UpdateContactResource resource, CancellationToken cancellationToken)
    {
        var command = PatientCommandFromResourceAssembler.ToCommandFromResource(resource);
        var result = await patientRegistrationService.UpdateContactDataAsync(patientId, command, cancellationToken);
        return ToOkResponse(result);
    }

    /// <summary>
    /// Enables the patient portal. The returned access code is shown once so the
    /// admission desk can hand it to the patient. Calling it again rotates the code.
    /// </summary>
    /// <param name="patientId">Patient identifier.</param>
    /// <param name="resource">Optional contact e-mail.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [ProducesResponseType(typeof(PortalEnabledResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Enable patient portal")]
    [EndpointDescription("Enables the portal or rotates the access code, returned once")]
    [HttpPost("{patientId:int}/portal")]
    public async Task<ActionResult<PortalEnabledResource>> EnablePortal(
        int patientId, [FromBody] EnablePortalResource resource, CancellationToken cancellationToken)
    {
        var result = await patientRegistrationService.EnablePortalAsync(
            patientId, new EnablePatientPortalCommand(resource.Email), cancellationToken);
        return result.Fold<ActionResult<PortalEnabledResource>>(
            r => Ok(new PortalEnabledResource(r.Patient.Id, r.Patient.Email, r.AccessCode)),
            error => error.Type == EPatientRegistrationErrorType.NotFound
                ? NotFound(new { message = (messages.Find("Registration", error.Type) ?? error.Message) })
                : BadRequest(new { message = (messages.Find("Registration", error.Type) ?? error.Message) }));
    }

    /// <summary>Patient just registered, with the one-time portal access code.</summary>
    private ActionResult ToCreatedResponse(Result<(Patient Patient, string AccessCode), PatientRegistrationError> result) =>
        result.Fold<ActionResult>(
            r =>
            {
                var created = PatientResourceFromEntityAssembler.ToResourceFromEntity(r.Patient);
                return CreatedAtAction(nameof(GetById), new { patientId = created.Id },
                    new PatientCreatedResource(created, r.AccessCode));
            },
            ToErrorResponse);

    private ActionResult<PatientResource> ToOkResponse(Result<Patient, PatientRegistrationError> result) =>
        result.Fold<ActionResult<PatientResource>>(
            patient => Ok(PatientResourceFromEntityAssembler.ToResourceFromEntity(patient)),
            error => ToErrorResponse(error));

    private ActionResult ToErrorResponse(PatientRegistrationError error) => error.Type switch
    {
        EPatientRegistrationErrorType.NotFound => NotFound(new { message = (messages.Find("Registration", error.Type) ?? error.Message) }),
        EPatientRegistrationErrorType.Conflict => Conflict(new { message = (messages.Find("Registration", error.Type) ?? error.Message) }),
        _ => BadRequest(new { message = (messages.Find("Registration", error.Type) ?? error.Message) })
    };
}
