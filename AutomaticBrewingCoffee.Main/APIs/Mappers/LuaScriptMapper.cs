using AutoMapper;
using AutomaticBrewingCoffee.Domain.Models;
using Services.Dtos.LuaScripts;

namespace AutomaticBrewingCoffee.API.Mappers
{
    public class LuaScriptMapper : Profile
    {
        public LuaScriptMapper()
        {
            CreateMap<LuaScript, LuaScriptDto>();
        }
    }
}

