# Image Docker de l'API.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Sleeptrack/Sleeptrack.csproj Sleeptrack/
RUN dotnet restore Sleeptrack/Sleeptrack.csproj

COPY Sleeptrack/ Sleeptrack/
RUN dotnet publish Sleeptrack/Sleeptrack.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
RUN mkdir -p /app/App_Data/reports /app/App_Data/mails \
    && chown -R app:app /app/App_Data
USER app
ENTRYPOINT ["dotnet", "Sleeptrack.dll"]
