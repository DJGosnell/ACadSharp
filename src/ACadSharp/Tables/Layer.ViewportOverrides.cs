using ACadSharp.Entities;
using ACadSharp.Objects;
using ACadSharp.Types;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ACadSharp.Tables;

public partial class Layer
{
	/// <summary>
	/// Name of the extension dictionary record that holds the per-viewport color overrides of a layer.
	/// </summary>
	public const string ViewportColorOverrideRecordName = "ADSK_XREC_LAYER_COLOR_OVR";

	/// <summary>
	/// Name of the extension dictionary record that holds the per-viewport line type overrides of a layer.
	/// </summary>
	public const string ViewportLineTypeOverrideRecordName = "ADSK_XREC_LAYER_LINETYPE_OVR";

	/// <summary>
	/// Name of the extension dictionary record that holds the per-viewport line weight overrides of a layer.
	/// </summary>
	public const string ViewportLineWeightOverrideRecordName = "ADSK_XREC_LAYER_LINEWT_OVR";

	/// <summary>
	/// Name of the extension dictionary record that holds the per-viewport transparency overrides of a layer.
	/// </summary>
	public const string ViewportTransparencyOverrideRecordName = "ADSK_XREC_LAYER_ALPHA_OVR";

	private const int _colorCode = 420;

	private const int _lineTypeCode = 343;

	private const int _lineWeightCode = 91;

	private const int _transparencyCode = 440;

	private const int _viewportCode = 335;

	private static readonly (string Record, string Group, int Code)[] _overrideKinds =
	{
		(ViewportColorOverrideRecordName, "{ADSK_LYR_COLOR_OVERRIDE", _colorCode),
		(ViewportLineTypeOverrideRecordName, "{ADSK_LYR_LINETYPE_OVERRIDE", _lineTypeCode),
		(ViewportLineWeightOverrideRecordName, "{ADSK_LYR_LINEWT_OVERRIDE", _lineWeightCode),
		(ViewportTransparencyOverrideRecordName, "{ADSK_LYR_ALPHA_OVERRIDE", _transparencyCode),
	};

	/// <summary>
	/// Gets the properties this layer overrides in a viewport.
	/// </summary>
	/// <param name="viewport">The viewport.</param>
	/// <returns>The overrides, or <see langword="null"/> if the layer has none in <paramref name="viewport"/>.</returns>
	/// <remarks>
	/// The overrides are stored in the extension dictionary of the layer, in the XRecords
	/// <see cref="ViewportColorOverrideRecordName"/>, <see cref="ViewportLineTypeOverrideRecordName"/>,
	/// <see cref="ViewportLineWeightOverrideRecordName"/> and <see cref="ViewportTransparencyOverrideRecordName"/>.
	/// Each record holds, per viewport, a group 102 "{ADSK_LYR_..._OVERRIDE", the viewport (335), the value
	/// (420 raw color, 343 line type, 91 line weight, 440 transparency) and a closing 102 "}".
	/// The plot style override is not supported.
	/// </remarks>
	public LayerViewportOverride GetViewportOverride(Viewport viewport)
	{
		if (viewport == null)
		{
			throw new ArgumentNullException(nameof(viewport));
		}

		return this.GetViewportOverrides().FirstOrDefault(o => o.Viewport == viewport);
	}

	/// <summary>
	/// Gets the overrides of this layer in every viewport that has one, in the order the viewports first appear.
	/// </summary>
	/// <returns>One <see cref="LayerViewportOverride"/> per viewport; viewports that cannot be resolved are skipped.</returns>
	public IEnumerable<LayerViewportOverride> GetViewportOverrides()
	{
		List<LayerViewportOverride> result = new List<LayerViewportOverride>();
		CadDictionary dictionary = this.XDictionary;
		if (dictionary == null)
		{
			return result;
		}

		foreach ((string recordName, _, int code) in _overrideKinds)
		{
			if (!dictionary.TryGetEntry(recordName, out XRecord record) || record == null)
			{
				continue;
			}

			Viewport current = null;
			foreach (XRecord.Entry entry in record.Entries)
			{
				if (entry.Code == 102)
				{
					if (entry.Value is string text && text.StartsWith("}", StringComparison.Ordinal))
					{
						current = null;
					}
				}
				else if (entry.Code == _viewportCode)
				{
					current = entry.Value as Viewport;
				}
				else if (entry.Code == code && current != null)
				{
					LayerViewportOverride item = result.FirstOrDefault(o => o.Viewport == current);
					if (item == null)
					{
						item = new LayerViewportOverride(current);
						result.Add(item);
					}

					setOverrideValue(item, code, entry.Value);
				}
			}
		}

		return result.Where(o => !o.IsEmpty).ToList();
	}

