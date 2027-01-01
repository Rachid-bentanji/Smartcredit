using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SmartCredit.Data;
using SmartCredit.Models;
using System.Text;

// 1. MUST BE THE FIRST LINE
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddProblemDetails();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SmartCreditDb")));

// Register Business Services (Uncomment once Services/CreditScoringService.cs is created)
builder.Services.AddScoped<SmartCredit.Services.ICreditScoringService, SmartCredit.Services.CreditScoringService>();

// 2. Add Identity Services
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// 3. Add JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key is missing from appsettings.json");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

// 4. Add Swagger / OpenAPI with JWT Bearer Support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Smart Credit Scoring & Loan Management API",
        Version = "v1",
        Description = "Fintech API for automated Debt-to-Income (DTI) credit scoring, role-based review, and immutable compliance auditing."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste your JWT token here (without typing 'Bearer')."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    
    });
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseCors("AllowFrontend");

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SmartCredit API v1");
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// 5. Authentication MUST be before Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 6. Apply Pending Migrations & Seed Database Automatically
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    await dbContext.Database.ExecuteSqlRawAsync("""
        IF OBJECT_ID(N'[dbo].[__EFMigrationsHistory]', N'U') IS NOT NULL
           AND OBJECT_ID(N'[dbo].[ApplicationUser]', N'U') IS NOT NULL
           AND OBJECT_ID(N'[dbo].[AuditLog]', N'U') IS NOT NULL
           AND OBJECT_ID(N'[dbo].[LoanApplication]', N'U') IS NOT NULL
           AND OBJECT_ID(N'[dbo].[AspNetRoles]', N'U') IS NOT NULL
           AND NOT EXISTS
           (
               SELECT 1
               FROM [dbo].[__EFMigrationsHistory]
               WHERE [MigrationId] = N'20261107114044_AddIdentitySecurity'
           )
        BEGIN
            INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
            VALUES (N'20261107114044_AddIdentitySecurity', N'10.0.14');
        END
        """);

    await dbContext.Database.MigrateAsync();
    await DbSeeder.SeedAllAsync(scope.ServiceProvider);
}

// 7. MUST BE THE LAST LINE
app.Run();