FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY CricketCreations/CricketCreations.csproj CricketCreations/
COPY CricketCreationsDatabase/CricketCreationsDatabase.csproj CricketCreationsDatabase/
COPY CricketCreationsRepository/CricketCreationsRepository.csproj CricketCreationsRepository/
RUN dotnet restore CricketCreations/CricketCreations.csproj
COPY CricketCreations/ CricketCreations/
COPY CricketCreationsDatabase/ CricketCreationsDatabase/
COPY CricketCreationsRepository/ CricketCreationsRepository/
RUN dotnet publish CricketCreations/CricketCreations.csproj --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/Images /app/logs && chown -R $APP_UID:$APP_UID /app
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "CricketCreations.dll"]
