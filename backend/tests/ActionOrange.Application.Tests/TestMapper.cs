using ActionOrange.Application.Mapping;
using AutoMapper;
using Microsoft.Extensions.DependencyInjection;

namespace ActionOrange.Application.Tests;

public static class TestMapper
{
    public static IMapper Create()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg => cfg.AddProfile<MappingProfile>());
        return services.BuildServiceProvider().GetRequiredService<IMapper>();
    }
}
