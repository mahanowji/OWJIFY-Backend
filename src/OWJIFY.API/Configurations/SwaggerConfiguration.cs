using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace OWJIFY.API.Configurations;

public static class SwaggerConfiguration
{
    public static IServiceCollection AddSwaggerConfiguration(
        this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            // Auth Definition
            c.SwaggerDoc("auth", new OpenApiInfo
            {
                Title = "OWJIFY - Authentication",
                Version = "v1",
                Description = "Authentication and Authorization APIs."
            });

            // Default API Definition
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "OWJIFY Marketplace API",
                Version = "v1",
                Description = "Enterprise Professional Services Marketplace Backend API built with ASP.NET Core & Clean Architecture.",
                Contact = new OpenApiContact
                {
                    Name = "OWJIFY Architecture Team",
                    Email = "support@owjify.com"
                }
            });

            // Separate Auth endpoints from other APIs
            c.DocInclusionPredicate((documentName, apiDescription) =>
            {
                if (documentName == "auth")
                    return apiDescription.GroupName == "auth";

                return documentName == "v1" &&
                       apiDescription.GroupName != "auth";
            });

            // JWT Bearer Security
            var securityScheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Enter JWT Bearer token like: Bearer {token}",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            };

            c.AddSecurityDefinition("Bearer", securityScheme);

            c.AddSecurityRequirement(document =>
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)]
                        = new List<string>()
                });
        });

        return services;
    }

    public static IApplicationBuilder UseSwaggerConfiguration(
        this IApplicationBuilder app)
    {
        app.UseSwagger();

        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/auth/swagger.json", "Authentication");
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "OWJIFY Marketplace API");
        });

        return app;
    }
}
