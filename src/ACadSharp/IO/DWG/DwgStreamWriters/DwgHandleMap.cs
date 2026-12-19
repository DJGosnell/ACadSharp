using System;

namespace ACadSharp.IO.DWG;

/// <summary>
/// The offset in the objects section of each object written, by handle.
/// </summary>
/// <remarks>
/// Two arrays that are sorted by handle once, when the handles section is written. A handle added twice is reported
/// by <see cref="Sort"/>.
/// </remarks>
internal sealed class DwgHandleMap
{
	/// <summary>
	/// Number of objects added.
	/// </summary>
	public int Count { get; private set; }

	private ulong[] _handles;

	private long[] _offsets;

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
	/// Orders the objects by handle.
	/// </summary>
	/// <exception cref="ArgumentException">A handle was added more than once.</exception>
	public void Sort()
	{
		Array.Sort(this._handles, this._offsets, 0, this.Count);

		for (int i = 1; i < this.Count; i++)
		{
			if (this._handles[i] == this._handles[i - 1])
			{
				throw new ArgumentException($"An item with the same key has already been added. Key: {this._handles[i]}");
			}
		}
	}
}
