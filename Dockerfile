FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
RUN addgroup -S app 2>/dev/null || true && adduser -S -G app app 2>/dev/null || true

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/RetailMedia.AvailabilityEngine.Core/RetailMedia.AvailabilityEngine.Core.csproj", "src/RetailMedia.AvailabilityEngine.Core/"]
COPY ["src/RetailMedia.AvailabilityEngine.EntityFramework/RetailMedia.AvailabilityEngine.EntityFramework.csproj", "src/RetailMedia.AvailabilityEngine.EntityFramework/"]
COPY ["src/RetailMedia.AvailabilityEngine.Api/RetailMedia.AvailabilityEngine.Api.csproj", "src/RetailMedia.AvailabilityEngine.Api/"]
RUN dotnet restore "src/RetailMedia.AvailabilityEngine.Api/RetailMedia.AvailabilityEngine.Api.csproj"
COPY . .
WORKDIR "/src/src/RetailMedia.AvailabilityEngine.Api"
RUN dotnet build "RetailMedia.AvailabilityEngine.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "RetailMedia.AvailabilityEngine.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
USER app
ENTRYPOINT ["dotnet", "RetailMedia.AvailabilityEngine.Api.dll"]
