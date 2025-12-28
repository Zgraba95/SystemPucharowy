using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TournamentAPI.Models; 

var builder = WebApplication.CreateBuilder(args);

//  Konfiguracja Bazy Danych 
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=tournament.db"));

//  Konfiguracja Systemu To¿samoœci (Identity)
builder.Services.AddIdentity<User, IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

//  Konfiguracja Uwierzytelniania JWT
var jwtKey = "TwojBardzoDlugiKluczSzyfrujacy123_ZmienMnie!";
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = key
    };
});

//  Konfiguracja Serwera GraphQL 
builder.Services
    .AddGraphQLServer()
    .AddAuthorization() 
    .AddQueryType<Query>()
    .AddMutationType<Mutation>()
    .AddProjections() 
    .AddFiltering()
    .AddSorting();

var app = builder.Build();

//  Middleware 
app.UseAuthentication(); 
app.UseAuthorization();  

app.MapGraphQL(); 

app.Run();