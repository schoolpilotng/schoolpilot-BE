# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/SchoolPilot.Host.SelfHost/SchoolPilot.Host.SelfHost.csproj", "src/SchoolPilot.Host.SelfHost/"]
COPY ["src/SchoolPilot.Api/SchoolPilot.Api.csproj", "src/SchoolPilot.Api/"]
COPY ["src/SchoolPilot.Common/SchoolPilot.Common.csproj", "src/SchoolPilot.Common/"]
COPY ["src/SchoolPilot.Host/SchoolPilot.Host.csproj", "src/SchoolPilot.Host/"]
COPY ["src/SchoolPilot.Data.Postgres.Core/SchoolPilot.Data.Postgres.Core.csproj", "src/SchoolPilot.Data.Postgres.Core/"]
COPY ["src/SchoolPilot.Data/SchoolPilot.Data.csproj", "src/SchoolPilot.Data/"]
COPY ["src/SchoolPilot.Infrastructure/SchoolPilot.Infrastructure.csproj", "src/SchoolPilot.Infrastructure/"]
COPY ["src/SchoolPilot.Business/SchoolPilot.Business.csproj", "src/SchoolPilot.Business/"]
COPY ["src/SchoolPilot.Mailing/SchoolPilot.Mailing.csproj", "src/SchoolPilot.Mailing/"]
COPY ["src/SchoolPilot.Print/SchoolPilot.Print.csproj", "src/SchoolPilot.Print/"]
COPY ["src/SchoolPilot.Lookup.Data.Postgres.Core/SchoolPilot.Lookup.Data.Postgres.Core.csproj", "src/SchoolPilot.Lookup.Data.Postgres.Core/"]
RUN dotnet restore "./src/SchoolPilot.Host.SelfHost/SchoolPilot.Host.SelfHost.csproj"
COPY . .
WORKDIR "/src/src/SchoolPilot.Host.SelfHost"
RUN dotnet build "./SchoolPilot.Host.SelfHost.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./SchoolPilot.Host.SelfHost.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SchoolPilot.Host.SelfHost.dll"]