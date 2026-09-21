using Microsoft.AspNetCore.Authentication.Cookies;
using OnGaki_Server.Context;
using OnGaki_Server.Infrastructure.Persistence;
using OnGaki_Server.Infrastructure.Security;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;
using OnGaki_Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<JwtService>();

builder.Services.AddDbContext<OnGakiDbContext>();

builder.Services.AddScoped<ICurrentArtist, CurrentArtist>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddArtistAuthorization();

builder.Services.AddHttpContextAccessor();

//controller services
builder.Services.AddScoped<IAlbumService, AlbumService>();

builder.Services.Configure<AuthSettings>(
    builder.Configuration.GetSection("AuthSettings"));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });


//builder.Services.AddAuth(builder.Configuration);
    

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapStaticAssets();

app.MapAreaControllerRoute(
    name: "for_artists",
    areaName: "For_artists",
    pattern: "for-artists/{controller=ArtistMembers}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run("http://100.90.106.69:5558");
