using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SmartCredit.Models;

[Table("AuditLog")]
public partial class AuditLog
{
    [Key]
    public int AuditId { get; set; }

    [StringLength(450)]
    public string UserId { get; set; } = null!;

    [StringLength(255)]
    public string Action { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime? Timestamp { get; set; }

    [StringLength(50)]
    public string? IpAddress { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("AuditLogs")]
    public virtual ApplicationUser User { get; set; } = null!;
}
