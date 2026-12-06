using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Versioning;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderService.API.BackgroundJobs;
using OrderService.API.Clients;
using OrderService.API.Clients.Interfaces;
using OrderService.API.Clients.Mocks;
using OrderService.API.Data;
using OrderService.API.Repositories.Interfaces;
using CatalogService.Entities;
using CatalogService.Infrastructure.Data;
using CatalogService.Infrastructure.Repositories;
using CatalogService.Infrastructure.Repositories.Interfaces;
using OrderService.API.Services.Interfaces;
using SharedKernel.Infrastructure.UnitOfWorks.Interfaces;
using SharedKernel.Infrastructure.UnitOfWorks.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<SharedKernel.Infrastructure.Data.Interfaces.IDbContext, OrderDbContext>();

builder.Services.AddScoped<IOrderRepository, OrderService.API.Repositories.Implementations.OrderRepository>();
builder.Services.AddScoped(typeof(ISpecificationRepository<>), typeof(SpecificationRepository<>));
builder.Services.AddScoped(typeof(IDynamicRepository<>), typeof(DynamicRepository<>));
//builder.Services.AddHttpClient<IProductClient, MockProductClient>(client =>
//{
//    client.BaseAddress = new Uri("https://localhost:7080/api/v1/catalog/Products/");
//});
builder.Services.AddSingleton<IProductClient, MockProductClient>();

// Stock reduction reuses catalog's StockService, whose repos read the shared IDbContext
// (OrderDbContext — no Stock model). Bind them to a dedicated CatalogDbContext instead.
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CatalogDb")));
builder.Services.AddScoped<IStockRepository>(sp => new StockRepository(sp.GetRequiredService<CatalogDbContext>()));
builder.Services.AddScoped<ISpecificationRepository<Stock>>(sp => new SpecificationRepository<Stock>(sp.GetRequiredService<CatalogDbContext>()));
builder.Services.AddScoped<IDynamicRepository<Stock>>(sp => new DynamicRepository<Stock>(sp.GetRequiredService<CatalogDbContext>()));

builder.Services.AddScoped<IOrderService, OrderService.API.Services.OrderService>();
builder.Services.AddScoped<CatalogService.Application.Services.Interfaces.IStockService, CatalogService.Application.Services.StockService>();

builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());
builder.Services.AddHostedService<OutboxProcessor>();

builder.Services.AddControllers();
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = ApiVersionReader.Combine(
        new QueryStringApiVersionReader("api-version"),
        new HeaderApiVersionReader("X-Version"),
        new MediaTypeApiVersionReader("ver"));
});

builder.Services.AddVersionedApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = false;
});

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();

// Create/upgrade the OrderDb schema (Migrate also creates the database if missing)
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.MigrateAsync();
}

app.MapControllers();
app.Run();