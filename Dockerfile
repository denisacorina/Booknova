FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src
COPY ["src/Booknova.Api/Booknova.Api.csproj", "src/Booknova.Api/"]
COPY ["src/Booknova.Application/Booknova.Application.csproj", "src/Booknova.Application/"]
COPY ["src/Booknova.BookingService/Booknova.BookingService.csproj", "src/Booknova.BookingService/"]
COPY ["src/Booknova.Domain/Booknova.Domain.csproj", "src/Booknova.Domain/"]
COPY ["src/Booknova.Infrastructure/Booknova.Infrastructure.csproj", "src/Booknova.Infrastructure/"]
COPY ["src/Booknova.SharedContracts/Booknova.SharedContracts.csproj", "src/Booknova.SharedContracts/"]
COPY ["src/Booknova.SharedKernel/Booknova.SharedKernel.csproj", "src/Booknova.SharedKernel/"]
COPY ["src/Booknova.Worker/Booknova.Worker.csproj", "src/Booknova.Worker/"]
RUN dotnet restore "src/Booknova.Api/Booknova.Api.csproj"
RUN dotnet restore "src/Booknova.BookingService/Booknova.BookingService.csproj"
RUN dotnet restore "src/Booknova.Worker/Booknova.Worker.csproj"

FROM restore AS build
COPY . .

FROM build AS publish-api
WORKDIR /src/src/Booknova.Api
RUN dotnet publish "Booknova.Api.csproj" -c Release -o /app/publish/api /p:UseAppHost=false

FROM build AS publish-worker
WORKDIR /src/src/Booknova.Worker
RUN dotnet publish "Booknova.Worker.csproj" -c Release -o /app/publish/worker /p:UseAppHost=false

FROM build AS publish-booking
WORKDIR /src/src/Booknova.BookingService
RUN dotnet publish "Booknova.BookingService.csproj" -c Release -o /app/publish/booking /p:UseAppHost=false

FROM build AS publish-web
WORKDIR /src/src/Booknova.Web/Booknova.Web
RUN dotnet publish "Booknova.Web.csproj" -c Release -o /app/publish/web /p:UseAppHost=false

FROM build AS publish-mobile
WORKDIR /src/src/Booknova.Mobile
RUN dotnet publish "Booknova.Mobile.csproj" -c Release -o /app/publish/mobile /p:UseAppHost=false

FROM base AS final-api
WORKDIR /app
COPY --from=publish-api /app/publish/api .
USER app
ENTRYPOINT ["dotnet", "Booknova.Api.dll"]

FROM base AS final-web
WORKDIR /app
COPY --from=publish-web /app/publish/web .
USER app
ENTRYPOINT ["dotnet", "Booknova.Web.dll"]

FROM base AS final-worker
WORKDIR /app
COPY --from=publish-worker /app/publish/worker .
USER app
ENTRYPOINT ["dotnet", "Booknova.Worker.dll"]

FROM base AS final-booking
WORKDIR /app
COPY --from=publish-booking /app/publish/booking .
USER app
ENTRYPOINT ["dotnet", "Booknova.BookingService.dll"]

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS final-mobile
WORKDIR /app
COPY --from=publish-mobile /app/publish/mobile .
LABEL description="Booknova Mobile build artifacts (MAUI)"
