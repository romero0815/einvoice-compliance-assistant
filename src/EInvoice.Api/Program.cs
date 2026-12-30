using System.Text.Json.Serialization;
using EInvoice.Validation;
using EInvoice.Validation.Rules;

const long MaxDocumentBytes = 1024 * 1024;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxDocumentBytes);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.AddSingleton<IValidationRule, NumberBelowAuthorizedRangeRule>();
builder.Services.AddSingleton<IValidationRule, CreditNotePrefixRule>();
builder.Services.AddSingleton<IValidationRule, CufeRule>();
builder.Services.AddSingleton<DocumentValidator>();
builder.Services.AddSingleton(new ValidationContext(
    builder.Configuration.GetSection("TechnicalKeys").Get<Dictionary<string, string>>() ?? []));

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Keeps 413 for oversized documents instead of turning it into a 500.
    StatusCodeSelector = ex => ex is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();
app.MapHealthChecks("/health");

app.MapPost("/api/v1/validations", async (HttpRequest request, DocumentValidator validator, ValidationContext context, CancellationToken ct) =>
{
    using var buffer = new MemoryStream();
    await request.Body.CopyToAsync(buffer, ct);
    buffer.Position = 0;

    try
    {
        return Results.Ok(validator.Validate(ElectronicDocument.Parse(buffer), context));
    }
    catch (InvalidDocumentException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest, title: "Invalid document");
    }
}).Accepts<string>("application/xml");

app.Run();
