using Microsoft.AspNetCore.Mvc;
using OuterloopLabApi.Exceptions;
using OuterloopLabApi.Models;
using OuterloopLabApi.Services;

namespace OuterloopLabApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ConversionsController : ControllerBase
{
    private readonly IConversionService _conversionService;

    public ConversionsController(IConversionService conversionService)
    {
        _conversionService = conversionService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ConversionAuditRecord), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ConversionAuditRecord>> ConvertAsync(
        [FromBody] ConvertCurrencyRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var conversion = await _conversionService.ConvertAsync(request, cancellationToken);
            return Ok(conversion);
        }
        catch (RateProviderException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Currency rate provider unavailable",
                Detail = exception.UserMessage,
                Extensions =
                {
                    ["code"] = exception.ErrorCode,
                },
            });
        }
    }

    [HttpGet("{auditId}")]
    [ProducesResponseType(typeof(ConversionAuditRecord), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversionAuditRecord>> GetByIdAsync(string auditId, CancellationToken cancellationToken)
    {
        var conversion = await _conversionService.GetByIdAsync(auditId, cancellationToken);
        return conversion is null ? NotFound() : Ok(conversion);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<ConversionAuditRecord>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ConversionAuditRecord>>> GetRecentAsync(
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var safeLimit = Math.Clamp(limit, 1, 100);
        var conversions = await _conversionService.GetRecentAsync(safeLimit, cancellationToken);
        return Ok(conversions);
    }
}
