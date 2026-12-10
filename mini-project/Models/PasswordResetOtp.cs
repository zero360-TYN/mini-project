
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace mini_project.Models;

public class PasswordResetOtp
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int UserId { get; set; }

    [Required]
    public string OtpHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime ExpiresAt { get; set; }

    public int FailedAttempts { get; set; } = 0;

    public bool IsUsed { get; set; } = false;

    [ForeignKey(nameof(UserId))]
    public AppUser? User { get; set; }
}
