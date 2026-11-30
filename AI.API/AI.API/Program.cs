
using AI.API.Configuration;
using AI.API.Services;
using AI.API.Services.Interfaces;

namespace AI.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.Configure<OllamaOptions>(
                builder.Configuration.GetSection(OllamaOptions.SectionName));

            builder.Services.Configure<McpOptions>(
    builder.Configuration.GetSection(McpOptions.SectionName));


            // Ollama HTTP client for AssistantService
            builder.Services.AddHttpClient("Ollama", (serviceProvider, client) =>
            {
                var options = serviceProvider
                    .GetRequiredService<
                        Microsoft.Extensions.Options.IOptions<OllamaOptions>>()
                    .Value;

                client.BaseAddress = new Uri(options.BaseUrl);
                client.Timeout = TimeSpan.FromMinutes(5);
            });

            // Assistant orchestration
            builder.Services.AddScoped<IAssistantService, AssistantService>();

            builder.Services.AddSingleton<IMcpService, McpService>();

            builder.Services.AddHttpClient<IOllamaService, OllamaService>(
                (serviceProvider, client) =>
                {
                    var options = serviceProvider
                        .GetRequiredService<
                            Microsoft.Extensions.Options.IOptions<OllamaOptions>>()
                        .Value;

                    client.BaseAddress = new Uri(options.BaseUrl);
                    client.Timeout = TimeSpan.FromMinutes(5);
                });

            builder.Services.AddControllers();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("ReactApp", policy =>
                {
                    policy
                        .WithOrigins("http://localhost:5173")
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.UseCors("ReactApp");

            app.MapControllers();

            app.Run();
        }
    }
}
