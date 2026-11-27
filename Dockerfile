FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY HealthNexus.sln ./
COPY HealthNexus.Application/ ./HealthNexus.Application/
COPY HealthNexus.Domain/ ./HealthNexus.Domain/
COPY HealthNexus.Infrastructure/ ./HealthNexus.Infrastructure/
COPY HealthNexus.Web.csproj ./
COPY . .

RUN dotnet restore HealthNexus.sln
RUN dotnet publish HealthNexus.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "HealthNexus.Web.dll"]
