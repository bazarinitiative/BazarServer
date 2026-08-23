cd src/BazarServer.Api
dotnet build --configuration Release
mkdir -p ~/run/BazarServer
cp bin/Release/net8.0/* ~/run/BazarServer/ -r
