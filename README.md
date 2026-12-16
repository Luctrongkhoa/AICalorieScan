# CalAI

CalAI is a .NET 9 solution with an ASP.NET Core API, PostgreSQL storage, and a .NET MAUI mobile app.

## Local Development Setup

### Prerequisites

- .NET 9 SDK
- Docker Desktop (for PostgreSQL) OR PostgreSQL 16 installed locally
- Android SDK / Xcode for emulator
- Gemini API key (https://aistudio.google.com/app/apikey)
- Hugging Face model ID or endpoint URL for the custom food vision model
- Hugging Face API token only if your model or endpoint is private

### Step 1 — Start PostgreSQL (unless using docker)

```bash
docker run --name calai-postgres --rm -d -p 5433:5433 -e POSTGRES_USER=calai -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=calai -v calai-postgres-data:/var/lib/postgresql/data postgres:16-alpine
```

### Step 2 — Set User Secrets (run once, never again)

Note: replace placeholder values with your actual keys.

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5433;Database="your-database-name";Username="your-username";Password="your-password"" --project CalAI.API
dotnet user-secrets set "Jwt:Secret" "your-long-random-jwt-secret" --project CalAI.API
dotnet user-secrets set "Jwt:ExpiryDays" "7" --project CalAI.API
dotnet user-secrets set "Gemini:ApiKey" "your-gemini-api-key" --project CalAI.API
dotnet user-secrets set "Gemini:Model" "your-gemini-model" --project CalAI.API

# Optional: only needed for private Hugging Face models/endpoints.
dotnet user-secrets set "HuggingFace:ApiKey" "hf_your-token" --project CalAI.API
dotnet user-secrets set "HuggingFace:ModelId" "your-username/your-food-vision-model" --project CalAI.API

# Optional alternative to ModelId: use this if you deployed a dedicated endpoint or Space API.
dotnet user-secrets set "HuggingFace:EndpointUrl" "https://your-endpoint.example/predict" --project CalAI.API

```

### Step 3 — Create database tables

```bash
dotnet ef database update --project CalAI.Infrastructure --startup-project CalAI.API
```

### Step 4 — Run backend

### Running on Docker
```bash
cd CalAI.API
dotnet run --urls http://localhost:5000
```

### Running on local
```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project CalAI.API --urls http://localhost:5000
```

Verify at http://localhost:5000/swagger.

### Step 5 — Configure Mobile BaseUrl

Set `CalAI.Mobile/appsettings.json` so `ApiSettings:BaseAddress` points to the backend from the emulator:

- Android emulator: use `http://10.0.2.2:5000/`
- iOS simulator: use `http://localhost:5000/`

### Step 6 — Run on emulator

Run emulator device:

```bash
~/Library/Android/sdk/emulator/emulator -list-avds
~/Library/Android/sdk/emulator/emulator -avd <your-avd-name>
```

Open a second terminal after the emulator finishes booting, then run:

Android:

```bash
dotnet build CalAI.Mobile/CalAI.Mobile.csproj -t:Run -f net9.0-android
```

iOS:

```bash
dotnet build CalAI.Mobile/CalAI.Mobile.csproj -t:Run -f net9.0-ios
```

## Daily Workflow

After initial setup, only these steps are needed:

### Run on Doceker
1. Step 1 — Start PostgreSQL
2. Step 4 — Run backend
3. Step 6 — Run on emulator

### Run on local
1. Step 4 — Run backend
2. Step 6 — Run on emulator

## List user-secret
```bash
 dotnet user-secrets list --project CalAI.API
```

## Log and Debug

Check log exception:

~/Library/Android/sdk/platform-tools/adb logcat | grep -i "CalAI\ |AndroidRuntime\|FATAL EXCEPTION"


## Uninstall and re-run project
```bash
~/Library/Android/sdk/platform-tools/adb uninstall com.calai.mobile
dotnet build CalAI.Mobile/CalAI.Mobile.csproj -t:Run -f net9.0-android
````
