FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY DevOpsMonitor.Api/DevOpsMonitor.Api.csproj DevOpsMonitor.Api/
RUN dotnet restore DevOpsMonitor.Api/DevOpsMonitor.Api.csproj
COPY . .
WORKDIR /src/DevOpsMonitor.Api
RUN dotnet publish -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
RUN mkdir -p /data
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app .
ENTRYPOINT ["dotnet", "DevOpsMonitor.Api.dll"]
