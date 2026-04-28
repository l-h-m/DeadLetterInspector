using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using DeadLetterInspector.DlqInspector.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Service Bus — prefer DefaultAzureCredential, fall back to connection string
var sbConfig = builder.Configuration.GetSection("ServiceBus");
var connectionString = sbConfig["ConnectionString"];
var fullyQualifiedNamespace = sbConfig["FullyQualifiedNamespace"];

if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddSingleton(_ => new ServiceBusClient(connectionString));
    builder.Services.AddSingleton(_ => new ServiceBusAdministrationClient(connectionString));
}
else
{
    var credential = new DefaultAzureCredential();
    builder.Services.AddSingleton(_ => new ServiceBusClient(fullyQualifiedNamespace, credential));
    builder.Services.AddSingleton(_ => new ServiceBusAdministrationClient(fullyQualifiedNamespace, credential));
}

builder.Services.AddScoped<NamespaceScanner>();
builder.Services.AddScoped<IDeadLetterService, DeadLetterService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
