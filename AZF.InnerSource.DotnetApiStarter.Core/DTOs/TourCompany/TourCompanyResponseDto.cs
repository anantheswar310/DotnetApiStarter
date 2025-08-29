using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AZF.InnerSource.DotnetApiStarter.Core.DTOs.TourCompany
{
    public class TourCompanyResponseDto : BaseResponseDTO
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Country { get; set; }
        public string? Website { get; set; }
        public bool IsActive { get; set; }
        public int? Rating { get; set; }
    }
}