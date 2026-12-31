using System.Globalization;
using System.Text.Json.Serialization;
using OptionPricer.Web.Infrastructure;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllersWithViews()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptionPricing();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Pricing/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.MapOpenApi();
app.MapControllerRoute("default", "{controller=Pricing}/{action=Index}");

app.Run();

public partial class Program;
