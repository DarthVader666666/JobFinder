using Mapster;

using MapsterMapper;

using JobFinders.Domain.Entities;
using JobFinders.Domain.Models;
using JobFinders.Application.Models;
using JobFinders.Api.Models;

namespace JobFinders.Api.Configuration
{
    public static class MapsterConfiguration
    {
        public static void ConfigureMapster(this IServiceCollection services)
        {
            var config = new TypeAdapterConfig();

            config.NewConfig<JobsRequest, JobsQuery>();
            config.NewConfig<User, UserResponse>();
            config.NewConfig<AutoSearchSettingRequest, AutoSearchSetting>();
            config.NewConfig<AutoSearchSetting, AutoSearchSettingResponse>();

            services.AddSingleton(config);
            services.AddScoped<IMapper, Mapper>();
        }
    }
}