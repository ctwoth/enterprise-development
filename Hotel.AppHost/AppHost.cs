var builder = DistributedApplication.CreateBuilder(args);

var mysql = builder.AddMySql("mysql");
var hotelDb = mysql.AddDatabase("hoteldb");

var migrationService = builder.AddProject<Projects.Hotel_MigrationService>("migrationservice")
    .WithReference(hotelDb)
    .WaitFor(hotelDb);

var apiService = builder.AddProject<Projects.Hotel_WebApi>("apiservice")
    .WithReference(hotelDb)
    .WaitForCompletion(migrationService);

builder.Build().Run();