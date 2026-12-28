using Scalar.AspNetCore;
using Today.API.Autenticacion;
using Today.API.Errores;
using Today.Application;
using Today.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Un campo ausente lo rechaza el dominio con un mensaje en español, no la validación automática en inglés.
builder.Services.AddControllers(opciones =>
{
    opciones.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExcepcionesHandler>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddAutenticacionJwt(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{    
    app.MapOpenApi(); 
    app.MapScalarApiReference(); // Expone la UI en /scalar/v1
}

app.MapControllers();

app.Run();

public partial class Program;
