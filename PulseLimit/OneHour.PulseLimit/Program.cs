using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;



var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();

builder.Services.AddRateLimiter(rateLimiterOptions =>
{
    rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    //rateLimiterOptions.AddSlidingWindowLimiter("PerUserSlidingWindow", options =>
    //{
    //    options.PermitLimit = 10; // Maximum 10 requests
    //    options.Window = TimeSpan.FromMinutes(1); // Per 1 minute
    //    options.SegmentsPerWindow = 6; // Divided into 6 segments
    //    options.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    //    options.QueueLimit = 2; // Allow queuing of 2 requests
    //});

    rateLimiterOptions.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        // Extract clientId from request (query, header, or body)
        var clientId = context.Request.Query["clientId"].FirstOrDefault()
                      ?? context.Request.Headers["X-Client-Id"].FirstOrDefault()
                      ?? "anonymous";

        return RateLimitPartition.GetSlidingWindowLimiter(clientId, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        });
    });

    rateLimiterOptions.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = retryAfter.TotalSeconds.ToString();
        }
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            message = "Rate limit exceeded. Please try again later within minute.",
            status = 429,
            success = false,
            retryAfter = retryAfter.TotalSeconds
        }, cancellationToken);
    };
});

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();
