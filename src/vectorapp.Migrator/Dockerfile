#See https://aka.ms/containerfastmode to understand how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/vectorapp.Migrator/vectorapp.Migrator.csproj", "src/vectorapp.Migrator/"]
COPY ["src/vectorapp.EntityFrameworkCore/vectorapp.EntityFrameworkCore.csproj", "src/vectorapp.EntityFrameworkCore/"]
COPY ["src/vectorapp.Core/vectorapp.Core.csproj", "src/vectorapp.Core/"]
COPY ["src/vectorapp.Core.Shared/vectorapp.Core.Shared.csproj", "src/vectorapp.Core.Shared/"]
RUN dotnet restore "src/vectorapp.Migrator/vectorapp.Migrator.csproj"
COPY . .
WORKDIR "/src/src/vectorapp.Migrator"
RUN dotnet build "vectorapp.Migrator.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "vectorapp.Migrator.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "vectorapp.Migrator.dll", "-s"]
