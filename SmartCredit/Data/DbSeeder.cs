using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartCredit.Models;

namespace SmartCredit.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAllAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Seed Roles
            string[] roles = { "Client", "Analyst", "Admin", "Developer" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Seed Default Users
            var client = await CreateUserIfNotExists(userManager, "Youssef Bennani", "client@smartcredit.ma", "Client@123", "Client");
            var analyst = await CreateUserIfNotExists(userManager, "Salma Idrissi", "analyst@smartcredit.ma", "Analyst@123", "Analyst");
            var admin = await CreateUserIfNotExists(userManager, "Karim Tazi", "admin@smartcredit.ma", "Admin@123", "Admin");
            var dev = await CreateUserIfNotExists(userManager, "Dev Auditeur", "dev@smartcredit.ma", "Dev@12345", "Developer");

            // 3. Seed Sample Loan Applications (only if table is empty)
            if (!await context.LoanApplications.AnyAsync() && client != null)
            {
                context.LoanApplications.AddRange(
                    new LoanApplication
                    {
                        ClientId = client.Id,
                        Amount = 25000m,
                        MonthlyIncome = 12000m,
                        MonthlyDebt = 1500m,
                        DebtRatio = 21.18m,
                        Status = "Approved",
                        CreatedAt = DateTime.UtcNow.AddDays(-5)
                    },
                    new LoanApplication
                    {
                        ClientId = client.Id,
                        Amount = 60000m,
                        MonthlyIncome = 10000m,
                        MonthlyDebt = 1500m,
                        DebtRatio = 40.00m,
                        Status = "ManualReview",
                        CreatedAt = DateTime.UtcNow.AddDays(-2)
                    },
                    new LoanApplication
                    {
                        ClientId = client.Id,
                        Amount = 120000m,
                        MonthlyIncome = 8000m,
                        MonthlyDebt = 2500m,
                        DebtRatio = 68.75m,
                        Status = "Rejected",
                        CreatedAt = DateTime.UtcNow.AddDays(-1)
                    }
                );
                await context.SaveChangesAsync();
            }

            // 4. Seed Initial Audit Logs (only if table is empty)
            if (!await context.AuditLogs.AnyAsync() && client != null && analyst != null && admin != null && dev != null)
            {
                context.AuditLogs.AddRange(
                    new AuditLog
                    {
                        UserId = client.Id,
                        Action = "Loan #1 submitted (25,000 MAD) - DTI: 21.18% -> Auto-Approved",
                        Timestamp = DateTime.UtcNow.AddDays(-5),
                        IpAddress = "192.168.1.10"
                    },
                    new AuditLog
                    {
                        UserId = analyst.Id,
                        Action = "Viewed pending ManualReview queue",
                        Timestamp = DateTime.UtcNow.AddDays(-2),
                        IpAddress = "192.168.1.15"
                    },
                    new AuditLog
                    {
                        UserId = admin.Id,
                        Action = "System risk rules verified (35% / 45% DTI thresholds)",
                        Timestamp = DateTime.UtcNow.AddDays(-1),
                        IpAddress = "192.168.1.20"
                    },
                    new AuditLog
                    {
                        UserId = dev.Id,
                        Action = "Initial database seed completed",
                        Timestamp = DateTime.UtcNow,
                        IpAddress = "127.0.0.1"
                    }
                );
                await context.SaveChangesAsync();
            }
        }

        private static async Task<ApplicationUser?> CreateUserIfNotExists(
            UserManager<ApplicationUser> userManager,
            string fullName,
            string email,
            string password,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    Role = role,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to create user {email}: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }
    }
}