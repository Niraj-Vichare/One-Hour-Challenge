# Interview Question: Rate Limiting Implementation

## Question

**Interviewer:** "We need to implement a rate limiting system for our API to prevent abuse. Here are the requirements:

1. **Per-user rate limiting**: Each client should be limited to 10 requests per minute
2. **Request tracking**: Store all requests made by each client with timestamps
3. **Metrics endpoint**: Ability to retrieve request counts and message history for any client
4. **No external dependencies**: Use only in-memory storage (no Redis or database)
5. **Production-ready**: Include proper error handling, validation, and logging

The system should:
- Return HTTP 429 when limit is exceeded
- Use a sliding window algorithm for smooth rate limiting
- Store data for 1 hour with automatic cleanup
- Track both the count and actual messages from each client

How would you implement this?"

---
