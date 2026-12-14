using IDoc.Identity.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace IDoc.Identity.Controllers;

[ApiController]
[Route("api/identity")]


[Tags("identity")]
public sealed class ReferenceDataController(IReferenceDataService referenceData) : ControllerBase
{
    [HttpGet("reference-data")]
    [ProducesResponseType<ReferenceDataResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReferenceDataResponse>> Get(CancellationToken cancellationToken)
    {
        return Ok(await referenceData.GetAsync(cancellationToken));
    }
}
