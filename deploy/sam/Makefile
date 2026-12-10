build-RouteMindFunction:
	dotnet publish src/RouteMind.Api/RouteMind.Api.csproj -c Release -r linux-x64 --self-contained true -p:PublishReadyToRun=false -o "$(ARTIFACTS_DIR)"
	cp "$(ARTIFACTS_DIR)/RouteMind.Api" "$(ARTIFACTS_DIR)/bootstrap"
	chmod +x "$(ARTIFACTS_DIR)/bootstrap"
