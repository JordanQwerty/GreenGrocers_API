using GreenGrocersApp.WebApi.Data;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<GroceryDbContext>(o => o
    .UseSqlServer(builder.Configuration.GetConnectionString("GroceryDb"))
    .UseSeeding((ctx, _) => DbSeeder.Seed((GroceryDbContext)ctx))
    .UseAsyncSeeding((ctx, _, _) =>
    {
        DbSeeder.Seed((GroceryDbContext)ctx); // one-off startup task, so the sync version is fine here
        return Task.CompletedTask;
    }));

var app = builder.Build();

// Apply migrations on startup; EF then runs the seeding delegates registered above
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GroceryDbContext>();
    await db.Database.MigrateAsync();
}

// Configure the HTTP request pipeline. Using scalar for local dev testing endpoints 
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();