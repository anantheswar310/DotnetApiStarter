using System.ComponentModel.DataAnnotations;

namespace AZF.InnerSource.DotnetApiStarter.Core.DTOs.TourCompany
{
    public class CreateTourCompanyDto : BaseUpdateDTO
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        public string? Phone { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? City { get; set; }

        [StringLength(100)]
        public string? Country { get; set; }

        [Url]
        public string? Website { get; set; }

        public bool IsActive { get; set; } = true;

        [Range(0, 5)]
        public int? Rating { get; set; }
    }
}