using TtoT_Logic_Server.Data;
using TtoT_Logic_Server.Grpc;
using TtoT_Logic_Server.Logic;
using Grpc.Net.Client;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddScoped<IItemLogic, ItemLogic>();
builder.Services.AddScoped<IItemDataClient, GrpcItemDataClient>();

builder.Services.AddScoped<IAuthLogic, AuthLogic>();
builder.Services.AddScoped<IUserDataClient, GrpcUserDataClient>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = ClaimTypes.Name
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddSingleton(sp => GrpcChannel.ForAddress(builder.Configuration["T3Address"]!));
builder.Services.AddSingleton(sp => new ItemService.ItemServiceClient(sp.GetRequiredService<GrpcChannel>()));
builder.Services.AddSingleton(sp => new UserService.UserServiceClient(sp.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();