using AutoMapper;
using AZF.InnerSource.DotnetApiStarter.Core.DTOs.TourCompany;
using AZF.InnerSource.DotnetApiStarter.Core.Entities;

namespace AZF.InnerSource.DotnetApiStarter.Core.Mappings
{
    public class TourCompanyMappingProfile : Profile
    {
        public TourCompanyMappingProfile()
        {
            // Entity to Response DTO
            CreateMap<TourCompany, TourCompanyResponseDto>();

            // Create DTO to Entity
            CreateMap<CreateTourCompanyDto, TourCompany>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore());

            // Update DTO to Entity
            CreateMap<UpdateTourCompanyDto, TourCompany>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore());

            // For partial updates - you might want to map only non-null properties
            CreateMap<UpdateTourCompanyDto, TourCompany>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));
        }
    }
}