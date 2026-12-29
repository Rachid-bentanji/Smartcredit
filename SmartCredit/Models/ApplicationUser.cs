using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity; // ADD THIS

namespace SmartCredit.Models;

// INHERIT from IdentityUser
public partial class ApplicationUser : IdentityUser
{
    // DELETE lines 14 through 20 (the Id and Email properties)

    [StringLength(100)]
    public string FullName { get; set; } = null!;

    [StringLength(50)]
    public string Role { get; set; } = null!;

    [InverseProperty("User")]
    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    [InverseProperty("Client")]
    public virtual ICollection<LoanApplication> LoanApplications { get; set; } = new List<LoanApplication>();
}