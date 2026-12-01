FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Puppy/Puppy.csproj Puppy/
RUN dotnet restore Puppy/Puppy.csproj
COPY Puppy/ Puppy/
RUN dotnet publish Puppy/Puppy.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Puppy.dll"]
