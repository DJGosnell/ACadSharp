using System;
using System.Collections.Generic;

namespace ACadSharp;

/// <summary>
/// The objects of a document by handle.
/// </summary>
/// <remarks>
/// Behaves as a <see cref="Dictionary{TKey, TValue}"/>, the order of <see cref="Values"/> included: the objects in the
/// order they were added, an object added after a removal taking the place freed last. The entries are held in blocks
/// of a fixed size once the first block is full, so a document that grows does not copy the entries it holds.
/// </remarks>
internal sealed class CadObjectMap
{
	/// <summary>
	/// Number of objects.
	/// </summary>
	public int Count { get { return this._used - this._freeCount; } }

	/// <summary>
	/// The objects, in the order of a <see cref="Dictionary{TKey, TValue}"/>.
	/// </summary>
	public IEnumerable<IHandledCadObject> Values
	{
		get
		{
			int version = this._version;
			for (int i = 0; i < this._used; i++)
			{
				Entry entry = this.at(i);
				if (entry.Next >= -1)
				{
					yield return entry.Value;

					if (version != this._version)
					{
						throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
					}
				}
			}
		}
	}

	private const int _blockShift = 11;

	private const int _blockSize = 1 << _blockShift;

	private const int _startOfFreeList = -3;

	//Place of the first entry of each chain plus 1, 0 when the chain is empty
	private int[] _buckets = new int[16];

	private Entry[] _first = new Entry[16];

	private int _freeCount;

	private int _freeList = -1;

	private List<Entry[]> _more;

	private int _used;

	private int _version;

	/// <summary>
	/// Adds an object.
	/// </summary>
	/// <exception cref="ArgumentException">The handle is in the map.</exception>
	public void Add(ulong handle, IHandledCadObject value)
	{
		if (this.find(handle) >= 0)
		{
			throw new ArgumentException($"An item with the same key has already been added. Key: {handle}");
		}

		int index;
		if (this._freeCount > 0)
		{
			index = this._freeList;
			this._freeList = _startOfFreeList - this.at(index).Next;
			this._freeCount--;
		}
		else
		{
			if (this._used == this._buckets.Length)
			{
				this.resize();
			}

			index = this._used++;
			this.ensureBlock(index);
		}

		ref int bucket = ref this._buckets[bucketOf(handle, this._buckets.Length)];
		ref Entry entry = ref this.at(index);
		entry.Handle = handle;
		entry.Value = value;
		entry.Next = bucket - 1;
		bucket = index + 1;
		this._version++;
	}

	/// <summary>
	/// Removes every object.
	/// </summary>
	public void Clear()
	{
		if (this._used > 0)
		{
			Array.Clear(this._buckets, 0, this._buckets.Length);
			this._first = new Entry[16];
			this._more = null;
			this._used = 0;
			this._freeList = -1;
			this._freeCount = 0;
		}

		this._version++;
	}

	/// <summary>
	/// True when an object has the handle.
	/// </summary>
	public bool ContainsKey(ulong handle)
	{
		return this.find(handle) >= 0;
	}

	/// <summary>
	/// Removes the object with a handle.
	/// </summary>
	/// <returns>False when no object has the handle.</returns>
	public bool Remove(ulong handle)
	{
		ref int bucket = ref this._buckets[bucketOf(handle, this._buckets.Length)];
		int last = -1;
		int i = bucket - 1;
		while (i >= 0)
		{
			ref Entry entry = ref this.at(i);
			if (entry.Handle == handle)
			{
				if (last < 0)
				{
					bucket = entry.Next + 1;
				}
				else
				{
					this.at(last).Next = entry.Next;
				}

				entry.Next = _startOfFreeList - this._freeList;
				entry.Handle = 0;
				entry.Value = null;
				this._freeList = i;
				this._freeCount++;
				this._version++;
				return true;
			}

			last = i;
			i = entry.Next;
		}

		return false;
	}

	/// <summary>
	/// Gets the object with a handle.
	/// </summary>
	public bool TryGetValue(ulong handle, out IHandledCadObject value)
	{
		int index = this.find(handle);
		if (index >= 0)
		{
			value = this.at(index).Value;
			return true;
		}

		value = null;
		return false;
	}

	private static int bucketOf(ulong handle, int buckets)
	{
		//The number of buckets is a power of 2; the handles of a document are mostly consecutive
		return (int)((handle ^ (handle >> 32)) & (ulong)(buckets - 1));
	}

	private ref Entry at(int index)
	{
		if (index < _blockSize)
		{
			return ref this._first[index];
		}

		return ref this._more[(index >> _blockShift) - 1][index & (_blockSize - 1)];
	}

	private void ensureBlock(int index)
	{
		if (index < _blockSize)
		{
			if (index == this._first.Length)
			{
				Array.Resize(ref this._first, this._first.Length * 2);
			}
		}
		else if ((index & (_blockSize - 1)) == 0)
		{
			this._more ??= new List<Entry[]>();
			this._more.Add(new Entry[_blockSize]);
		}
	}

	private int find(ulong handle)
	{
		int i = this._buckets[bucketOf(handle, this._buckets.Length)] - 1;
		while (i >= 0)
		{
			ref Entry entry = ref this.at(i);
			if (entry.Handle == handle)
			{
				return i;
			}

			i = entry.Next;
		}

		return -1;
	}

	private void resize()
	{
		int[] buckets = new int[this._buckets.Length * 2];
		for (int i = 0; i < this._used; i++)
		{
			ref Entry entry = ref this.at(i);
			if (entry.Next >= -1)
			{
				ref int bucket = ref buckets[bucketOf(entry.Handle, buckets.Length)];
				entry.Next = bucket - 1;
				bucket = i + 1;
			}
		}

		this._buckets = buckets;
	}

	private struct Entry
	{
		public ulong Handle;

		//The next entry of the chain, -1 at its end; at or below -2 when the place is free: the free place before it
		public int Next;

		public IHandledCadObject Value;
	}
}
