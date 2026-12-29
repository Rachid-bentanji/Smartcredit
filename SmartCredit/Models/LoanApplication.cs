using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartCredit.Models;

[Table("LoanApplication")]
public partial class LoanApplication
{
    [Key]
    public int LoanId { get; set; }

    [StringLength(450)]
    public string ClientId { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal Amount { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal MonthlyIncome { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal MonthlyDebt { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal DebtRatio { get; set; }

    [StringLength(50)]
    public string Status { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("ClientId")]
    [InverseProperty("LoanApplications")]
    public virtual ApplicationUser Client { get; set; } = null!;
}
