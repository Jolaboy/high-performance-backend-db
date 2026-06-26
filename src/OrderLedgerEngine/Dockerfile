FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/OrderLedgerEngine/OrderLedgerEngine.csproj src/OrderLedgerEngine/
RUN dotnet restore src/OrderLedgerEngine/OrderLedgerEngine.csproj

COPY . .
RUN dotnet publish src/OrderLedgerEngine/OrderLedgerEngine.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "OrderLedgerEngine.dll"]