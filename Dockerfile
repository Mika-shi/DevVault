FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY DevVault.sln .
COPY src/DevVault.Core/DevVault.Core.csproj src/DevVault.Core/
COPY src/DevVault.Data/DevVault.Data.csproj src/DevVault.Data/
COPY src/DevVault.Web/DevVault.Web.csproj src/DevVault.Web/
RUN dotnet restore src/DevVault.Web/DevVault.Web.csproj

COPY src/ src/
RUN dotnet publish src/DevVault.Web/DevVault.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DevVault.Web.dll"]
