FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY Directory.Build.props HotelPms.Backend.slnx ./
COPY src/ src/
COPY tests/ tests/

FROM build AS test
RUN dotnet build HotelPms.Backend.slnx
ENTRYPOINT ["dotnet", "test", "HotelPms.Backend.slnx", "--no-build"]

FROM build AS publish
RUN dotnet publish src/HotelPms.Api/HotelPms.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=publish /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "HotelPms.Api.dll"]
