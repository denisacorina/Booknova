namespace Booknova.Api.Middleware;

public sealed class BookingServiceProxyMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<BookingServiceProxyMiddleware> logger,
        CancellationToken cancellationToken)
    {
        if (!context.Request.Path.StartsWithSegments("/api/bookings"))
        {
            await next(context);
            return;
        }

        var mode = configuration["BookingService:Mode"] ??
            (configuration.GetValue("BookingService:Enabled", false) ? "Service" : "Monolith");
        if (mode.Equals("Monolith", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var client = httpClientFactory.CreateClient("BookingServiceProxy");
        if (mode.Equals("Shadow", StringComparison.OrdinalIgnoreCase) && HttpMethods.IsGet(context.Request.Method))
        {
            await CompareShadowAsync(context, client, logger, cancellationToken);
            return;
        }

        if (!mode.Equals("Service", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        await ProxyAsync(context, client, cancellationToken);
    }

    private static async Task ProxyAsync(HttpContext context, HttpClient client, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(context, client, cancellationToken);
        await CopyResponseAsync(context, response, cancellationToken);
    }

    private async Task CompareShadowAsync(
        HttpContext context,
        HttpClient client,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var originalBody = context.Response.Body;
        await using var monolithBody = new MemoryStream();
        context.Response.Body = monolithBody;
        await next(context);
        var monolithStatus = context.Response.StatusCode;
        monolithBody.Position = 0;
        var monolithContent = await new StreamReader(monolithBody, leaveOpen: true).ReadToEndAsync(cancellationToken);

        using var serviceResponse = await SendAsync(context, client, cancellationToken);
        var serviceContent = await serviceResponse.Content.ReadAsStringAsync(cancellationToken);
        if (monolithStatus != (int)serviceResponse.StatusCode || !JsonEquivalent(monolithContent, serviceContent))
        {
            logger.LogWarning(
                "Booking shadow mismatch for {Method} {Path}. Monolith={MonolithStatus}; Service={ServiceStatus}",
                context.Request.Method,
                context.Request.Path + context.Request.QueryString,
                monolithStatus,
                (int)serviceResponse.StatusCode);
        }

        context.Response.Body = originalBody;
        context.Response.ContentLength = System.Text.Encoding.UTF8.GetByteCount(monolithContent);
        await context.Response.WriteAsync(monolithContent, cancellationToken);
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpContext context, HttpClient client, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            new HttpMethod(context.Request.Method),
            context.Request.Path + context.Request.QueryString);

        if (context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding"))
            request.Content = new StreamContent(context.Request.Body);

        foreach (var header in context.Request.Headers)
        {
            if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
                request.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
        }

        return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }

    private static async Task CopyResponseAsync(HttpContext context, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        context.Response.StatusCode = (int)response.StatusCode;
        foreach (var header in response.Headers)
            context.Response.Headers[header.Key] = header.Value.ToArray();
        foreach (var header in response.Content.Headers)
            context.Response.Headers[header.Key] = header.Value.ToArray();
        context.Response.Headers.Remove("transfer-encoding");
        await response.Content.CopyToAsync(context.Response.Body, cancellationToken);
    }

    private static bool JsonEquivalent(string first, string second)
    {
        try
        {
            return System.Text.Json.Nodes.JsonNode.DeepEquals(
                System.Text.Json.Nodes.JsonNode.Parse(first),
                System.Text.Json.Nodes.JsonNode.Parse(second));
        }
        catch (System.Text.Json.JsonException)
        {
            return string.Equals(first, second, StringComparison.Ordinal);
        }
    }
}
