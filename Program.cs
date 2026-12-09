var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseWhen(context =>
      app.Configuration.GetValue<bool?>("IsSwaggerUIEnabled") ?? false,
      appBuilder => appBuilder.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "StandardApi-v1");
    }));
}

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
    await next();
});

app.MapGet("/robots.txt", () => Results.Text("User-agent: *\nDisallow: /\n", "text/plain"));

app.UseHttpsRedirection();


List<DataProvider> MedicationProviders = new List<DataProvider>()
{
    new NNPPProvider(),
    new BDPMProvider(),
};

app.MapGet("/medication-suggestions/get", (string prefix, int k = 5, string language = "any") =>
{
    List<string> suggestions = new();
    foreach (var provider in MedicationProviders)
    {
        if (suggestions.Count == k) break;

        if ((language == "any" || provider.GetLanguages().Contains(language)) && provider.GetInfo().Status == Status.READY)
        {
            foreach (string suggestion in provider.GetSuggestions(prefix, k))
            {
                if (suggestions.Count == k) break;
                if (!suggestions.Contains(suggestion))
                    suggestions.Add(suggestion);
            }
        }
    }

    return suggestions;
})
.WithName("GetMedicationSuggestions");


app.MapGet("/medication-suggestions/all", (string language = "any") =>
{
    List<string> suggestions = new();
    foreach (var provider in MedicationProviders)
    {
        if ((language == "any" || provider.GetLanguages().Contains(language)) && provider.GetInfo().Status == Status.READY)
        {
            foreach (string suggestion in provider.GetElements())
            {
                suggestions.Add(suggestion);
            }
        }
    }

    return suggestions;
})
.WithName("GetAllMedications");

app.MapGet("/medication-suggestions/status", () =>
{
    return MedicationProviders.Select(x => x.GetInfo()).ToList();
}).WithName("GetMedicationProvidersStatus");


List<DataProvider> DiseaseProviders = new List<DataProvider>()
{
    new AllHumanDiseasesProvider(),
    new CIM10Provider(),
    new ICD11ArabicProvider()
};

app.MapGet("/disease-suggestions/get", (string prefix, int k = 5, string language = "any") =>
{
    List<string> suggestions = new();
    foreach (var provider in DiseaseProviders)
    {
        if (suggestions.Count == k) break;

        if ((language == "any" || provider.GetLanguages().Contains(language)) && provider.GetInfo().Status == Status.READY)
        {
            foreach (string suggestion in provider.GetSuggestions(prefix, k))
            {
                if (suggestions.Count == k) break;
                if (!suggestions.Contains(suggestion))
                    suggestions.Add(suggestion);
            }
        }
    }

    return suggestions;
})
.WithName("GetDiseaseSuggestions");

app.MapGet("/disease-suggestions/all", (string language = "any") =>
{
    List<string> suggestions = new();
    foreach (var provider in DiseaseProviders)
    {

        if ((language == "any" || provider.GetLanguages().Contains(language)) && provider.GetInfo().Status == Status.READY)
        {
            foreach (string suggestion in provider.GetElements())
            {
                suggestions.Add(suggestion);
            }
        }
    }

    return suggestions;
})
.WithName("GetAllDiseases");

app.MapGet("/disease-suggestions/status", () =>
{
    return DiseaseProviders.Select(x => x.GetInfo()).ToList();
}).WithName("GetDiseaseProvidersStatus");



app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
