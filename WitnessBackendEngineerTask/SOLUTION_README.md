# Lease Schedule API Solution

## Overview

This solution provides a non-blocking async API for retrieving parsed lease schedule data using Azure Functions for serverless compute and SQLite for shared state management.


### Components

1. **HmlrApi** (provided, unchanged)
   - Mock data provider
   - Basic auth: username/password
   - Endpoints: `/schedules`, `/results`

2. **Azure Function** (`Functrions`)
   - Fetches raw data from HmlrApi
   - Parses ALL schedules **concurrently**
   - Writes results to **shared SQLite database** as they complete
   - Endpoint: `POST /api/parse`

3. **LeaseApi** (your solution)
   - Main endpoint: `GET /{titleNumber}`
   - Status endpoint: `GET /status/{titleNumber}`
   - Reads from shared SQLite cache
   - Triggers Function on cache miss

4. **SQLite Database**
   - File location: `leasecache.db` (in solution root folder)
   - Shared between Function and LeaseApi
   - Enables true async workflow

## How It Works

### First Request Flow
```
1. Client → GET /ABC123
2. LeaseApi → Check SQLite → Not found
3. LeaseApi → Mark as "processing" in SQLite
4. LeaseApi → Trigger Function (fire-and-forget)
5. LeaseApi → Return 202 Accepted {"status": "processing"}
6. Function → Parse all schedules concurrently
7. Function → Write each result to SQLite immediately
8. Client → Can poll GET /status/ABC123
```

### Subsequent Request Flow
```
1. Client → GET /ABC123
2. LeaseApi → Check SQLite → Found!
3. LeaseApi → Return 200 OK with data
```

### Retry on Failure
```
1. Client → GET /ABC123 (previously failed)
2. LeaseApi → Detects Failed status → Resets to Processing
3. LeaseApi → Triggers Function again (retry)
4. LeaseApi → Return 202 Accepted
```

## Running Locally

### Prerequisites
- .NET 8 SDK
- Azure Functions Core Tools (for running Functions locally)

### Step 1: Start HmlrApi
```bash
cd HmlrApi
dotnet run
# Runs on https://localhost:7203
```

### Step 2: Start Azure Function
```bash
cd Functrions
func start
# Runs on http://localhost:7071
```

### Step 3: Start LeaseApi
All services can be started by hitting Start iv VS.

## API Usage

### Get Lease by Title Number
```http
GET http://localhost:5200/EGL557357
```

**Responses:**

**First request (not cached):**
```json
HTTP/1.1 202 Accepted
{
  "status": "processing",
  "message": "Processing started",
  "titleNumber": "ABC123",
  "statusEndpoint": "/status/ABC123"
}
```

**While processing:**
```json
HTTP/1.1 202 Accepted
{
  "status": "processing",
  "message": "Lease schedule is being processed",
  "titleNumber": "ABC123",
  "statusEndpoint": "/status/ABC123"
}
```

**After completion:**
```json
HTTP/1.1 200 OK
{
  "lessorsTitle": "...",
  "lesseesTitle": "ABC123",
  "registrationDateAndPlanRef": "...",
  "propertyDescription": "...",
  "dateOfLeaseAndTerm": "...",
  "lesseesTitle": "...",
  "notes": [...]
}
```

### Check Status
```http
GET http://localhost:5200/status/EGL557357
```

**Response:**
```json
{
  "titleNumber": "ABC123",
  "status": "completed",
  "createdAt": "2024-01-01T00:00:00Z",
  "updatedAt": "2024-01-01T00:00:05Z",
  "errorMessage": null
}
```

## Key Design Decisions

### ✅ SQLite for Shared State
- **Problem**: Function and API are separate processes, can't share in-memory cache
- **Solution**: SQLite file-based database accessible by both
- **Benefits**: Zero setup, no Docker/Redis required, works locally, WAL mode for concurrency
- **Production**: Replace with Azure Cache for Redis + Service Bus

### ✅ Concurrent Processing with Streaming Results
- **Problem**: Title numbers don't exist until data is parsed
- **Solution**: Parse ALL schedules concurrently, write to cache as each completes
- **Benefits**: Fast (~2s for all), results available immediately, true async workflow
- **Trade-off**: First request does all work, subsequent requests instant

### ✅ Completion Marker Pattern
- **Problem**: Invalid titles would get stuck in "Processing" forever
- **Solution**: Function marks when processing cycle completes
- **Benefits**: Invalid titles return 404 immediately after first processing, no unnecessary reprocessing

### ✅ Typed Results for API Documentation
- **Benefit**: Swagger automatically documents all possible responses (200, 202, 404, 500)
- **Pattern**: `Results<Ok<T>, Accepted<U>, NotFound<V>, ProblemHttpResult>`
- **Developer Experience**: IntelliSense shows all possible return types

## Testing

### Existing Tests
- ✅ Parser unit tests with comprehensive coverage
- Location: `ScheduleNoticeOfLeaseParser.Tests`

```bash
cd ScheduleNoticeOfLeaseParser.Tests
dotnet test
```

### Future Testing Recommendations (Production)

**Integration Tests:**
- Full workflow: `GET /{titleNumber}` → 202 → 200
- Invalid title handling
- Concurrent request handling
- Function failure scenarios

**Unit Tests:**
- `GetOrProcessScheduleNoticeOfLeaseService` - all branches
- `SqliteLeaseCache` - concurrent writes
- Status endpoint edge cases

**Load Tests:**
- Multiple simultaneous requests
- Cache performance under load
- SQLite WAL mode effectiveness

## Production Considerations

### Current Implementation
- ✅ In-memory SQLite for local demo
- ✅ Fire-and-forget background processing
- ✅ Concurrent parsing with Task.WhenAll


## Notes

- SQLite file is created automatically at `%TEMP%/leasecache.db`
- Database persists between runs (delete file to reset)
- Both Function and API must point to same SQLite file
- No auth on LeaseApi (add in production)
- Swagger available at `/swagger` endpoints
