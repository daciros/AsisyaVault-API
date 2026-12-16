using System.Text;
using System.Text.Json;
using AsisyaVault_API.Security;

namespace AsisyaVault_API.Middlewares;

public class BlockEncryptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly AesBlockCryptoService _crypto;
    private readonly byte[] _masterKey;

    public BlockEncryptionMiddleware(
        RequestDelegate next,
        AesBlockCryptoService crypto,
        IConfiguration configuration)
    {
        _next = next;
        _crypto = crypto;
        var masterSecret = configuration["EncryptionSettings:MasterKey"]
            ?? "CLAVE_MAESTRA_AES_256_DE_32_BYTES!";
        _masterKey = _crypto.DeriveKeyFromSecret(masterSecret);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Omitir Swagger y archivos estáticos
        if (context.Request.Path.StartsWithSegments("/swagger") ||
            context.Request.Path.StartsWithSegments("/favicon.ico"))
        {
            await _next(context);
            return;
        }

        var isBootstrapAuth =
            context.Request.Path.Equals("/Auth/authorize", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.Equals("/Auth/login", StringComparison.OrdinalIgnoreCase);
        var activeKey = ResolveEncryptionKey(context, isBootstrapAuth);
        var shouldEncryptResponse = context.Request.Headers.TryGetValue("X-Encrypted", out var encHeader)
            && encHeader.ToString().Equals("true", StringComparison.OrdinalIgnoreCase);

        // 1. Descifrar Request.Body si viene cifrado por bloques (omitir multipart/form-data para carga de archivos CSV)
        if (context.Request.ContentLength > 0 && !context.Request.HasFormContentType)
        {
            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            var rawBody = (await reader.ReadToEndAsync()).Trim();

            if (!string.IsNullOrEmpty(rawBody))
            {
                var decryptedJson = TryDecryptPayload(rawBody, activeKey, out var wasEncrypted);
                if (wasEncrypted)
                {
                    shouldEncryptResponse = true;
                    var bytes = Encoding.UTF8.GetBytes(decryptedJson);
                    context.Request.Body = new MemoryStream(bytes);
                    context.Request.ContentLength = bytes.Length;
                    context.Request.ContentType = "application/json; charset=utf-8";
                }
                else
                {
                    var bytes = Encoding.UTF8.GetBytes(rawBody);
                    context.Request.Body = new MemoryStream(bytes);
                    context.Request.ContentLength = bytes.Length;
                }
            }
        }

        if (!shouldEncryptResponse)
        {
            await _next(context);
            return;
        }

        // 2. Interceptar Response.Body para cifrar la salida por bloques
        var originalBodyStream = context.Response.Body;
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        await _next(context);

        if (context.Response.ContentType?.StartsWith("text/csv", StringComparison.OrdinalIgnoreCase) == true)
        {
            context.Response.Body.Seek(0, SeekOrigin.Begin);
            await context.Response.Body.CopyToAsync(originalBodyStream);
            context.Response.Body = originalBodyStream;
            return;
        }

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var plainResponse = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync();

        if (!string.IsNullOrEmpty(plainResponse))
        {
            var encryptedPayload = _crypto.Encrypt(plainResponse, activeKey);
            var envelope = JsonSerializer.Serialize(new { payload = encryptedPayload });
            var outBytes = Encoding.UTF8.GetBytes(envelope);

            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.ContentLength = outBytes.Length;
            context.Response.Headers["X-Encrypted"] = "true";
            context.Response.Body = originalBodyStream;
            await context.Response.Body.WriteAsync(outBytes);
        }
        else
        {
            context.Response.Body = originalBodyStream;
        }
    }

    private byte[] ResolveEncryptionKey(HttpContext context, bool isLogin)
    {
        if (!isLogin && context.Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var headerValue = authHeader.ToString();
            if (headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var token = headerValue["Bearer ".Length..].Trim();
                if (!string.IsNullOrEmpty(token))
                    return _crypto.DeriveKeyFromToken(token);
            }
        }

        return _masterKey;
    }

    private string TryDecryptPayload(string rawBody, byte[] key, out bool wasEncrypted)
    {
        wasEncrypted = false;
        try
        {
            // Soporta sobre JSON { "payload": "<base64>" }
            if (rawBody.StartsWith('{'))
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("payload", out var payloadProp) &&
                    payloadProp.ValueKind == JsonValueKind.String &&
                    doc.RootElement.EnumerateObject().Count() == 1)
                {
                    var base64 = payloadProp.GetString();
                    if (!string.IsNullOrWhiteSpace(base64))
                    {
                        var plain = _crypto.Decrypt(base64, key);
                        wasEncrypted = true;
                        return plain;
                    }
                }
                return rawBody;
            }

            // Soporta string Base64 directo (con o sin comillas)
            var candidate = rawBody.Trim('"');
            var decrypted = _crypto.Decrypt(candidate, key);
            wasEncrypted = true;
            return decrypted;
        }
        catch
        {
            return rawBody;
        }
    }
}
