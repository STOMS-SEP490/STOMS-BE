# Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY STOMS.BE.sln ./
COPY STOMS.API/STOMS.API.csproj STOMS.API/
COPY STOMS.Repository/STOMS.Repository.csproj STOMS.Repository/
COPY STOMS.Service/STOMS.Service.csproj STOMS.Service/

RUN dotnet restore STOMS.BE.sln

COPY . .
RUN dotnet publish STOMS.API/STOMS.API.csproj -c Release -o /app/publish --no-restore

# Run
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "STOMS.API.dll"]
