#!/usr/bin/env python3
"""Deterministic Boot Key minter for CelestialHearts2 (zero external dependencies).

Token format (< 40 chars, human-typeable / QR-friendly):
    HTP1-<PAYLOAD_BASE32>-<SIG_TRUNC8>

Binary payload layout (8 bytes, big-endian):
    Offset 0: uint8  version           (0x01)
    Offset 1: uint8  entitlement_type  (1=SKIN, 2=SHADER, 3=CHASSIS)
    Offset 2: uint16 item_id           (big-endian, 0..65535)
    Offset 4: uint32 campaign_code     (big-endian mapped tag id)

Payload Base32 length: ceil(8 * 8 / 5) = 13 chars (RFC 4648 unpadded uppercase)
Signature: HMAC-SHA256(secret, b"HTP1|" + payload_bytes)[:5] -> 40 bits -> 8 Base32 chars
Total token length: 4 ("HTP1") + 1 ("-") + 13 + 1 ("-") + 8 = 27 characters.
"""

from __future__ import annotations

import argparse
import base64
import hashlib
import hmac
import struct
import sys

TOKEN_PREFIX = "HTP1"
TOKEN_VERSION = 1

ENTITLEMENT_TYPES = {
    "SKIN": 1,
    "SHADER": 2,
    "CHASSIS": 3,
}

# Fixed 32-bit campaign tag registry (keeps payload compact at 8 bytes / 27-char total key).
CAMPAIGN_TAGS = {
    "COLORING_BOOK_1": 0x00000001,
    "LAUNCH_SHADER_1": 0x00000002,
    "AGENT_DUEL_ZINE_1": 0x00000003,
    "FOUNDING_AGENT_1": 0x00000004,
}


def b32_encode_unpadded(data: bytes) -> str:
    return base64.b32encode(data).decode("ascii").rstrip("=")


def mint_boot_key(
    secret: bytes,
    entitlement_type: str,
    item_id: int,
    campaign_tag: str,
    version: int = TOKEN_VERSION,
) -> str:
    ent_name = entitlement_type.upper()
    if ent_name not in ENTITLEMENT_TYPES:
        raise ValueError(f"Unknown entitlement_type '{entitlement_type}'. Valid: {sorted(ENTITLEMENT_TYPES)}")

    camp_name = campaign_tag.upper()
    if camp_name not in CAMPAIGN_TAGS:
        raise ValueError(f"Unknown campaign_tag '{campaign_tag}'. Valid: {sorted(CAMPAIGN_TAGS)}")

    if not (0 <= item_id <= 0xFFFF):
        raise ValueError(f"item_id must be uint16 (0..65535), got {item_id}")

    if not (0 <= version <= 0xFF):
        raise ValueError(f"version must be uint8 (0..255), got {version}")

    payload = struct.pack(
        ">BBHI",
        version,
        ENTITLEMENT_TYPES[ent_name],
        item_id,
        CAMPAIGN_TAGS[camp_name],
    )
    mac_input = f"{TOKEN_PREFIX}|".encode("ascii") + payload
    digest = hmac.new(secret, mac_input, hashlib.sha256).digest()
    sig_trunc5 = digest[:5]  # 40 bits -> exactly 8 Base32 chars

    payload_b32 = b32_encode_unpadded(payload)
    sig_b32 = b32_encode_unpadded(sig_trunc5)
    token = f"{TOKEN_PREFIX}-{payload_b32}-{sig_b32}"
    assert len(token) < 40, f"Token exceeded 40-char limit: {len(token)}"
    return token


def verify_boot_key(secret: bytes, token: str) -> tuple[bool, str, dict | None]:
    normalized = token.strip().upper().replace(" ", "")
    parts = normalized.split("-")
    if len(parts) != 3 or parts[0] != TOKEN_PREFIX:
        return False, "INVALID_FORMAT", None

    payload_b32, sig_b32 = parts[1], parts[2]
    if len(payload_b32) != 13 or len(sig_b32) != 8:
        return False, "INVALID_LENGTH", None

    try:
        # Add RFC 4648 padding back for strict decoding
        pad_p = "=" * ((8 - (len(payload_b32) % 8)) % 8)
        payload = base64.b32decode(payload_b32 + pad_p, casefold=False)
        sig_bytes = base64.b32decode(sig_b32, casefold=False)
    except Exception:
        return False, "INVALID_BASE32", None

    if len(payload) != 8 or len(sig_bytes) != 5:
        return False, "INVALID_BYTE_LENGTH", None

    mac_input = f"{TOKEN_PREFIX}|".encode("ascii") + payload
    expected = hmac.new(secret, mac_input, hashlib.sha256).digest()[:5]
    if not hmac.compare_digest(sig_bytes, expected):
        return False, "SIGNATURE_MISMATCH", None

    version, ent_id, item_id, camp_id = struct.unpack(">BBHI", payload)
    inv_ent = {v: k for k, v in ENTITLEMENT_TYPES.items()}
    inv_camp = {v: k for k, v in CAMPAIGN_TAGS.items()}

    if version != TOKEN_VERSION:
        return False, "UNSUPPORTED_VERSION", None
    if ent_id not in inv_ent:
        return False, "UNKNOWN_ENTITLEMENT_TYPE", None
    if camp_id not in inv_camp:
        return False, "UNKNOWN_CAMPAIGN_TAG", None

    return True, "OK", {
        "version": version,
        "entitlement_type": inv_ent[ent_id],
        "item_id": item_id,
        "campaign_tag": inv_camp[camp_id],
        "payload_hex": payload.hex().upper(),
        "sig_hex": sig_bytes.hex().upper(),
    }


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Mint or verify CelestialHearts2 offline Boot Keys.")
    sub = parser.add_subparsers(dest="cmd", required=True)

    p_mint = sub.add_parser("mint", help="Mint a deterministic Boot Key")
    p_mint.add_argument("--secret", required=True, help="UTF-8 HMAC secret key (use env var in production)")
    p_mint.add_argument("--type", required=True, choices=sorted(ENTITLEMENT_TYPES.keys()))
    p_mint.add_argument("--item-id", required=True, type=int, help="Unsigned 16-bit item ID (0..65535)")
    p_mint.add_argument("--campaign", required=True, choices=sorted(CAMPAIGN_TAGS.keys()))
    p_mint.add_argument("--version", type=int, default=TOKEN_VERSION)

    p_verify = sub.add_parser("verify", help="Verify a Boot Key")
    p_verify.add_argument("--secret", required=True)
    p_verify.add_argument("--token", required=True)

    args = parser.parse_args(argv)
    secret_bytes = args.secret.encode("utf-8")

    if args.cmd == "mint":
        key = mint_boot_key(secret_bytes, args.type, args.item_id, args.campaign, args.version)
        print(key)
        return 0

    ok, code, info = verify_boot_key(secret_bytes, args.token)
    if ok:
        print(f"VALID ({code}): {info}")
        return 0
    print(f"INVALID ({code})", file=sys.stderr)
    return 1


if __name__ == "__main__":
    raise SystemExit(main())