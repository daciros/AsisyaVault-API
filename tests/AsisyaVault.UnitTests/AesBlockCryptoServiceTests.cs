using AsisyaVault_API.Security;
using Xunit;

namespace AsisyaVault.UnitTests;

public class AesBlockCryptoServiceTests
{
    private readonly AesBlockCryptoService _crypto = new();

    [Fact]
    public void EncryptAndDecrypt_WithMasterKey_ShouldReturnOriginalJson()
    {
        var key = _crypto.DeriveKeyFromSecret("CLAVE_MAESTRA_AES_256_DE_32_BYTES!");
        const string plain = "{\"username\":\"admin\",\"criterio\":\"login\"}";

        var encrypted = _crypto.Encrypt(plain, key);
        var decrypted = _crypto.Decrypt(encrypted, key);

        Assert.NotEqual(plain, encrypted);
        Assert.Equal(plain, decrypted);
    }

    [Fact]
    public void EncryptAndDecrypt_WithJwtDerivedKey_ShouldReturnOriginalPayload()
    {
        var key = _crypto.DeriveKeyFromToken("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.sample.token");
        const string plain = "{\"productName\":\"Cloud Server X1\",\"unitPrice\":2500}";

        var encrypted = _crypto.Encrypt(plain, key);
        var decrypted = _crypto.Decrypt(encrypted, key);

        Assert.Equal(plain, decrypted);
    }
}
