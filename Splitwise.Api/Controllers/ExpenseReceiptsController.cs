using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Splitwise.Api.Extensions;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Interfaces;

namespace Splitwise.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/expenses/{id:int}")]
public class ExpenseReceiptsController(IExpenseService expenses, IReceiptService receipts) : ControllerBase
{
    private const long RequestLimitBytes = 6 * 1024 * 1024; // 5 МБ файл + запас під multipart

    [HttpGet]
    public async Task<ActionResult<ExpenseDto>> GetExpense(int id) =>
        Ok(await expenses.GetByIdAsync(User.GetUserId(), id));

    [HttpPut("receipt")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(RequestLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = RequestLimitBytes)]
    public async Task<ActionResult<ReceiptDto>> Upload(int id, [FromForm] IFormFile? file, CancellationToken ct)
    {
        if (file is null)
            return Ok(await receipts.UploadAsync(User.GetUserId(), id, null, ct));

        await using var stream = file.OpenReadStream();
        var upload = new ReceiptUpload(stream, file.Length, file.FileName);
        return Ok(await receipts.UploadAsync(User.GetUserId(), id, upload, ct));
    }

    [HttpGet("receipt")]
    public async Task<ActionResult<ReceiptDto>> Upload(int id, IFormFile? file, CancellationToken ct) =>
        Ok(await receipts.GetAsync(User.GetUserId(), id, ct));

    [HttpDelete("receipt")]
    public async Task<IActionResult> DeleteReceipt(int id, CancellationToken ct)
    {
        await receipts.DeleteAsync(User.GetUserId(), id, ct);
        return NoContent();
    }
}
