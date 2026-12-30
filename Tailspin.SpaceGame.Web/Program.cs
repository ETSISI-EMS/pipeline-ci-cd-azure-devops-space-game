using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TailSpin.SpaceGame.Web;
using TailSpin.SpaceGame.Web.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Add document stores. These are passed to the HomeController constructor.
var sampleData = Path.Combine(builder.Environment.ContentRootPath, "SampleData");
builder.Services.AddSingleton<IDocumentDBRepository<Score>>(
    new LocalDocumentDBRepository<Score>(Path.Combine(sampleData, "scores.json")));
builder.Services.AddSingleton<IDocumentDBRepository<Profile>>(
    new LocalDocumentDBRepository<Profile>(Path.Combine(sampleData, "profiles.json")));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
