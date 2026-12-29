using SmartCredit.Data;
using SmartCredit.Models;

namespace SmartCredit.Services
{
    public interface ICreditScoringService
    {
        Task<LoanApplication> EvaluateLoanAsync(LoanApplication loan, int durationMonths, string userId, string ipAddress);
    }

    public class CreditScoringService : ICreditScoringService
    {
        private readonly ApplicationDbContext _context;

        // Configurable business thresholds
        private const decimal MinSalaryThreshold = 3000m;
        private const decimal AutoApproveMaxRatio = 35m;
        private const decimal ManualReviewMaxRatio = 45m;
        private const double AnnualInterestRate = 0.05; // 5% annual rate

        public CreditScoringService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<LoanApplication> EvaluateLoanAsync(LoanApplication loan, int durationMonths, string userId, string ipAddress)
        {
            loan.ClientId = userId;
            loan.CreatedAt = DateTime.UtcNow;

            // Rule 1: Minimum Salary Check
            if (loan.MonthlyIncome < MinSalaryThreshold)
            {
                loan.DebtRatio = 100m;
                loan.Status = "Rejected";
                return await SaveDecisionAsync(loan, userId, ipAddress,
                    $"Auto-Rejected: Monthly income ({loan.MonthlyIncome} MAD) is below minimum threshold ({MinSalaryThreshold} MAD).");
            }

            // Rule 2: Standard Banking Annuity Formula for Monthly Installment
            double monthlyRate = AnnualInterestRate / 12.0;
            double factor = Math.Pow(1 + monthlyRate, durationMonths);
            decimal monthlyInstallment = loan.Amount * (decimal)((monthlyRate * factor) / (factor - 1));

            // Rule 3: Debt-to-Income (DTI) Ratio
            decimal totalObligation = loan.MonthlyDebt + monthlyInstallment;
            loan.DebtRatio = Math.Round((totalObligation / loan.MonthlyIncome) * 100m, 2);

            // Rule 4: 3-Tier Risk Routing
            if (loan.DebtRatio <= AutoApproveMaxRatio)
                loan.Status = "Approved";
            else if (loan.DebtRatio <= ManualReviewMaxRatio)
                loan.Status = "ManualReview";
            else
                loan.Status = "Rejected";

            string auditMessage = $"Loan {loan.Amount} MAD over {durationMonths}m | Installment: {Math.Round(monthlyInstallment, 2)} MAD | DTI: {loan.DebtRatio}% -> {loan.Status}";
            return await SaveDecisionAsync(loan, userId, ipAddress, auditMessage);
        }

        private async Task<LoanApplication> SaveDecisionAsync(LoanApplication loan, string userId, string ipAddress, string actionNote)
        {
            _context.LoanApplications.Add(loan);
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = userId,
                Action = actionNote,
                Timestamp = DateTime.UtcNow,
                IpAddress = ipAddress
            });

            // Single atomic transaction: either BOTH save or NEITHER saves
            await _context.SaveChangesAsync();
            return loan;
        }
    }
}