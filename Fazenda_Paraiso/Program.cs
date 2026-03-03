using Fazenda_Paraiso.Data;
using Fazenda_Paraiso.Hubs;
using Fazenda_Paraiso.Models;
using Fazenda_Paraiso.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

// Registra o RedisService

var builder = WebApplication.CreateBuilder(args);

// Recupera as configurações do Redis
var redisHost = builder.Configuration["Redis:Host"];
var redisPort = builder.Configuration["Redis:Port"];
var redisPassword = builder.Configuration["Redis:Password"];

var configurationOptions = new ConfigurationOptions
{
    EndPoints = { $"{redisHost}:{redisPort}" },
    Password = string.IsNullOrEmpty(redisPassword) ? null : redisPassword,
    AbortOnConnectFail = false
};

// Registra o IConnectionMultiplexer como singleton
builder.Services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(configurationOptions));

// Configura o DbContext com a connection string "DefaultConnection" do appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configura o Identity
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<AppDbContext>();


// Adiciona suporte a controllers com views
builder.Services.AddControllersWithViews();

builder.Services.AddScoped<ReservaService>();

// Adiciona suporte a Razor Pages (necessário para Identity UI)
builder.Services.AddRazorPages();

// Configura as credenciais do n8n a partir do appsettings.json
builder.Services.Configure<N8NSettings>(builder.Configuration.GetSection("ApiSettings:N8N"));

builder.Services.AddSignalR();

builder.Services.AddHttpClient("WAHA", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["WAHA:BaseUrl"]);
    client.DefaultRequestHeaders.Add("X-Api-Key", builder.Configuration["WAHA:ApiSettings:ApiKey"]);
    client.Timeout = TimeSpan.FromMinutes(3);
});


builder.Services.AddSingleton<RedisService>();
builder.Services.AddScoped<AtribuimentoService>();

builder.Services.AddHttpClient<WahaService>();

builder.Services.AddHttpClient("n8n", client =>
{
    var n8nSettings = builder.Configuration.GetSection("ApiSettings:N8N").Get<N8NSettings>();
    client.BaseAddress = new Uri(n8nSettings.BaseUrl);
    client.DefaultRequestHeaders.Add("X-N8N-API-KEY", n8nSettings.ApiKey);
});
builder.Services.AddScoped<ChatNotificationService>();

builder.Services.ConfigureApplicationCookie(options =>
{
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
});

var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedAsync(scope.ServiceProvider);
}


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Redireciona HTTP para HTTPS
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Ativa autenticação e autorização
app.UseAuthentication();
app.UseAuthorization();

// 1️⃣ Mapeia APIs (ApiController)
app.MapControllers();  // <--- ESSENCIAL para [ApiController]

// Define a rota padrão para o controller Reserva, action Index
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Reserva}/{action=Index}/{id?}");

// Mapeia as Razor Pages do Identity
app.MapRazorPages();

app.MapHub<AtendimentoHub>("/atendimentoHub");

app.Run();
