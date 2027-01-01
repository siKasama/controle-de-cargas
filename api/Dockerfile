FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /fonte
COPY Directory.Build.props ./
COPY src/Cargas.Dominio/Cargas.Dominio.csproj src/Cargas.Dominio/
COPY src/Cargas.Api/Cargas.Api.csproj src/Cargas.Api/
RUN dotnet restore src/Cargas.Api
COPY src/ src/
RUN dotnet publish src/Cargas.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Cargas.Api.dll"]
