var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var db = postgres.AddDatabase("funeventsdb");

builder.AddDotnetProject("api", "../FunEvents.Api/FunEvents.Api.csproj")
    .WithReference(db)
    .WaitFor(db);

builder.Build().Run();