# AutoTube — Script Writer API
### ASP.NET Core (.NET 8) Backend — Graduation Project

---

## Project Structure

```
AutoTube.API/
├── Controllers/
│   └── ScriptController.cs     ← POST /api/script, GET /api/script/health
├── Models/
│   └── ScriptModels.cs         ← ScriptRequest, ScriptResponse, GeminiScriptJson
├── Services/
│   └── GeminiService.cs        ← IGeminiService + implementation
├── Program.cs                  ← DI, CORS, middleware pipeline
├── appsettings.json            ← Base config (commit this)
├── appsettings.Development.json← Secret API key (DO NOT commit)
└── AutoTube.API.csproj
```

---

## Quick Start

### 1 — Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A [Google Gemini API key](https://aistudio.google.com/app/apikey) (free tier works)

### 2 — Add your API key (two options)

**Option A — appsettings.Development.json** *(simplest for local dev)*
Open `appsettings.Development.json` and replace the placeholder:
```json
"Gemini": {
  "ApiKey": "PASTE_YOUR_REAL_GEMINI_API_KEY_HERE"
}
```
> ⚠ Make sure this file is in your `.gitignore`!

**Option B — .NET User Secrets** *(recommended, never touches the filesystem)*
```bash
cd AutoTube.API
dotnet user-secrets init
dotnet user-secrets set "Gemini:ApiKey" "YOUR_KEY_HERE"
```

### 3 — Run the API
```bash
cd AutoTube.API
dotnet restore
dotnet run
```

The API will be available at:
- HTTP:  `http://localhost:5000`
- HTTPS: `https://localhost:5001`
- Swagger UI: `http://localhost:5000/swagger`

---

## API Reference

### `POST /api/script`

Generates a full YouTube script split into four sections.

**Request body (JSON):**
```json
{
  "topic":  "Python Automation for Beginners",
  "tone":   "conversational",
  "length": "short"
}
```

| Field    | Type   | Values                                        |
|----------|--------|-----------------------------------------------|
| `topic`  | string | Any video topic (required)                    |
| `tone`   | string | `conversational` `professional` `educational` `entertaining` `inspirational` |
| `length` | string | `short` (5–8 min)  `medium` (8–15 min)  `long` (15–25 min) |

**Success response (200):**
```json
{
  "hook":         "...",
  "introduction": "...",
  "main_content": "...",
  "cta_outro":    "...",
  "stats": {
    "total_words":   2847,
    "duration":      "14:23",
    "readability":   "Grade 7",
    "hook_strength": "92/100"
  }
}
```

**Error response:**
```json
{
  "message": "Human-readable error description",
  "code":    "MACHINE_READABLE_CODE"
}
```

| HTTP Status | Code                | Meaning                          |
|-------------|---------------------|----------------------------------|
| 400         | `MISSING_TOPIC`     | Topic field was empty            |
| 504         | `GEMINI_TIMEOUT`    | Gemini took > 60 seconds         |
| 502         | `GEMINI_HTTP_ERROR` | Gemini returned a non-2xx status |
| 502         | `GEMINI_PARSE_ERROR`| Gemini response could not be parsed |
| 500         | `INTERNAL_ERROR`    | Unexpected server error          |

### `GET /api/script/health`
Returns `200 OK` with `{ "status": "healthy", "timestamp": "..." }` — useful for frontend connectivity checks.

---

## CORS

The following origins are whitelisted in `Program.cs`:
- `http://127.0.0.1:5500` (VS Code Live Server default)
- `http://localhost:5500`
- `http://127.0.0.1:5501`
- `http://localhost:5501`

To add more origins, update the `WithOrigins(...)` call in `Program.cs`.

---

## .gitignore additions

Add these to your `.gitignore`:
```
appsettings.Development.json
**/secrets.json
```
