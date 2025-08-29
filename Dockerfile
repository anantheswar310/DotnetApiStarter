FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY nuget.config ./
COPY ["AZF.InnerSource.DotnetApiStarter.API/AZF.InnerSource.DotnetApiStarter.API.csproj", "AZF.InnerSource.DotnetApiStarter.API/"]
COPY ["AZF.InnerSource.DotnetApiStarter.Shared/AZF.InnerSource.DotnetApiStarter.Shared.csproj", "AZF.InnerSource.DotnetApiStarter.Shared/"]
COPY ["AZF.InnerSource.DotnetApiStarter.Core/AZF.InnerSource.DotnetApiStarter.Core.csproj", "AZF.InnerSource.DotnetApiStarter.Core/"]
COPY ["AZF.InnerSource.DotnetApiStarter.Infrastructure/AZF.InnerSource.DotnetApiStarter.Infrastructure.csproj", "AZF.InnerSource.DotnetApiStarter.Infrastructure/"]
COPY ["AZF.InnerSource.DotnetApiStarter.Application/AZF.InnerSource.DotnetApiStarter.Application.csproj", "AZF.InnerSource.DotnetApiStarter.Application/"]
RUN dotnet restore "AZF.InnerSource.DotnetApiStarter.API/AZF.InnerSource.DotnetApiStarter.API.csproj"
COPY . .
WORKDIR "/src/AZF.InnerSource.DotnetApiStarter.API"
RUN dotnet build "AZF.InnerSource.DotnetApiStarter.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "AZF.InnerSource.DotnetApiStarter.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AZF.InnerSource.DotnetApiStarter.API.dll"]