	/// <summary>
	/// Removes every override of this layer in a viewport.
	/// </summary>
	/// <param name="viewport">The viewport.</param>
	/// <returns><see langword="true"/> if an override was removed.</returns>
	public bool RemoveViewportOverride(Viewport viewport)
	{
		if (viewport == null)
		{
			throw new ArgumentNullException(nameof(viewport));
		}

		return this.writeViewportOverride(viewport, null);
	}

	/// <summary>
	/// Sets the overrides of this layer in a viewport, replacing any it had there.
	/// </summary>
	/// <param name="value">The overrides; properties that are <see langword="null"/> are not overridden.
	/// An empty override removes the viewport's overrides.</param>
	/// <remarks>
	/// The extension dictionary of the layer is created when needed and a record is removed when it holds no
	/// viewport. The viewport and the line type must belong to the same document as the layer when it is written,
	/// otherwise they are written as null references.
	/// </remarks>
	/// <exception cref="ArgumentException">The color is by layer or by block, or the line weight is not an explicit
	/// weight or <see cref="LineWeightType.Default"/>.</exception>
	public void SetViewportOverride(LayerViewportOverride value)
	{
		if (value == null)
		{
			throw new ArgumentNullException(nameof(value));
		}

		if (value.Color is Color color && (color.IsByLayer || color.IsByBlock))
		{
			throw new ArgumentException("A viewport color override cannot be ByLayer or ByBlock.", nameof(value));
		}

		if (value.LineWeight is LineWeightType weight && weight < 0 && weight != LineWeightType.Default)
		{
			throw new ArgumentException("A viewport line weight override must be an explicit weight or Default.", nameof(value));
		}

		if (value.Transparency is Transparency transparency && (transparency.IsByLayer || transparency.IsByBlock))
		{
			throw new ArgumentException("A viewport transparency override cannot be ByLayer or ByBlock.", nameof(value));
		}

		this.writeViewportOverride(value.Viewport, value.IsEmpty ? null : value);
	}

	internal static int ToRawColor(Color color)
	{
		if (color.IsTrueColor)
		{
			return unchecked((int)0xC2000000) | (color.R << 16) | (color.G << 8) | color.B;
		}

		return unchecked((int)0xC3000000) | (color.Index & 0xFF);
	}

	internal static Color? FromRawColor(object value)
	{
		if (!tryGetInteger(value, out long raw))
		{
			return null;
		}

		switch ((raw >> 24) & 0xFF)
		{
			case 0xC2:
				return new Color((byte)((raw >> 16) & 0xFF), (byte)((raw >> 8) & 0xFF), (byte)(raw & 0xFF));
			case 0xC3:
				short index = (short)(raw & 0xFF);
				return index >= 1 && index <= 255 ? new Color(index) : null;
			default:
				return null;
		}
	}

	private static void setOverrideValue(LayerViewportOverride item, int code, object value)
	{
		switch (code)
		{
			case _colorCode:
				Color? color = FromRawColor(value);
				if (color != null)
				{
					item.Color = color;
				}
				break;
			case _lineTypeCode:
				if (value is LineType lineType)
				{
					item.LineType = lineType;
				}
				break;
			case _lineWeightCode:
				if (tryGetInteger(value, out long weight))
				{
					item.LineWeight = (LineWeightType)(short)weight;
				}
				break;
			case _transparencyCode:
				if (tryGetInteger(value, out long alpha))
				{
					Transparency transparency = Transparency.FromAlphaValue((int)alpha);
					if (!transparency.IsByLayer && !transparency.IsByBlock)
					{
						item.Transparency = transparency;
					}
				}
				break;
		}
	}

