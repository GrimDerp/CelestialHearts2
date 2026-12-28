using Godot;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Result envelope returned by async Constellation requests.
/// </summary>
public readonly struct ConstellationResult<T>
{
	public bool Ok { get; }
	public T Value { get; }
	public bool TimedOut { get; }
	public string Error { get; }

	private ConstellationResult(bool ok, T value, bool timedOut, string error)
	{
		Ok = ok;
		Value = value;
		TimedOut = timedOut;
		Error = error ?? string.Empty;
	}

	public static ConstellationResult<T> Success(T value) => new(true, value, false, string.Empty);
	public static ConstellationResult<T> Timeout(string topic, int timeoutMs) =>
		new(false, default, true, $"Constellation request '{topic}' timed out after {timeoutMs}ms.");
	public static ConstellationResult<T> Failure(string error) => new(false, default, false, error);
}

/// <summary>
/// Metadata entry describing a registered Constellation capability.
/// </summary>
public sealed record ConstellationCapability(
	string Topic,
	string Owner,
	string Description,
	bool IsAsync,
	Type RequestType,
	Type ResponseType
);

/// <summary>
/// Request-response command bus (the "ask a system, wait for an answer" half
/// of the universal bus pair). StarLight covers fire-and-forget events; this one
/// routes queries like "give me zone X's seed state" without callers knowing
/// who owns the data. Supports typed sync/async handlers with timeouts,
/// GDScript/Variant interop, and a live capability registry.
/// </summary>
public partial class Constellation : Node
{
	public const int DefaultTimeoutMs = 2000;

	// Standard capability topics wired at startup.
	public const string TopicZoneCurrent = "zone.current";
	public const string TopicZoneFind = "zone.find";
	public const string TopicZoneList = "zone.list";
	public const string TopicFlagGet = "flag.get";
	public const string TopicFlagHas = "flag.has";
	public const string TopicFlagSet = "flag.set";
	public const string TopicFlagContext = "flag.context";
	public const string TopicSheetStat = "sheet.stat";
	public const string TopicSheetTags = "sheet.tags";
	public const string TopicSheetAbilities = "sheet.abilities";
	public const string TopicSaveExists = "save.exists";
	public const string TopicSaveShipCodenameGet = "save.ship_codename.get";
	public const string TopicSaveShipCodenameSet = "save.ship_codename.set";
	public const string TopicSaveBootKeysGet = "save.boot_keys.get";
	public const string TopicSaveBootKeysAdd = "save.boot_keys.add";
	public const string TopicSettingsSnapshot = "settings.snapshot";
	public const string TopicSceneCurrent = "scene.current";

	private static Constellation _instance;

	private readonly Dictionary<string, Delegate> _syncHandlers = new();
	private readonly Dictionary<string, Func<object, CancellationToken, Task<object>>> _asyncHandlers = new();
	private readonly Dictionary<string, Callable> _variantHandlers = new();
	private readonly Dictionary<string, ConstellationCapability> _capabilities = new();

	public static Constellation Instance =>
		_instance ?? (Engine.GetMainLoop() as SceneTree)?.Root?.GetNodeOrNull<Constellation>("Constellation");

	public override void _Ready()
	{
		_instance = this;
	}

	public override void _ExitTree()
	{
		if (_instance == this)
		{
			_syncHandlers.Clear();
			_asyncHandlers.Clear();
			_variantHandlers.Clear();
			_capabilities.Clear();
			_instance = null;
		}
	}

	// ------------------------------------------------------------------
	// Registration (Sync, Async, Variant)
	// ------------------------------------------------------------------

	public void RegisterHandler<TRequest, TResponse>(
		string topic,
		Func<TRequest, TResponse> handler,
		string description = "",
		string owner = "")
	{
		if (string.IsNullOrEmpty(topic) || handler == null)
			return;

		_syncHandlers[topic] = handler;
		_asyncHandlers.Remove(topic);
		_capabilities[topic] = new ConstellationCapability(
			topic, owner, description, false, typeof(TRequest), typeof(TResponse));
	}

	public void RegisterHandler<TResponse>(
		string topic,
		Func<TResponse> handler,
		string description = "",
		string owner = "")
	{
		if (string.IsNullOrEmpty(topic) || handler == null)
			return;

		RegisterHandler<object, TResponse>(topic, _ => handler(), description, owner);
	}

	public void RegisterAsyncHandler<TRequest, TResponse>(
		string topic,
		Func<TRequest, CancellationToken, Task<TResponse>> handler,
		string description = "",
		string owner = "")
	{
		if (string.IsNullOrEmpty(topic) || handler == null)
			return;

		_asyncHandlers[topic] = async (req, ct) =>
		{
			TRequest typed = req is TRequest cast ? cast : default;
			TResponse res = await handler(typed, ct);
			return res;
		};
		_syncHandlers.Remove(topic);
		_capabilities[topic] = new ConstellationCapability(
			topic, owner, description, true, typeof(TRequest), typeof(TResponse));
	}

	public void RegisterAsyncHandler<TResponse>(
		string topic,
		Func<CancellationToken, Task<TResponse>> handler,
		string description = "",
		string owner = "")
	{
		if (string.IsNullOrEmpty(topic) || handler == null)
			return;

		RegisterAsyncHandler<object, TResponse>(topic, (_, ct) => handler(ct), description, owner);
	}

