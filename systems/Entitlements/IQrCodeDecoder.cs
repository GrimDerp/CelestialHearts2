using Godot;

namespace CelestialHearts2.Entitlements;

public readonly record struct QrDecodeResult(bool Success, string Payload, string Reason);

/// <summary>
/// Zero-dependency contract for offline QR / blank_agent_template_card decoding.
/// Plug in an external decoder backend later without changing ShipBayScene's import pipeline.
/// </summary>
public interface IQrCodeDecoder
{
	QrDecodeResult DecodeImage(Image image);
}

/// <summary>
/// Safe zero-dependency stub reporting clearly that no offline QR backend is attached yet.
/// Manual Boot Key / ShipAI JSON paste continues to work normally.
/// </summary>
public sealed class StubQrCodeDecoder : IQrCodeDecoder
{
	public QrDecodeResult DecodeImage(Image image)
	{
		if (image == null || image.IsEmpty())
			return new QrDecodeResult(false, string.Empty, "EMPTY_IMAGE: Could not read image pixels.");

		return new QrDecodeResult(
			false,
			string.Empty,
			"QR_BACKEND_NOT_CONFIGURED: Card preview loaded; paste the HTP1 Boot Key or ShipAI JSON manually.");
	}
}
