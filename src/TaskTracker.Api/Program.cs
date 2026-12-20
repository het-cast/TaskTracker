using System.Text.Json.Serialization;
using TaskTracker.Api.ExceptionHandling;
using TaskTracker.Application;
using TaskTracker.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Enums as "InProgress" instead of 1, in both responses and request bodies.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());

        // Malformed JSON → generic "The input was not valid." instead of the raw
        // System.Text.Json message, which exposes internal type names
        // (TaskTracker.Domain.Enums.TaskItemStatus). The error key ("$.status") still
        // tells the client which field is wrong.
        options.AllowInputFormatterExceptionMessages = false;
    });
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(); // standard RFC 9457 error format
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

WebApplication app = builder.Build();

app.UseExceptionHandler(); // FIRST: it can only catch exceptions from middleware registered after it

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
