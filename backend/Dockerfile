FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /app
COPY *.csproj .
RUN dotnet restore 
COPY . .
RUN dotnet publish -c Release -o /app/publish
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
RUN useradd -r -M -s /usr/sbin/nologin eldar
COPY --from=build /app/publish ./
USER eldar
ENTRYPOINT ["dotnet", "bugtracker.dll"]

