//BootKeyValidatorTests.cs
using CelestialHearts2.Entitlements;
using Xunit;

namespace CelestialHearts2.Tests
{
    public sealed class BootKeyValidatorTests
    {
        private const string DevSecret = "CH2_DEV_TEST_SECRET_DO_NOT_SHIP_2026";

        [Theory]
        [InlineData("HTP1-AEBQAZIAAAAAC-I7EAUHNT", BootKeyEntitlementType.Chassis, 101, "COLORING_BOOK_1")]
        [InlineData("HTP1-AEBAAKQAAAAAE-ZDAE2UCX", BootKeyEntitlementType.Shader, 42, "LAUNCH_SHADER_1")]
        public void Verify_AcceptsKnownValidPythonVectors(
            string token,
            BootKeyEntitlementType expectedType,
            ushort expectedItemId,
            string expectedCampaign)
        {
            var validator = new BootKeyValidator(DevSecret);
            BootKeyValidationResult result = validator.Verify(token);

            Assert.True(result.IsValid);
            Assert.Equal("OK", result.ErrorCode);
            Assert.NotNull(result.Entitlement);
            Assert.Equal(expectedType, result.Entitlement!.EntitlementType);
            Assert.Equal(expectedItemId, result.Entitlement.ItemId);
            Assert.Equal(expectedCampaign, result.Entitlement.CampaignTag);
            Assert.True(token.Length < 40);
        }

        [Fact]
        public void Verify_RejectsTamperedSignatureVector()
        {
            var validator = new BootKeyValidator(DevSecret);
            BootKeyValidationResult result = validator.Verify("HTP1-AEBQAZIAAAAAC-A7EAUHNT");

            Assert.False(result.IsValid);
            Assert.Equal("SIGNATURE_MISMATCH", result.ErrorCode);
            Assert.Null(result.Entitlement);
        }

        [Fact]
        public void Mint_MatchesPythonDeterministically()
        {
            var validator = new BootKeyValidator(DevSecret);
            string minted = validator.Mint(BootKeyEntitlementType.Chassis, 101, "COLORING_BOOK_1");
            Assert.Equal("HTP1-AEBQAZIAAAAAC-I7EAUHNT", minted);
        }
    }
}