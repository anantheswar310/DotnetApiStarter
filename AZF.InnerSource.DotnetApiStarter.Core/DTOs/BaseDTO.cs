namespace AZF.InnerSource.DotnetApiStarter.Core.DTOs
{
    public class BaseDTO
    {

    }

    // If you have common response properties, you can create a base response DTO
    public abstract class BaseResponseDTO : BaseDTO
    {
        public Guid Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
    }

    // If you have common create/update properties
    public abstract class BaseCreateDTO : BaseDTO
    {
        // Common validation attributes or properties for creation
    }

    public abstract class BaseUpdateDTO : BaseDTO
    {
        // Common validation attributes or properties for updates
    }
}