using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Annotations;
using Stripe;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

//Conxión a SQL Server
builder.Services.AddDbContext<AppDbContext>(Options =>
    Options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    //CSRF Global
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
})

.AddViewOptions(options =>
{
    options.HtmlHelperOptions.ClientValidationEnabled = true;
})

.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy =
        System.Text.Json.JsonNamingPolicy.CamelCase;
});

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})

.AddCookie(options =>
{
    options.LoginPath = "/Usuario/Login";
    options.AccessDeniedPath = "/Usuario/Login";

    options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    options.SlidingExpiration = true;

    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
})

.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = true;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes("MI_CLAVE_SUPER_SECRETA_DE_32_CARACTERES_123456"))
    };

    options.Events = new JwtBearerEvents
    {
        OnChallenge = context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";

            return context.Response.WriteAsync("{\"error\": \"No autorizado\"}");
        },

        OnTokenValidated = async context =>
        {
            var db = context.HttpContext.RequestServices
                .GetRequiredService<AppDbContext>();

            var jti = context.Principal
                .FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

            var existe = db.SesionesUsuarios
                .Any(s => s.Jti == jti && s.Activa);

            if (!existe)
            {
                context.Fail("Token inválido o revocado");
            }
        }
    };
});

builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;

    options.Cookie.Name = ".Concesionario.Session";
});

builder.Services.AddScoped<EmailService>();

builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("loginPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: key => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.OnRejected = async (context, token) =>
    {
        var http = context.HttpContext;

        if (http.Request.Path.StartsWithSegments("/api"))
        {
            http.Response.StatusCode = 429;
            await http.Response.WriteAsync("Demasiados intentos. Intenta más tarde.");
        }
        else
        {
            http.Response.Redirect("/Home/Error429");
        }
    };
});
/*
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5283, listenOptions =>
    {
        listenOptions.UseHttps();
    });

    options.ListenLocalhost(5284);
});*/

//Stripe
StripeConfiguration.ApiKey = builder.Configuration["Stripe:Secretkey"];

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "API Concesionario de Vehículos",
        Version = "v1",
        Description = "API pública para consultar el catálogo de vehículos disponibles en el concesionario.",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Abraham Eliseo Ramírez Molina",
            Email = "abesin2345@gmail.com"
        }
    });

    // Definir el esquema de seguridad API Key
    c.AddSecurityDefinition("ApiKey", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Name = "X-API-Key",
        Description = "Ingresa tu API Key en el campo de abajo"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                }
            },
            new string[] {}
        }
    });

    c.EnableAnnotations();
});

var app = builder.Build();

// Swagger UI
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "API Concesionario v1");
    c.RoutePrefix = "api/docs";
});

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    DbInitializer.SeedSuperAdmin(db);
}

// Configure the HTTP request pipeline.
//Configurar las pantallas en base a las excepciones
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error500");
    app.UseStatusCodePagesWithReExecute("/Home/Error404");
}
else
{
    app.UseDeveloperExceptionPage();
}
// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.

//app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseMiddleware<Concesionario.Middleware.ApiKeyMiddleware>();
app.UseHttpsRedirection();

app.UseSession();
app.UseRateLimiter();

app.Use(async (context, next) =>
{
    await next();

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var auditoria = new Auditoria
        {
            Usuario = context.User.Identity?.IsAuthenticated == true
                ? context.User.Identity.Name
                : "Anonimo",

            IP = context.Connection.RemoteIpAddress?.ToString(),
            Fecha = DateTime.Now,
            Ruta = context.Request.Path,
            Metodo = context.Request.Method,
            Resultado = context.Response.StatusCode.ToString()
        };

        db.Auditorias.Add(auditoria);
        await db.SaveChangesAsync();
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllers();

app.Run();
