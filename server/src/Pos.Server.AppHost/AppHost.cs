// ReSharper disable StringLiteralTypo
var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("posserver", "../Pos.Server.Host/Pos.Server.Host.csproj")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
