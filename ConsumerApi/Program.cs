using ConsumerApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<EventStoreService>();
builder.Services.AddHostedService<KafkaConsumerService>();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Consumer API v1"));

app.UseRouting();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
