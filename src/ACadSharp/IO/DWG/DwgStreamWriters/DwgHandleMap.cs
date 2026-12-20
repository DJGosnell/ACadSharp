using System;
using System.Collections.Generic;

namespace ACadSharp.IO.DWG;

/// <summary>
/// The offset in the objects section of each object written, by handle.
/// </summary>
/// <remarks>
/// Two arrays that are sorted by handle once, when the handles section is written. A handle added more than once keeps
/// the offset of the first object written with it; <see cref="Sort"/> returns those handles.
/// </remarks>
internal sealed class DwgHandleMap
{
	/// <summary>
	/// Number of objects added.
	/// </summary>
	public int Count { get; private set; }

	private ulong[] _handles;

	private long[] _offsets;

	private bool _sorted;

	/// <param name="capacity">Number of objects expected; more can be added.</param>
	public DwgHandleMap(int capacity = 0)
	{
		this._handles = new ulong[Math.Max(capacity, 4)];
		this._offsets = new long[this._handles.Length];
	}

	/// <summary>
	/// Adds the offset of an object.
	/// </summary>
	public void Add(ulong handle, long offset)
	{
		if (this.Count == this._handles.Length)
		{
			int size = this._handles.Length * 2;
			Array.Resize(ref this._handles, size);
			Array.Resize(ref this._offsets, size);
		}

		this._handles[this.Count] = handle;
		this._offsets[this.Count] = offset;
		this.Count++;
		this._sorted = false;
	}

	/// <summary>
	/// Gets the handle at a place, ascending after <see cref="Sort"/>.
	/// </summary>
	public ulong GetHandle(int index)
	{
		return this._handles[index];
	}

	/// <summary>
	/// Gets the offset of the object whose handle is at a place.
	/// </summary>
	public long GetOffset(int index)
	{
		return this._offsets[index];
	}

	/// <summary>
	/// Orders the objects by handle and keeps one entry per handle: the offset of the first object written with it
	/// (the lowest offset).
	/// </summary>
	/// <returns>The handles that were added more than once, ascending; empty when every handle is unique or the map
	/// is sorted already.</returns>
	public IReadOnlyList<ulong> Sort()
	{
		if (this._sorted)
		{
			return Array.Empty<ulong>();
		}

		this._sorted = true;
		Array.Sort(this._handles, this._offsets, 0, this.Count);

		List<ulong> duplicates = null;
		int count = 0;
		for (int i = 0; i < this.Count; i++)
		{
			if (count > 0 && this._handles[i] == this._handles[count - 1])
			{
				this._offsets[count - 1] = Math.Min(this._offsets[count - 1], this._offsets[i]);

				duplicates ??= new List<ulong>();
				if (duplicates.Count == 0 || duplicates[duplicates.Count - 1] != this._handles[i])
				{
					duplicates.Add(this._handles[i]);
				}

				continue;
			}

			this._handles[count] = this._handles[i];
			this._offsets[count] = this._offsets[i];
			count++;
		}

		this.Count = count;

		return (IReadOnlyList<ulong>)duplicates ?? Array.Empty<ulong>();
	}
}
