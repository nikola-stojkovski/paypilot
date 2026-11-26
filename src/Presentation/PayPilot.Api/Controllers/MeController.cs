using Microsoft.AspNetCore.Mvc;
using PayPilot.Application.Payroll;

namespace PayPilot.Api.Controllers;

[ApiController]
[Route("me")]
public class MeController : ControllerBase
{
    private readonly IPayrollService _payroll;

    public MeController(IPayrollService payroll)
    {
        _payroll = payroll;
    }

    [HttpGet("profile")]
    public Task<EmployeeProfile> GetProfile(CancellationToken ct) => _payroll.GetMyProfileAsync(ct);

    [HttpGet("payslips/{year:int}/{month:int}")]
    public async Task<IResult> GetPayslip(int year, int month, CancellationToken ct)
    {
        var lookup = await _payroll.GetMyPayslipAsync(year, month, ct);

        if (!lookup.Found)
        {
            return TypedResults.NotFound(lookup.Message);
        }

        return TypedResults.Ok(lookup.Payslip);
    }
}