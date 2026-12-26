using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AutoTrackMinimalApi.Domain.DTOs.Enuns;

namespace AutoTrackMinimalApi.Domain.Entity
{
    public class Administrator
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        // Somente o hash da senha (PasswordHasher), nunca a senha em texto puro.
        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public Profile Profile { get; set; }
    }
}
