FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props EasyTravel.sln ./
COPY src/ ./src/
RUN dotnet publish src/Host/Host.csproj -c Release -o /app/publish --no-restore || \
    (dotnet restore src/Host/Host.csproj && dotnet publish src/Host/Host.csproj -c Release -o /app/publish --no-restore)

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000
CMD sh -c "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-10000} dotnet Host.dll"