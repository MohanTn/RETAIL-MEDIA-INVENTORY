using System.Text.Json;

namespace RetailMedia.AvailabilityEngine.Api.Middleware;

public class FinancialDataProtectionMiddleware
{
    private static readonly HashSet<string> FinancialFields = new(StringComparer.OrdinalIgnoreCase)
        { "cardnumber", "card_number", "cvv", "pan", "billingaddress", "billing_address", "cvc", "expiry" };

    private readonly RequestDelegate _next;

    public FinancialDataProtectionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.ContentType?.Contains("application/json") == true &&
            (context.Request.Method == HttpMethods.Post || context.Request.Method == HttpMethods.Put || context.Request.Method == HttpMethods.Patch))
        {
            context.Request.EnableBuffering();
            using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            if (!string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (ContainsFinancialFields(doc.RootElement))
                    {
                        context.Response.StatusCode = 400;
                        context.Response.ContentType = "application/problem+json";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            type = "https://httpstatuses.com/400",
                            title = "Financial Data Rejected",
                            status = 400,
                            detail = "Request payloads must not contain financial data fields (cardNumber, cvv, billingAddress, etc.)."
                        });
                        return;
                    }
                }
                catch (JsonException) { /* not valid JSON, let controller handle */ }
            }
        }

        await _next(context);
    }

    private static bool ContainsFinancialFields(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in element.EnumerateObject())
            {
                if (FinancialFields.Contains(prop.Name.Replace("-", "").Replace("_", "")))
                    return true;
                if (ContainsFinancialFields(prop.Value))
                    return true;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
                if (ContainsFinancialFields(item)) return true;
        }
        return false;
    }
}
