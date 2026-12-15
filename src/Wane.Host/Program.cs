using Wane.Api;
using Wane.Application;
using Wane.Host.Seeding;
using Wane.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddApi();

builder.Services.AddHostedService<LoginSeeder>();

var app = builder.Build();

app.UseExceptionHandler();
app.MapControllers();

app.Run();
