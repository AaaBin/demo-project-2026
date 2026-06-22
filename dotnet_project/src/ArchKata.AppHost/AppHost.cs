var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.ArchKata_Api>("api");

builder.Build().Run();

