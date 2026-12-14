using Wane.Application;
using Wane.Application.User;
using Wane.Infrastructure;
using Wane.Infrastructure.Persistence.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

var app = builder.Build();

app.Run();
