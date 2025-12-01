using AutoMapper;
using AutomaticBrewingCoffee.Domain.Models;
using Services.Dtos.WorkflowExecution;

namespace AutomaticBrewingCoffee.API.Mappers;

public class WorkflowExecutionMapper : Profile
{
    public WorkflowExecutionMapper()
    {
        CreateMap<WorkflowExecution, WorkflowExecutionDto>()
            .AfterMap((src, dest) =>
            {
                // Parse ResultsJson if not empty
                if (!string.IsNullOrEmpty(src.ResultsJson))
                {
                    try
                    {
                        dest.ResultsJson = System.Text.Json.JsonSerializer.Deserialize<object>(src.ResultsJson);
                    }
                    catch
                    {
                        dest.ResultsJson = null;
                    }
                }
                else
                {
                    dest.ResultsJson = null;
                }
            });

        CreateMap<CreateWorkflowExecutionDto, WorkflowExecution>()
            .ForMember(dest => dest.ExecutionId, opt => opt.MapFrom(src => Guid.NewGuid().ToString()))
            .ForMember(dest => dest.RunId, opt => opt.Ignore()) // Set in service
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => "queued"))
            .ForMember(dest => dest.CreatedDate, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.QueuedDate, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.CallbackSent, opt => opt.MapFrom(src => false))
            .ForMember(dest => dest.EstimatedTimeSeconds, opt => opt.MapFrom(src => 0));
    }
}

