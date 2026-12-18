FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# restore first, so the layer is cached until a project file changes
COPY ActivityGuard.Api/ActivityGuard.Api.csproj ActivityGuard.Api/
COPY ActivityGuard.Application/ActivityGuard.Application.csproj ActivityGuard.Application/
COPY ActivityGuard.Domain/ActivityGuard.Domain.csproj ActivityGuard.Domain/
COPY ActivityGuard.Infrastructure/ActivityGuard.Infrastructure.csproj ActivityGuard.Infrastructure/
RUN dotnet restore ActivityGuard.Api/ActivityGuard.Api.csproj

COPY . .
RUN dotnet publish ActivityGuard.Api/ActivityGuard.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ActivityGuard.Api.dll"]
