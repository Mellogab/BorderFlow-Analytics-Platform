using Hangfire;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Configure CORS - Allow all origins for development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Configure JSON serializer to handle reference cycles
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Ignore circular references
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        // Optional: format JSON for better readability in development
        options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddOpenApi();
builder.Services.AddFrontexCore();
builder.Services.AddFrontexInfrastructureServices(builder.Configuration);

// Configure Swagger with proper JSON support
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Frontex BorderFlow Analytics API",
        Version = "v1",
        Description = "API for Border Flow and Risk Analytics"
    });
});

builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Frontex API v1");
        options.RoutePrefix = "swagger"; // Access via /swagger
    });
    app.MapOpenApi();
}

// Enable CORS - Must be after UseRouting and before UseAuthorization
app.UseCors("AllowAll");

app.UseHangfireDashboard();
app.Services.ConfigureHangfireJobs(builder.Configuration);
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