	public void RegisterVariantHandler(
		string topic,
		Callable handler,
		string description = "",
		string owner = "")
	{
		if (string.IsNullOrEmpty(topic))
			return;

		_variantHandlers[topic] = handler;
		_capabilities[topic] = new ConstellationCapability(
			topic, owner, description, false, typeof(Variant), typeof(Variant));
	}

	public bool UnregisterHandler(string topic)
	{
		if (string.IsNullOrEmpty(topic))
			return false;

		bool removed = _syncHandlers.Remove(topic);
		removed |= _asyncHandlers.Remove(topic);
		removed |= _variantHandlers.Remove(topic);
		removed |= _capabilities.Remove(topic);
		return removed;
	}

	// ------------------------------------------------------------------
	// Sync Request-Response
	// ------------------------------------------------------------------

	public bool TryRequest<TRequest, TResponse>(string topic, TRequest request, out TResponse response)
	{
		response = default;
		if (string.IsNullOrEmpty(topic) || !_syncHandlers.TryGetValue(topic, out var del))
			return false;

		if (del is Func<TRequest, TResponse> exact)
		{
			response = exact(request);
			return true;
		}

		if (del is Func<object, TResponse> untyped)
		{
			response = untyped(request);
			return true;
		}

		try
		{
			object raw = del.DynamicInvoke(request);
			if (raw is TResponse cast)
			{
				response = cast;
				return true;
			}
		}
		catch (Exception ex)
		{
			GD.PushError($"Constellation: Sync handler error on '{topic}': {ex.Message}");
		}

		return false;
	}

	public bool TryRequest<TResponse>(string topic, out TResponse response) =>
		TryRequest<object, TResponse>(topic, null, out response);

	public TResponse Request<TRequest, TResponse>(string topic, TRequest request, TResponse fallback = default) =>
		TryRequest(topic, request, out TResponse response) ? response : fallback;

	public TResponse Request<TResponse>(string topic, TResponse fallback = default) =>
		TryRequest<object, TResponse>(topic, null, out TResponse response) ? response : fallback;

	// ------------------------------------------------------------------
	// Async Request-Response (with timeout)
	// ------------------------------------------------------------------

	public async Task<ConstellationResult<TResponse>> RequestAsync<TRequest, TResponse>(
		string topic,
		TRequest request,
		int timeoutMs = DefaultTimeoutMs,
		CancellationToken externalToken = default)
	{
		if (string.IsNullOrEmpty(topic))
			return ConstellationResult<TResponse>.Failure("Topic cannot be empty.");

		if (!_asyncHandlers.TryGetValue(topic, out var asyncHandler))
		{
			if (TryRequest(topic, request, out TResponse syncResponse))
				return ConstellationResult<TResponse>.Success(syncResponse);

			return ConstellationResult<TResponse>.Failure($"No handler registered for '{topic}'.");
		}

		using var timeoutCts = timeoutMs > 0 ? new CancellationTokenSource(timeoutMs) : new CancellationTokenSource();
		using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(timeoutCts.Token, externalToken);

		Task<object> callTask = asyncHandler(request, linkedCts.Token);
		Task delayTask = timeoutMs > 0 ? Task.Delay(timeoutMs, linkedCts.Token) : Task.Delay(Timeout.Infinite, linkedCts.Token);

		Task completed = await Task.WhenAny(callTask, delayTask);
		if (completed != callTask)
		{
			linkedCts.Cancel();
			return externalToken.IsCancellationRequested
				? ConstellationResult<TResponse>.Failure($"Constellation request '{topic}' was cancelled.")
				: ConstellationResult<TResponse>.Timeout(topic, timeoutMs);
		}

		linkedCts.Cancel();
		try
		{
			object result = await callTask;
			return result is TResponse typed
				? ConstellationResult<TResponse>.Success(typed)
				: ConstellationResult<TResponse>.Success(default);
		}
		catch (OperationCanceledException)
		{
			return ConstellationResult<TResponse>.Failure($"Constellation request '{topic}' was cancelled.");
		}
		catch (Exception ex)
		{
			GD.PushError($"Constellation: Async handler error on '{topic}': {ex.Message}");
			return ConstellationResult<TResponse>.Failure(ex.Message);
		}
	}

	public Task<ConstellationResult<TResponse>> RequestAsync<TResponse>(
		string topic,
		int timeoutMs = DefaultTimeoutMs,
		CancellationToken externalToken = default) =>
		RequestAsync<object, TResponse>(topic, null, timeoutMs, externalToken);

	// ------------------------------------------------------------------
	// Variant / GDScript Interop
	// ------------------------------------------------------------------

	public Variant RequestVariant(string topic, Variant request = default)
	{
		if (string.IsNullOrEmpty(topic))
			return default;

		if (_variantHandlers.TryGetValue(topic, out var callable))
			return callable.Call(request);

		if (_syncHandlers.TryGetValue(topic, out var del))
		{
			try
			{
				object raw = del.DynamicInvoke(request);
				if (raw is Variant v)
					return v;
			}
			catch (Exception ex)
			{
				GD.PushError($"Constellation: Variant bridge error on '{topic}': {ex.Message}");
			}
		}

		return default;
	}

	// ------------------------------------------------------------------
	// Capability Registry
	// ------------------------------------------------------------------

	public bool HasCapability(string topic) => !string.IsNullOrEmpty(topic) && _capabilities.ContainsKey(topic);

	public ConstellationCapability GetCapability(string topic) =>
		!string.IsNullOrEmpty(topic) && _capabilities.TryGetValue(topic, out var cap) ? cap : null;

	public IReadOnlyCollection<ConstellationCapability> ListCapabilities() => _capabilities.Values;
}
