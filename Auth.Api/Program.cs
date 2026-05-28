var builder = WebApplication.CreateBuilder(args);

// DI registration — delegated to Auth.Api.Startup, which fans out to each layer's Startup
Auth.Api.Startup.Register(builder.Services, builder.Configuration);

var app = builder.Build();

// HTTP pipeline
Auth.Api.Startup.Configure(app);

app.Run();
