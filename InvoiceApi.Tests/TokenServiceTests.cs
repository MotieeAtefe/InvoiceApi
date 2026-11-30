using InvoiceApi.Services;
using InvoiceApi.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Text;
using Xunit;

namespace InvoiceApi.Tests
{
    [Trait("Category", "Unit")]
    public class TokenServiceTests
    {
        private readonly JwtSettings _jwtSettings;
        public TokenServiceTests()
        {
            _jwtSettings = new JwtSettings
            {
                SecretKey = "InvoiceApi_Test_SecretKey_2026_123456789",
                Issuer = "InvoiceApi",
                Audience = "InvoiceApiUsers",
                ExpiryMinutes = 120
            };

        }
        private TokenService CreateTokenService(JwtSettings settings)
        {
            var options = Options.Create(settings);
            return new TokenService(options);
        }
        private TokenValidationParameters CreateValidationParameters(SecurityKey securityKey)
        {
            return new TokenValidationParameters
            {
                IssuerSigningKey = securityKey,
                ValidateIssuerSigningKey = true,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateLifetime = true
            };
        }

        [Fact]
        public void GenerateToken_WithValidInputs_ReturnsToken()
        {
            // Arrange
            var username = "test-user";
            var userId = 123;

            // Act
            
            var token = CreateTokenService(_jwtSettings).GenerateToken(username, userId);

            // Assert
            Assert.NotEmpty(token);
        }

        [Fact]
        public void GenerateToken_WithValidInputs_ReturnsReadableJwt()
        {
            // Arrange
            var username = "test-user";
            var userId = 123;

            // Act
            var token = CreateTokenService(_jwtSettings).GenerateToken(username, userId);
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(token);

            // Assert
            Assert.NotNull(jwt);
        }

        [Fact]
        public void GenerateToken_WithValidInputs_ContainsExpectedClaims()
        {
            // Arrange
            var username = "test-user";
            var userId = 123;

            // Act
            var token = CreateTokenService(_jwtSettings).GenerateToken(username, userId);
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(token);

            var usernameClaim = jwt.Claims.FirstOrDefault(c => c.Type == "Username");
            var userIdClaim = jwt.Claims.FirstOrDefault(c => c.Type == "UserId");

            // Assert
            Assert.NotNull(usernameClaim);
            Assert.Equal(username, usernameClaim.Value);

            Assert.NotNull(userIdClaim);
            Assert.Equal(userId.ToString(), userIdClaim.Value);
        }

        [Fact]
        public void GenerateToken_WithValidInputs_ContainsExpectedIssuerAndAudience()
        {
            // Act
            var token = CreateTokenService(_jwtSettings).GenerateToken("test-user", 123);
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(token);

            // Assert
            Assert.Equal(_jwtSettings.Issuer, jwt.Issuer);
            Assert.Contains(_jwtSettings.Audience, jwt.Audiences);
        }

        [Fact]
        public void GenerateToken_WithValidInputs_HasExpectedExpiration()
        {
            // Arrange
            var username = "test-user";
            var userId = 123;

            // Act
            var beforeGeneration = DateTime.UtcNow;
            var token = CreateTokenService(_jwtSettings).GenerateToken(username, userId);
            var afterGeneration = DateTime.UtcNow;

            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(token);

            var expectedExpirationFrom = beforeGeneration
                .AddMinutes(_jwtSettings.ExpiryMinutes)
                .AddSeconds(-1);

            var expectedExpirationTo = afterGeneration
                .AddMinutes(_jwtSettings.ExpiryMinutes)
                .AddSeconds(1);

            // Assert
            Assert.InRange(
                jwt.ValidTo,
                expectedExpirationFrom,
                expectedExpirationTo
            );
        }

        [Fact]
        public void GenerateToken_WithValidSigningKey_PassesValidation()
        {
            // Arrange
            var username = "test-user";
            var userId = 123;

            // Act
            var token = CreateTokenService(_jwtSettings).GenerateToken(username, userId);
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
       
            var handler = new JwtSecurityTokenHandler();

            var principal = handler.ValidateToken(
                token,
                CreateValidationParameters(securityKey),
                out SecurityToken validatedToken
            );

            // Assert
            var usernameClaim = principal.FindFirst("Username");

            Assert.NotNull(usernameClaim);
            Assert.Equal(username, usernameClaim.Value);
        }

        [Fact]
        public void GenerateToken_WithInvalidSigningKey_ThrowsException()
        {
            // Arrange
            var username = "test-user";
            var userId = 123;

            // Act
            var token = CreateTokenService(_jwtSettings).GenerateToken(username, userId);
            var securityKey =
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes("InvoiceApi_Test_FakeSecretKey_2026_123456789"));
            var handler = new JwtSecurityTokenHandler();


            // Assert
            Assert.ThrowsAny<SecurityTokenInvalidSignatureException>(() =>
            {
                handler.ValidateToken(
                    token,
                    CreateValidationParameters(securityKey),
                    out _
                );
            });
        }
        [Fact]
        public void GenerateToken_WithEmptySecretKey_ThrowsException()
        {
            // Arrange
            var settings = new JwtSettings
            {
                SecretKey = "",
                Issuer = _jwtSettings.Issuer,
                Audience = _jwtSettings.Audience,
                ExpiryMinutes = _jwtSettings.ExpiryMinutes
            };

            var tokenService = CreateTokenService(settings);

            // Act & Assert
            Assert.ThrowsAny<Exception>(() =>
                tokenService.GenerateToken("test-user", 123)
            );
        }
        [Fact]
        public void GenerateToken_WithShortSecretKey_ThrowsException()
        {
            // Arrange
            var settings = new JwtSettings
            {
                SecretKey = "short-key",
                Issuer = _jwtSettings.Issuer,
                Audience = _jwtSettings.Audience,
                ExpiryMinutes = _jwtSettings.ExpiryMinutes
            };

            var tokenService = CreateTokenService(settings);

            // Act & Assert
            Assert.ThrowsAny<Exception>(() =>
                tokenService.GenerateToken("test-user", 123)
            );
        }
    }
}