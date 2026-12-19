using Npgsql;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using StudyHub_Project.Server.Authentication;
using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.Middleware;
using StudyHub_Project.Server.Models;
using StudyHub_Project.Server.Services;
using System.Text.Json;
using System.Text.Json.Serialization;

var app = StudyHubApplication.Build(WebApplication.CreateBuilder(args));
app.Run();

public static class StudyHubApplication
{
    public static WebApplication Build(WebApplicationBuilder builder)
    {
        var services = builder.Services;

        services.AddHealthChecks();
        services.AddSignalR();
        services.AddScoped<LiveUpdates>();
        services.AddControllers(options =>
        {
            options.Filters.AddService<LiveUpdates>();
            options.Filters.Add<TransactionFilter>();
        })
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)));

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var message = context.ModelState.Values.SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage).FirstOrDefault();
                if (string.IsNullOrEmpty(message) || message[0] is < 'А' or > 'я')
                    message = "Проверьте обязательные поля и формат данных";
                return new BadRequestObjectResult(new { message });
            };
        });

        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins("http://localhost:5173", "http://localhost:5174", "http://localhost:3000",
                "https://localhost:5173", builder.Configuration["FrontendUrl"] ?? "http://localhost:5173")
            .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

        services.TryAddSingleton(TimeProvider.System);
        Database.ConfigureMapping();
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("ConnectionStrings__StudyHub")
            ?? "Host=localhost;Port=5433;Database=studyhub;Username=postgres");
        connection.Password ??= Environment.GetEnvironmentVariable("POSTGRES_PASSWORD");
        if (string.IsNullOrWhiteSpace(connection.Password))
            throw new InvalidOperationException("Задайте POSTGRES_PASSWORD в переменных окружения.");
        services.AddSingleton(_ => NpgsqlDataSource.Create(connection.ConnectionString));
        services.AddScoped<Database>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<INoteRepository, NoteRepository>();
        services.AddScoped<ICampfireRepository, CampfireRepository>();
        services.AddScoped<IFocusSessionRepository, FocusSessionRepository>();
        services.AddScoped<FriendRepository>();
        services.AddScoped<RoomRepository>();
        services.AddSingleton<RoomNotifications>();

        services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        services.AddScoped<StatisticsService>();
        services.AddScoped<UserValidation>();
        services.AddScoped<AuthService>();
        services.AddScoped<AccountService>();
        services.AddScoped<TaskService>();
        services.AddScoped<NoteService>();
        services.AddScoped<CampfireService>();
        services.AddScoped<FocusService>();
        services.AddScoped<FriendService>();
        services.AddScoped<RoomService>();
        services.AddHostedService<ExpirationWorker>();
        services.AddAuthentication("Bearer")
            .AddScheme<AuthenticationSchemeOptions, BearerAuthenticationHandler>("Bearer", _ => { });
        services.AddAuthorization();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "StudyHub API", Version = "v1" });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http, Scheme = "bearer", Description = "Введите токен без слова Bearer"
            });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                }] = Array.Empty<string>()
            });
        });

        var app = builder.Build();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        app.UseMiddleware<ApiExceptionMiddleware>();
        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthChecks("/health").AllowAnonymous();

        // Проверяем, что PostgreSQL принимает запросы.
        app.MapGet("/api/health", async (NpgsqlDataSource db, CancellationToken ct) =>
        {
            await using var cmd = db.CreateCommand("SELECT 1");
            await cmd.ExecuteScalarAsync(ct);
            return Results.Text("ok");
        });

        app.MapControllers();
        app.MapHub<StudyHubHub>("/api/live");
        return app;
    }
}
