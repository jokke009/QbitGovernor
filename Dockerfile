FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY QbitApi.Library/ QbitApi.Library/
COPY QbitGovernor.Shared/ QbitGovernor.Shared/
COPY QbitGovernor.Client/ QbitGovernor.Client/
COPY QbitGovernor.Service/ QbitGovernor.Service/
RUN dotnet publish QbitGovernor.Service -c Release -o /publish -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
LABEL org.opencontainers.image.source="https://github.com/jokke009/QbitGovernor"
WORKDIR /app
COPY --from=build /publish/ ./
COPY LICENSE.txt ./
RUN mkdir -p /data && chown "$APP_UID" /data
ENV ASPNETCORE_URLS=http://0.0.0.0:5000 \
    QBITGOVERNOR_DATA_DIR=/data
USER $APP_UID
EXPOSE 5000
ENTRYPOINT ["dotnet", "QbitGovernor.Service.dll"]
