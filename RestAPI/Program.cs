using Microsoft.EntityFrameworkCore;
using RestAPI.DataBase;
using RestAPI.Interface; 
using RestAPI.Services;  
using RestAPI.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<DataBaseContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DataBase")));

builder.Services.AddHttpClient();

builder.Services.AddSingleton<ISendMessage, MessageInTG>();

builder.Services.AddHostedService<WorkersForResponse>();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(); 
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

