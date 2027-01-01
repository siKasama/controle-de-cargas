using System.Text.Json.Serialization;
using Cargas.Api.Dados;
using Cargas.Api.Encomendas;
using Cargas.Api.Infra;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<CargasDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Cargas"), sql => sql.EnableRetryOnFailure()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Relogio>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorDeErros>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapHealthChecks("/saude");
app.MapEncomendas();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/docs");

    // Só em desenvolvimento. Em produção, a migração é um passo separado do deploy.
    await using var escopo = app.Services.CreateAsyncScope();
    var db = escopo.ServiceProvider.GetRequiredService<CargasDbContext>();
    await db.Database.MigrateAsync();
    await DadosDeExemplo.CriarAsync(db, escopo.ServiceProvider.GetRequiredService<Relogio>());
}

app.Run();

public partial class Program;
