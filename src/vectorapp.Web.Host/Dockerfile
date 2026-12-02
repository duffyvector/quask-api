#See https://aka.ms/containerfastmode to understand how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/vectorapp.Web.Host/vectorapp.Web.Host.csproj", "src/vectorapp.Web.Host/"]
COPY ["src/vectorapp.Web.Core/vectorapp.Web.Core.csproj", "src/vectorapp.Web.Core/"]
COPY ["src/vectorapp.Application/vectorapp.Application.csproj", "src/vectorapp.Application/"]
COPY ["src/vectorapp.Application.Shared/vectorapp.Application.Shared.csproj", "src/vectorapp.Application.Shared/"]
COPY ["src/vectorapp.Core.Shared/vectorapp.Core.Shared.csproj", "src/vectorapp.Core.Shared/"]
COPY ["src/vectorapp.Core/vectorapp.Core.csproj", "src/vectorapp.Core/"]
COPY ["src/vectorapp.EntityFrameworkCore/vectorapp.EntityFrameworkCore.csproj", "src/vectorapp.EntityFrameworkCore/"]
COPY ["src/vectorapp.GraphQL/vectorapp.GraphQL.csproj", "src/vectorapp.GraphQL/"]
RUN dotnet restore "src/vectorapp.Web.Host/vectorapp.Web.Host.csproj"
COPY . .
WORKDIR "/src/src/vectorapp.Web.Host"
RUN dotnet build "vectorapp.Web.Host.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "vectorapp.Web.Host.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "vectorapp.Web.Host.dll"]
