//BootKeyValidator.cs
// <copyright file="BootKeyValidator.cs" company="Heliotrope / CelestialHearts2">
// Offline deterministic Boot Key validator for CelestialHearts2 (Godot 4.7 / .NET 8/9).
// Zero external NuGet dependencies.
//
// ARCHITECTURAL TRADEOFF NOTE (WHY TRUNCATED HMAC-SHA256, NOT ED25519/ECDSA):
//   - Hard constraint 1: Token must be human-typeable / QR-friendly and strictly < 40 characters.
//   - Hard constraint 2: Zero external NuGet packages (pure .NET 8/9 System.Security.Cryptography).
//   - Math reality: A standard Ed25519 or ECDSA P-256 signature is 64 bytes (512 bits),
//     which encodes to 103 Base32 characters BEFORE adding the prefix or payload (~121 chars total).
//     It physically cannot fit inside a < 40-character human-typeable token.
//   - Selected design: Truncated HMAC-SHA256 (5 bytes = 40 bits = 8 Base32 chars).
//     Combined with the 8-byte binary payload (13 Base32 chars) and "HTP1-" prefix,
//     total token length is exactly 27 characters (1 in 2^40 random forgery probability).
//   - Honest limitation: Because HMAC is symmetric, the game binary holds the verification secret,
//     so a determined reverse-engineer can extract it and mint keys offline. For a single-player
//     indie cosmetic unlock (coloring book / zine bonus), this is an ideal friction-free balance.
//   - Upgrade path: Inject an alternate IBootKeyVerifier / IBootKeySigner if future campaigns
//     switch to longer QR-only asymmetric Ed25519 or ECDSA P-256 tokens.
// </copyright>

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace CelestialHearts2.Entitlements
{
    public enum BootKeyEntitlementType : byte
    {
        Skin = 1,
        Shader = 2,
        Chassis = 3
    }

    public sealed record BootKeyEntitlement(
        byte Version,
        BootKeyEntitlementType EntitlementType,
        ushort ItemId,
        uint CampaignCode,
        string CampaignTag);

    public sealed record BootKeyValidationResult(
        bool IsValid,
        string ErrorCode,
        BootKeyEntitlement? Entitlement);

    public interface IBootKeySigner
    {
        string Mint(BootKeyEntitlementType type, ushort itemId, string campaignTag, byte version = 1);
    }

    public interface IBootKeyVerifier
    {
        BootKeyValidationResult Verify(string token);
    }

    public sealed class BootKeyValidator : IBootKeySigner, IBootKeyVerifier
    {
        public const string TokenPrefix = "HTP1";
        public const byte SupportedVersion = 1;
        public const int MaxTokenLength = 39;

        private const int PayloadByteLength = 8;
        private const int SigByteLength = 5; // 40 bits -> 8 Base32 chars
        private const int PayloadBase32Length = 13;
        private const int SigBase32Length = 8;

        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        private static readonly Dictionary<string, uint> CampaignTagToCode = new(StringComparer.OrdinalIgnoreCase)
        {
            ["COLORING_BOOK_1"] = 0x00000001u,
            ["LAUNCH_SHADER_1"] = 0x00000002u,
            ["AGENT_DUEL_ZINE_1"] = 0x00000003u,
            ["FOUNDING_AGENT_1"] = 0x00000004u
        };

        private static readonly Dictionary<uint, string> CodeToCampaignTag = BuildReverseCampaignMap();
        private readonly byte[] _secret;

        public BootKeyValidator(byte[] hmacSecret)
        {
            if (hmacSecret is null || hmacSecret.Length == 0)
                throw new ArgumentException("HMAC secret must be non-empty.", nameof(hmacSecret));

            _secret = (byte[])hmacSecret.Clone();
        }

        public BootKeyValidator(string utf8Secret)
            : this(Encoding.UTF8.GetBytes(utf8Secret ?? throw new ArgumentNullException(nameof(utf8Secret))))
        {
        }

        public string Mint(BootKeyEntitlementType type, ushort itemId, string campaignTag, byte version = SupportedVersion)
        {
            if (!CampaignTagToCode.TryGetValue(campaignTag, out uint campaignCode))
                throw new ArgumentException($"Unknown campaign tag '{campaignTag}'.", nameof(campaignTag));

            Span<byte> payload = stackalloc byte[PayloadByteLength];
            payload[0] = version;
            payload[1] = (byte)type;
            BinaryPrimitives.WriteUInt16BigEndian(payload.Slice(2, 2), itemId);
            BinaryPrimitives.WriteUInt32BigEndian(payload.Slice(4, 4), campaignCode);

            Span<byte> sig = stackalloc byte[SigByteLength];
            ComputeTruncatedHmac(payload, sig);

            string token = $"{TokenPrefix}-{Base32Encode(payload)}-{Base32Encode(sig)}";
            if (token.Length > MaxTokenLength)
                throw new InvalidOperationException($"Generated token length {token.Length} exceeds limit {MaxTokenLength}.");
            return token;
        }

        public BootKeyValidationResult Verify(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return new(false, "EMPTY_TOKEN", null);

            string normalized = token.Trim().ToUpperInvariant().Replace(" ", string.Empty);
            if (normalized.Length > MaxTokenLength)
                return new(false, "TOKEN_TOO_LONG", null);

            string[] parts = normalized.Split('-');
            if (parts.Length != 3 || !string.Equals(parts[0], TokenPrefix, StringComparison.Ordinal))
                return new(false, "INVALID_FORMAT", null);

            if (parts[1].Length != PayloadBase32Length || parts[2].Length != SigBase32Length)
                return new(false, "INVALID_LENGTH", null);

            byte[]? payload = Base32Decode(parts[1], PayloadByteLength);
            byte[]? providedSig = Base32Decode(parts[2], SigByteLength);
            if (payload is null || providedSig is null)
                return new(false, "INVALID_BASE32", null);

            Span<byte> expectedSig = stackalloc byte[SigByteLength];
            ComputeTruncatedHmac(payload, expectedSig);

            // Constant-time comparison prevents timing side-channel leaks.
            if (!CryptographicOperations.FixedTimeEquals(providedSig, expectedSig))
                return new(false, "SIGNATURE_MISMATCH", null);

            byte version = payload[0];
            if (version != SupportedVersion)
                return new(false, "UNSUPPORTED_VERSION", null);

            byte rawType = payload[1];
            if (!Enum.IsDefined(typeof(BootKeyEntitlementType), rawType))
                return new(false, "UNKNOWN_ENTITLEMENT_TYPE", null);

            ushort itemId = BinaryPrimitives.ReadUInt16BigEndian(payload.AsSpan(2, 2));
            uint campaignCode = BinaryPrimitives.ReadUInt32BigEndian(payload.AsSpan(4, 4));
            if (!CodeToCampaignTag.TryGetValue(campaignCode, out string? campaignTag))
                return new(false, "UNKNOWN_CAMPAIGN_TAG", null);

            var entitlement = new BootKeyEntitlement(
                Version: version,
                EntitlementType: (BootKeyEntitlementType)rawType,
                ItemId: itemId,
                CampaignCode: campaignCode,
                CampaignTag: campaignTag);

            return new(true, "OK", entitlement);
        }

        private void ComputeTruncatedHmac(ReadOnlySpan<byte> payload, Span<byte> destination5Bytes)
        {
            byte[] prefix = Encoding.ASCII.GetBytes($"{TokenPrefix}|");
            byte[] macInput = new byte[prefix.Length + payload.Length];
            prefix.CopyTo(macInput, 0);
            payload.CopyTo(macInput.AsSpan(prefix.Length));

            byte[] fullHash = HMACSHA256.HashData(_secret, macInput);
            fullHash.AsSpan(0, SigByteLength).CopyTo(destination5Bytes);
        }

        private static string Base32Encode(ReadOnlySpan<byte> data)
        {
            var sb = new StringBuilder((data.Length * 8 + 4) / 5);
            int buffer = 0;
            int bitsLeft = 0;
            foreach (byte b in data)
            {
                buffer = (buffer << 8) | b;
                bitsLeft += 8;
                while (bitsLeft >= 5)
                {
                    bitsLeft -= 5;
                    sb.Append(Base32Alphabet[(buffer >> bitsLeft) & 0x1F]);
                }
            }
            if (bitsLeft > 0)
            {
                sb.Append(Base32Alphabet[(buffer << (5 - bitsLeft)) & 0x1F]);
            }
            return sb.ToString();
        }

        private static byte[]? Base32Decode(string input, int expectedByteLength)
        {
            var output = new List<byte>(expectedByteLength);
            int buffer = 0;
            int bitsLeft = 0;
            foreach (char c in input)
            {
                int val = Base32Alphabet.IndexOf(c);
                if (val < 0)
                    return null;

                buffer = (buffer << 5) | val;
                bitsLeft += 5;
                if (bitsLeft >= 8)
                {
                    bitsLeft -= 8;
                    output.Add((byte)((buffer >> bitsLeft) & 0xFF));
                }
            }
            return output.Count == expectedByteLength ? output.ToArray() : null;
        }

        private static Dictionary<uint, string> BuildReverseCampaignMap()
        {
            var map = new Dictionary<uint, string>(CampaignTagToCode.Count);
            foreach (var kvp in CampaignTagToCode)
                map[kvp.Value] = kvp.Key;
            return map;
        }
    }
}
