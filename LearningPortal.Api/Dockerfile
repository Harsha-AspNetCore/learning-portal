# The API's image, as in Section 18. Build it from the repository root:
# docker build -t learning-api:1.0.0 -f LearningPortal.Api/Dockerfile --build-arg VERSION=1.0.0 .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG VERSION=1.0.0
WORKDIR /src
COPY LearningPortal.Api/LearningPortal.Api.csproj LearningPortal.Api/
RUN dotnet restore LearningPortal.Api/LearningPortal.Api.csproj
COPY LearningPortal.Api/ LearningPortal.Api/
RUN dotnet publish LearningPortal.Api/LearningPortal.Api.csproj -c Release -o /app/publish --no-restore -p:Version=$VERSION

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# The image listens on port 8080, as every ASP.NET Core image does since .NET 8.
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "LearningPortal.Api.dll"]
