using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using TriAidPlatform.API.Devices.Domain.Model.Aggregates;
using TriAidPlatform.API.Devices.Domain.Repositories;
using TriAidPlatform.API.Devices.Interfaces.REST.Resources;
using TriAidPlatform.API.Devices.Interfaces.REST.Transform;
using TriAidPlatform.API.Shared.Domain.Repositories;

namespace TriAidPlatform.API.Devices.Interfaces.REST.Controllers;

/// <summary>
/// REST controller for managing devices.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces(MediaTypeNames.Application.Json)]
public class DevicesController(
    IDeviceRepository deviceRepository,
    IUnitOfWork unitOfWork,
    TriAidPlatform.API.Devices.Application.OutboundServices.IEpisodeLookup episodeLookup) : ControllerBase
{
    /// <summary>
    /// Creates a new device.
    /// </summary>
    /// <param name="resource">Device record sent by the frontend.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The created device with its identifier, or 400 when the record is not valid.</returns>
    [ProducesResponseType(typeof(DeviceResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [EndpointSummary("Create device")]
    [EndpointDescription("Registers a clinical device so it can be linked to an episode")]
    [HttpPost]
    public async Task<ActionResult<DeviceResource>> CreateDevice(
        [FromBody] CreateDeviceResource resource,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = CreateDeviceCommandFromResourceAssembler.ToCommandFromResource(resource);
            var device = new Device(command);
            await deviceRepository.AddAsync(device, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);

            var deviceResource = DeviceResourceFromEntityAssembler.ToResourceFromEntity(device);
            return CreatedAtAction(nameof(GetDeviceById), new { id = deviceResource.Id }, deviceResource);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Gets a device by its unique identifier.
    /// </summary>
    /// <param name="id">Identifier of the device.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The device, or 404 when it does not exist.</returns>
    [ProducesResponseType(typeof(DeviceResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Get a device by its id")]
    [EndpointDescription("Returns one device of the catalog")]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceResource>> GetDeviceById(int id, CancellationToken cancellationToken)
    {
        var device = await deviceRepository.FindByIdAsync(id, cancellationToken);
        if (device is null) return NotFound();

        return Ok(DeviceResourceFromEntityAssembler.ToResourceFromEntity(device));
    }

    /// <summary>
    /// Gets all registered devices.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The device inventory.</returns>
    [ProducesResponseType(typeof(IEnumerable<DeviceResource>), StatusCodes.Status200OK)]
    [EndpointSummary("Get all devices")]
    [EndpointDescription("Lists every registered device")]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DeviceResource>>> GetAllDevices(CancellationToken cancellationToken)
    {
        var devices = await deviceRepository.ListAsync(cancellationToken);
        var deviceResources = devices.Select(DeviceResourceFromEntityAssembler.ToResourceFromEntity);

        return Ok(deviceResources);
    }

    /// <summary>
    /// Replaces the full record of a device with the one sent by the frontend.
    /// </summary>
    /// <param name="id">Identifier of the device.</param>
    /// <param name="resource">Full device record.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The updated device, or 404 when it does not exist.</returns>
    [ProducesResponseType(typeof(DeviceResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Update device")]
    [EndpointDescription("Updates the name, type or status of a device")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<DeviceResource>> UpdateDevice(
        int id,
        [FromBody] UpdateDeviceResource resource,
        CancellationToken cancellationToken)
    {
        var device = await deviceRepository.FindByIdAsync(id, cancellationToken);
        if (device is null) return NotFound();

        // Validate that the target episode exists before linking (404 instead
        // of leaving a dangling device-to-episode reference).
        if (!string.IsNullOrWhiteSpace(resource.LinkedEpisode) &&
            !await episodeLookup.ExistsByIdAsync(resource.LinkedEpisode, cancellationToken))
            return NotFound(new { message = "episode-not-found", episodeId = resource.LinkedEpisode });

        try
        {
            var command = UpdateDeviceCommandFromResourceAssembler.ToCommandFromResource(id, resource);
            device.Update(command);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        deviceRepository.Update(device);
        await unitOfWork.CompleteAsync(cancellationToken);

        return Ok(DeviceResourceFromEntityAssembler.ToResourceFromEntity(device));
    }

    /// <summary>
    /// Removes a device from the inventory.
    /// </summary>
    /// <param name="id">Identifier of the device.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>The removed device, or 404 when it does not exist.</returns>
    [ProducesResponseType(typeof(DeviceResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [EndpointSummary("Delete device")]
    [EndpointDescription("Removes a device from the catalog")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<DeviceResource>> DeleteDevice(int id, CancellationToken cancellationToken)
    {
        var device = await deviceRepository.FindByIdAsync(id, cancellationToken);
        if (device is null) return NotFound();

        deviceRepository.Remove(device);
        await unitOfWork.CompleteAsync(cancellationToken);

        return Ok(DeviceResourceFromEntityAssembler.ToResourceFromEntity(device));
    }
}