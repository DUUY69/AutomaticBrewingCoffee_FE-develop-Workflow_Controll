using AutoMapper;
using AutomaticBrewingCoffee.Domain.Models;
using Newtonsoft.Json;
using Services.Dtos.Step;
using Services.Utils;
using System.Collections.Generic;

namespace AutomaticBrewingCoffee.API.Mappers;

public class StepMapper : Profile
{
    public StepMapper()
    {
        CreateMap<StepNestedDto, Step>()
            .ForMember(dest => dest.StepId, opt => opt.MapFrom(src => Guid.NewGuid().ToString()))
            .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.System, opt => opt.MapFrom(src => string.IsNullOrEmpty(src.System) ? "arm" : src.System))
            .ForMember(dest => dest.Timeout, opt => opt.MapFrom(src => src.Timeout > 0 ? src.Timeout : 20))
            .AfterMap((src, dest) =>
            {
                // Ưu tiên dùng RequestJson nếu có (từ Frontend)
                if (!string.IsNullOrWhiteSpace(src.RequestJson))
                {
                    dest.RequestJson = src.RequestJson;
                }
                // Nếu không có RequestJson, serialize từ Request object
                else if (src.Request != null && src.Request.Count > 0)
                {
                    dest.RequestJson = JsonConvert.SerializeObject(src.Request);
                }
                else
                {
                    dest.RequestJson = null;
                }
            })
            .ForMember(dest => dest.Conditions, opt => opt.MapFrom(src =>
                src.Conditions == null
                    ? null
                    : JsonConvert.SerializeObject(
                        src.Conditions.Select(c => new StepConditionRawDto
                        {
                            Name = c.Name,
                            Description = c.Description,
                            Expression = ExpressionHelper.ToExpressionString(c.Expression)
                        })
                    )
            ))
            .ReverseMap()
            .ForMember(dest => dest.System, opt => opt.MapFrom(src => string.IsNullOrEmpty(src.System) ? "arm" : src.System))
            .ForMember(dest => dest.Timeout, opt => opt.MapFrom(src => src.Timeout > 0 ? src.Timeout : 20))
            .ForMember(dest => dest.Request, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.RequestJson)
                    ? null
                    : JsonConvert.DeserializeObject<Dictionary<string, object>>(src.RequestJson)
            ))
            .ForMember(dest => dest.Conditions, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.Conditions)
                    ? null
                    : JsonConvert.DeserializeObject<List<StepConditionRawDto>>(src.Conditions)!.Select(c =>
                        new StepConditionDto
                        {
                            Name = c.Name,
                            Description = c.Description,
                            Expression = ExpressionHelper.ParseExpressionString(c.Expression)
                        }).ToList()
            ));


        CreateMap<StepInsideDto, Step>()
            .ForMember(dest => dest.StepId, opt => opt.MapFrom(src => Guid.NewGuid().ToString()))
            .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.System, opt => opt.MapFrom(src => string.IsNullOrEmpty(src.System) ? "arm" : src.System))
            .ForMember(dest => dest.Timeout, opt => opt.MapFrom(src => src.Timeout > 0 ? src.Timeout : 20))
            .AfterMap((src, dest) =>
            {
                // Ưu tiên dùng RequestJson nếu có (từ Frontend)
                if (!string.IsNullOrWhiteSpace(src.RequestJson))
                {
                    dest.RequestJson = src.RequestJson;
                }
                // Nếu không có RequestJson, serialize từ Request object
                else if (src.Request != null && src.Request.Count > 0)
                {
                    dest.RequestJson = JsonConvert.SerializeObject(src.Request);
                }
                else
                {
                    dest.RequestJson = null;
                }
            })
            .ReverseMap()
            .ForMember(dest => dest.System, opt => opt.MapFrom(src => string.IsNullOrEmpty(src.System) ? "arm" : src.System))
            .ForMember(dest => dest.Timeout, opt => opt.MapFrom(src => src.Timeout > 0 ? src.Timeout : 20))
            .ForMember(dest => dest.Request, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.RequestJson)
                    ? null
                    : JsonConvert.DeserializeObject<Dictionary<string, object>>(src.RequestJson)
            ))
            .ForMember(dest => dest.Conditions, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.Conditions)
                    ? null
                    : JsonConvert.DeserializeObject<List<StepConditionRawDto>>(src.Conditions)!.Select(c =>
                        new StepConditionDto
                        {
                            Name = c.Name,
                            Description = c.Description,
                            Expression = ExpressionHelper.ParseExpressionString(c.Expression)
                        }).ToList()
            ));

        CreateMap<CreateStepDto, Step>()
            .ForMember(dest => dest.StepId, opt => opt.MapFrom(src => Guid.NewGuid().ToString()))
            .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => DateTime.UtcNow))
            .AfterMap((src, dest, context) =>
            {
                // if (context.Items.TryGetValue("Sequence", out var value) &&
                //     int.TryParse(value?.ToString(), out var sequence))
                // {
                //     dest.Sequence = sequence;
                // }
            })
            .ReverseMap();

        CreateMap<Step, Step>()
            .ForMember(dest => dest.StepId, opt => opt.MapFrom(src => Guid.NewGuid().ToString()))
            .ReverseMap()
            .ForMember(dest => dest.StepId, opt => opt.MapFrom(src => Guid.NewGuid().ToString()))
            .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore());
    }
}