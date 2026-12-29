using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartCredit.Data;
using SmartCredit.Models;
using SmartCredit.Services;

namespace SmartCredit.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LoansController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ICreditScoringService _scoringService;

        public LoansController(ApplicationDbContext context, ICreditScoringService scoringService)
        {
            _context = context;
            _scoringService = scoringService;
        }

        // Validated Input DTOs
        public record LoanApplyRequest(
            [Range(1000, 1000000, ErrorMessage = "Loan amount must be between 1,000 and 1,000,000 MAD.")]
            decimal Amount,

            [Range(6, 120, ErrorMessage = "Duration must be between 6 and 120 months.")]
            int DurationMonths,

            [Range(1, 1000000, ErrorMessage = "Monthly income must be greater than 0.")]
            decimal MonthlyIncome,

            [Range(0, 1000000, ErrorMessage = "Monthly debt cannot be negative.")]
            decimal MonthlyDebt
        );

        public record ReviewDecisionRequest(
            bool IsApproved,
            [MaxLength(250)] string? Comment
        );

        [HttpPost("apply")]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> Apply([FromBody] LoanApplyRequest dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

            var loan = new LoanApplication
            {
                Amount = dto.Amount,
                MonthlyIncome = dto.MonthlyIncome,
                MonthlyDebt = dto.MonthlyDebt
            };

            var evaluated = await _scoringService.EvaluateLoanAsync(loan, dto.DurationMonths, userId, ip);
            return Ok(evaluated);
        }

        [HttpGet("my-loans")]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> GetMyLoans()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var loans = await _context.LoanApplications
                .Where(l => l.ClientId == userId)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();
            return Ok(loans);
        }

        [HttpGet("pending-reviews")]
        [Authorize(Roles = "Analyst,Admin")]
        public async Task<IActionResult> GetPendingReviews()
        {
            var pending = await _context.LoanApplications
                .Where(l => l.Status == "ManualReview")
                .OrderBy(l => l.CreatedAt)
                .ToListAsync();
            return Ok(pending);
        }

        [HttpPut("{id}/review")]
        [Authorize(Roles = "Analyst,Admin")]
        public async Task<IActionResult> ReviewLoan(int id, [FromBody] ReviewDecisionRequest dto)
        {
            var loan = await _context.LoanApplications.FindAsync(id);
            if (loan == null)
                return NotFound(new { Message = $"Loan #{id} not found." });

            // Guard: Only loans in ManualReview can be reviewed
            if (loan.Status != "ManualReview")
                return BadRequest(new { Message = $"Cannot review Loan #{id} because its status is already '{loan.Status}'." });

            loan.Status = dto.IsApproved ? "Approved" : "Rejected";
            var reviewerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            _context.AuditLogs.Add(new AuditLog
            {
                UserId = reviewerId,
                Action = $"Manual review on Loan #{id} -> {loan.Status} (Note: {dto.Comment ?? "None"})",
                Timestamp = DateTime.UtcNow,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1"
            });

            await _context.SaveChangesAsync();
            return Ok(loan);
        }
    }
}