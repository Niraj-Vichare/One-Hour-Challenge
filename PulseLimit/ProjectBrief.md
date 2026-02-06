# Per-User Rate Limiting API

A simple ASP.NET Core Web API demonstrating **per-user rate limiting** using built-in middleware and in-memory caching.

## Features

- ✅ **10 requests per minute** per user (sliding window)
- ✅ Automatic HTTP 429 response when limit exceeded
- ✅ Request tracking with timestamps
- ✅ Client metrics and message history
- ✅ No external dependencies (Redis/DB)
- ✅ Production-ready error handling

## How It Works

### Rate Limiting
- **Algorithm**: Sliding window (6 segments × 10 seconds)
- **Limit**: 10 requests per minute per client
- **Identification**: `clientId` from query param or `X-Client-Id` header
- **Rejection**: Immediate (no queuing)

### Data Storage
Uses in-memory cache with two separate stores:
- `request_count_{clientId}`: Total request counter
- `messages_{clientId}`: Queue of messages with timestamps

Data expires after 1 hour of inactivity.

## API Endpoints

### 1. Submit Request
```http
POST /api/RateLimit/request?clientId=user123
Content-Type: application/json

{
  "clientId": "user123",
  "message": "Hello World"
}
```

**Success Response (200)**
```json
{
  "success": true,
  "status": 200,
  "message": "Message added successfully."
}
```

**Rate Limited (429)**
```json
{
  "success": false,
  "status": 429,
  "message": "Rate limit exceeded. Please try again later within minute.",
  "retryAfter": 12.5
}
```

### 2. Get Request Count
```http
GET /api/RateLimit/request/user123
```

**Response**
```json
{
  "success": true,
  "status": 200,
  "message": "Total requests retrieved successfully.",
  "data": {
    "clientId": "user123",
    "requestCount": 7
  }
}
```

### 3. Get Message History
```http
GET /api/RateLimit/metrics/user123
```

**Response**
```json
{
  "success": true,
  "status": 200,
  "message": "Messages retrieved successfully.",
  "data": {
    "clientId": "user123",
    "messages": [
      "2024-02-06 10:30:15 - Hello World",
      "2024-02-06 10:30:45 - Another message"
    ],
    "count": 2
  }
}
```




## Configuration

Rate limiting settings are in `Program.cs`:

```csharp
PermitLimit = 10,                    // Max requests
Window = TimeSpan.FromMinutes(1),    // Time window
SegmentsPerWindow = 6,               // Smoothness (6 × 10s segments)
QueueLimit = 0                       // No queuing (immediate rejection)
```

## Architecture

```
Request → GlobalLimiter (extracts clientId) 
              ↓
          [Check limit]
              ↓
        Permitted? → Controller → Cache
              ↓                     ↓
           429 ← Rejected      Store data
```

### Why Global Limiter?
- Centralized logic
- Automatic clientId extraction
- Applies to all endpoints uniformly
- No need for `[EnableRateLimiting]` attributes

### Cache Key Strategy
- **Prefixed keys** prevent type conflicts
- `request_count_user123` stores `int`
- `messages_user123` stores `ConcurrentQueue<string>`
- Sliding expiration: 1 hour



## Project Structure

```
├── Controllers/
│   └── RateLimitController.cs    # API endpoints
├── Models/
│   ├── ClientRequest.cs          # Request model
│   └── ApiResponseModel.cs       # Response model
└── Program.cs                    # Rate limiter configuration
```

## Tech Stack

- ASP.NET Core 8.0
- Built-in Rate Limiting Middleware
- IMemoryCache
- ConcurrentQueue (thread-safe)

## Contributing

Pull requests welcome! For major changes, open an issue first.

---

**Built with ❤️ to demonstrate ASP.NET Core rate limiting**