	private static bool tryGetInteger(object value, out long result)
	{
		switch (value)
		{
			case int i:
				result = i;
				return true;
			case long l:
				result = l;
				return true;
			case short s:
				result = s;
				return true;
			case uint u:
				result = u;
				return true;
			case ushort us:
				result = us;
				return true;
			case byte b:
				result = b;
				return true;
			default:
				result = 0;
				return false;
		}
	}

	private static bool isViewportEntry(XRecord.Entry entry, Viewport viewport)
	{
		if (entry.Code != _viewportCode)
		{
			return false;
		}

		if (ReferenceEquals(entry.Value, viewport))
		{
			return true;
		}

		return entry.Value is ulong handle && handle != 0 && handle == viewport.Handle;
	}

	private bool writeViewportOverride(Viewport viewport, LayerViewportOverride value)
	{
		bool removed = false;
		CadDictionary dictionary = this.XDictionary;
		if (dictionary == null && value == null)
		{
			return false;
		}

		foreach ((string recordName, string group, int code) in _overrideKinds)
		{
			object raw = null;
			if (value != null)
			{
				switch (code)
				{
					case _colorCode:
						raw = value.Color is Color color ? ToRawColor(color) : null;
						break;
					case _lineTypeCode:
						raw = value.LineType;
						break;
					case _lineWeightCode:
						raw = value.LineWeight is LineWeightType weight ? (int)(short)weight : null;
						break;
					case _transparencyCode:
						raw = value.Transparency is Transparency transparency ? Transparency.ToAlphaValue(transparency) : null;
						break;
				}
			}

			XRecord record = null;
			if (dictionary != null && dictionary.TryGetEntry(recordName, out XRecord found))
			{
				record = found;
			}

			List<(int Code, object Value)> kept = new List<(int Code, object Value)>();
			if (record != null)
			{
				foreach (List<XRecord.Entry> entries in groups(record.Entries))
				{
					if (entries.Any(e => isViewportEntry(e, viewport)))
					{
						removed = true;
						continue;
					}

					kept.AddRange(entries.Select(e => (e.Code, e.Value)));
				}
			}

			if (raw != null)
			{
				kept.Add((102, group));
				kept.Add((_viewportCode, viewport));
				kept.Add((code, raw));
				kept.Add((102, "}"));
			}

			if (kept.Count == 0)
			{
				if (record != null)
				{
					dictionary.Remove(recordName);
				}

				continue;
			}

			if (record == null)
			{
				dictionary ??= this.XDictionary ?? this.CreateExtendedDictionary();
				record = new XRecord(recordName);
				record.CloningFlags = DictionaryCloningFlags.KeepExisting;
				dictionary.Add(record);
			}

			record.Clear();
			foreach ((int entryCode, object entryValue) in kept)
			{
				record.CreateEntry(entryCode, entryValue);
			}
		}

		return removed;
	}

	/// <summary>
	/// The entries cut into groups, each from a 102 "{..." to the matching 102 "}"; an entry outside a group is a
	/// group of its own.
	/// </summary>
	private static List<List<XRecord.Entry>> groups(IEnumerable<XRecord.Entry> entries)
	{
		List<List<XRecord.Entry>> result = new List<List<XRecord.Entry>>();
		List<XRecord.Entry> open = null;
		foreach (XRecord.Entry entry in entries)
		{
			if (open == null)
			{
				open = new List<XRecord.Entry> { entry };
				if (!(entry.Code == 102 && entry.Value is string start && start.StartsWith("{", StringComparison.Ordinal)))
				{
					result.Add(open);
					open = null;
				}

				continue;
			}

			open.Add(entry);
			if (entry.Code == 102 && entry.Value is string end && end.StartsWith("}", StringComparison.Ordinal))
			{
				result.Add(open);
				open = null;
			}
		}

		if (open != null)
		{
			result.Add(open);
		}

		return result;
	}
}
