using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using OnGaki_Server.Context;
using OnGaki_Server.Infrastructure.Persistence;
using OnGaki_Server.Infrastructure.Security;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;
using OnGaki_Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<JwtService>();

var connectionString =
    builder.Configuration.GetConnectionString("OnGaki")
    ?? throw new InvalidOperationException(
        "Connection string OnGaki is missing");

builder.Services.AddDbContext<OnGakiDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<ICurrentArtist, CurrentArtist>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddArtistAuthorization();

builder.Services.AddHttpContextAccessor();

//controller services
builder.Services.AddScoped<IAlbumService, AlbumService>();

//upload services
builder.Services.AddScoped<UploadService>();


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
// Image URLs use shared media storage exclusively, including missing files.
using (var scope = app.Services.CreateScope())
{
    var uploads = scope.ServiceProvider.GetRequiredService<UploadService>();
    var contentTypes = new FileExtensionContentTypeProvider(
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".webp"] = "image/webp"
        });

    foreach (var category in new[] { "albums", "artists" })
    {
        var imagesPath = Path.Combine(uploads.MediaRoot, "uploads", category);
        Directory.CreateDirectory(imagesPath);
        var provider = new PhysicalFileProvider(imagesPath);
        app.Lifetime.ApplicationStopped.Register(provider.Dispose);

        app.Map($"/uploads/{category}", images =>
        {
            images.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = provider,
                ContentTypeProvider = contentTypes
            });
            images.Run(context =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            });
        });
    }
}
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
