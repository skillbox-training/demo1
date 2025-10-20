FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8084

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Expenses.sln", "."]
COPY ["Directory.Build.props", "."]
COPY src ./src
RUN dotnet restore "./Expenses.sln"
RUN dotnet publish "src/Services/Analytics/Analytics.Api/Analytics.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Analytics.Api.dll"]
