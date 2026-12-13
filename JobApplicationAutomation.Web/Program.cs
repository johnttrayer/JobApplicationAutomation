using Google.Apis.Auth.AspNetCore3;
using JobApplicationAutomation.Data;
using JobApplicationAutomation.Gmail.Services;
using JobApplicationAutomation.Services;
using JobApplicationAutomation.Services.Browser;
using JobApplicationAutomation.Services.Interfaces;
using JobApplicationAutomation.Services.Services;
using JobApplicationAutomation.Services.Testing;
using Microsoft.AspNetCore.Authentication.Cookies;
using JobApplicationAutomation.Services.Testing;


var builder = WebApplication.CreateBuilder(args);

// Register MVC
builder.Services.AddControllersWithViews();

// Register application database
builder.Services.AddApplicationData(builder.Configuration);

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme =
            CookieAuthenticationDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            GoogleOpenIdConnectDefaults.AuthenticationScheme;

        options.DefaultForbidScheme =
            GoogleOpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie()
    .AddGoogleOpenIdConnect(options =>
    {
        options.ClientId =
            builder.Configuration["Authentication:Google:ClientId"];

        options.ClientSecret =
            builder.Configuration["Authentication:Google:ClientSecret"];
    });

builder.Services.AddScoped<
    IGmailLabelService,
    GmailLabelService>();

builder.Services.AddScoped<
    IGmailMessageService,
    GmailMessageService>();

builder.Services.AddScoped<
    IGmailLabelSyncService,
    GmailLabelSyncService>();

builder.Services.AddScoped<
    IGmailMessageSyncService,
    GmailMessageSyncService>();

builder.Services.AddHttpClient<
    IGmailMessageClassificationService,
    OpenAiGmailMessageClassificationService>();

// Generic pasted job posting extraction
builder.Services.AddHttpClient<
    IManualJobPostingExtractionService,
    OpenAiManualJobPostingExtractionService>();

// OpenAI job opportunity extraction
// Job opportunity extraction
if (builder.Configuration.GetValue<bool>(
    "JobOpportunityExtractionTesting:Enabled"))
{
    builder.Services.AddScoped<
        IJobOpportunityExtractionService,
        TestJobOpportunityExtractionService>();
}
else
{
    builder.Services.AddHttpClient<
        IJobOpportunityExtractionService,
        OpenAiJobOpportunityExtractionService>();
}

// OpenAI Gmail message triage
builder.Services.AddHttpClient<
    IGmailMessageTriageService,
    OpenAiGmailMessageTriageService>();

// Gmail message triage and database processing
builder.Services.AddScoped<
    IGmailMessageTriageProcessingService,
    GmailMessageTriageProcessingService>();

builder.Services.AddHttpClient<
    IJobOpportunityEvaluationService,
    OpenAiJobOpportunityEvaluationService>();
builder.Services.AddHttpClient<
    IResumeGenerationService,
    OpenAiResumeGenerationService>();
builder.Services.AddHttpClient<
    ICoverLetterGenerationService,
    OpenAiCoverLetterGenerationService>();

builder.Services.AddScoped<
    IJobOpportunityEvaluationProcessingService,
    JobOpportunityEvaluationProcessingService>();

// Job opportunity extraction and database persistence
builder.Services.AddScoped<
    IJobOpportunityExtractionProcessingService,
    JobOpportunityExtractionProcessingService>();

builder.Services.AddScoped<
    IGmailMessageProcessingService,
    GmailMessageProcessingService>();

builder.Services.AddHttpClient<
    IJobPostingResearchService,
    JobPostingResearchService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(30);
    })
.ConfigurePrimaryHttpMessageHandler(() =>
    new HttpClientHandler
    {
        AllowAutoRedirect = false
    });

builder.Services.AddScoped<JobPostingResearchProcessingService>();

builder.Services.AddSingleton<PersistentBrowserService>();

builder.Services.AddSingleton<ApplicationFolderService>();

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

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
