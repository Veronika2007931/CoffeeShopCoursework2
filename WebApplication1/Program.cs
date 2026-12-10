using CoffeeShopApi.Configuration;
using CoffeeShopApi.Data;
using CoffeeShopApi.Repositories;
using CoffeeShopApi.Validators;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// 1. Прив'язка секції конфігурації CoffeeShopSettings з appsettings.json
builder.Services.Configure<CoffeeShopSettings>(
    builder.Configuration.GetSection(CoffeeShopSettings.SectionName));

// 2. Реєстрація кешування в пам'яті
builder.Services.AddMemoryCache();

// 3. Підключення бази даних SQLite через EF Core
builder.Services.AddDbContext<CoffeeShopDbContext>(options =>
    options.UseSqlite("Data Source=coffeeshop.db"));

// 4. Реєстрація репозиторіїв у IoC-контейнері
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IMenuItemRepository, MenuItemRepository>();

// 5. Додавання контролерів та FluentValidation
builder.Services.AddControllers();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreateUpdateCategoryValidator>();

// 6. Налаштування Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CoffeeShopDbContext>();
    dbContext.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Підключення клієнтської частини із сусідньої папки frontend
var frontendPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "frontend"));
var fileProvider = new PhysicalFileProvider(frontendPath);

app.UseDefaultFiles(new DefaultFilesOptions
{
    FileProvider = fileProvider
});

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = fileProvider
});

app.UseAuthorization();
app.MapControllers();

app.Run();