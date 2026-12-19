using ACadSharp.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.Internal;

public class CadObjectMapTests
{
	[Fact]
	public void AddTwiceTest()
	{
		CadObjectMap map = new CadObjectMap();
		map.Add(5, new Line());

		Assert.Throws<ArgumentException>(() => map.Add(5, new Line()));
		Assert.Equal(1, map.Count);
	}

	[Fact]
	public void ClearTest()
	{
		CadObjectMap map = new CadObjectMap();
		for (ulong handle = 0; handle < 5000; handle++)
		{
			map.Add(handle, new Line());
		}

		map.Clear();

		Assert.Equal(0, map.Count);
		Assert.Empty(map.Values);
		Assert.False(map.ContainsKey(3));

		Line line = new Line();
		map.Add(3, line);

		Assert.Same(line, map.Values.Single());
	}

	[Fact]
	public void EnumerationStopsWhenChangedTest()
	{
		CadObjectMap map = new CadObjectMap();
		map.Add(1, new Line());
		map.Add(2, new Line());

		Assert.Throws<InvalidOperationException>(() =>
		{
			foreach (IHandledCadObject item in map.Values)
			{
				map.Remove(2);
			}
		});
	}

	[Theory]
	[InlineData(1)]
	[InlineData(2)]
	[InlineData(3)]
	public void SameAsDictionaryTest(int seed)
	{
		//Lookups, count and the order of the values after additions and removals, more objects than one block holds
		Random random = new Random(seed);
		Dictionary<ulong, IHandledCadObject> expected = new Dictionary<ulong, IHandledCadObject>();
		CadObjectMap map = new CadObjectMap();

		for (int i = 0; i < 20000; i++)
		{
			ulong handle = (ulong)random.Next(0, 9000);
			if (i % 4000 == 3999)
			{
				//Handles above the 32 bits too
				handle |= 1UL << 40;
			}

			switch (random.Next(0, 3))
			{
				case 0:
					Assert.Equal(expected.Remove(handle), map.Remove(handle));
					break;
				default:
					if (expected.ContainsKey(handle))
					{
						Assert.True(map.ContainsKey(handle));
						Assert.True(map.TryGetValue(handle, out IHandledCadObject found));
						Assert.Same(expected[handle], found);
					}
					else
					{
						Assert.False(map.ContainsKey(handle));
						Assert.False(map.TryGetValue(handle, out _));

						Line line = new Line();
						expected.Add(handle, line);
						map.Add(handle, line);
					}
					break;
			}

			Assert.Equal(expected.Count, map.Count);
		}

		Assert.True(expected.Values.SequenceEqual(map.Values));
	}
}
