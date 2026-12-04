using System.ComponentModel.DataAnnotations;

namespace mini_project.Models;

public class AppUser
{
    [Key]
    public int UserId
    {
        get; set;
    }

    [Required]
    [StringLength(50)]
    public string Name
    {
        get; set;
    } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(50)]
    public string Email
    {
        get; set;
    } = string.Empty;

    [Required]
    public string PasswordHash
    {
        get; set;
    } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Role
    {
        get; set;
    } = "Customer";

    public DateTime CreatedAt 
    { 
        get; set; 
    } = DateTime.Now;

}