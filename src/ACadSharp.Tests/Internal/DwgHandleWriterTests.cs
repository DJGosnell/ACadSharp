using ACadSharp.IO.DWG;
using ACadSharp.IO.DWG.DwgStreamReaders;
using System.Collections.Generic;
using System.IO;
using Xunit;
using Xunit.Abstractions;

namespace ACadSharp.Tests.Internal;

public class DwgHandleWriterTests : DwgSectionWriterTestBase
{
	public DwgHandleWriterTests(ITestOutputHelper output) : base(output)
	{
	}

	[Theory]
	[MemberData(nameof(DwgVersions))]
	public void WriteTest(ACadVersion version)
	{
		MemoryStream stream = new MemoryStream();
		var imap = this.generateMap();

		DwgHandleMap handles = new DwgHandleMap();
		foreach (KeyValuePair<ulong, long> item in imap)
		{
			handles.Add(item.Key, item.Value);
		}

		DwgHandleWriter writer = new DwgHandleWriter(version, stream, handles);
		writer.Write();

		IDwgStreamReader sreader = DwgStreamReaderBase.GetStreamHandler(version, stream, resetPositon: true);
		DwgHandleReader reader = new DwgHandleReader(version, sreader);
		reader.OnNotification += this.onNotification;

		var outmap = reader.Read();

		foreach (KeyValuePair<ulong, long> item in outmap)
		{
			Assert.True(imap.ContainsKey(item.Key));
			Assert.Equal(item.Value, imap[item.Key]);
			Assert.Equal(0, 0);
		}

		Assert.Equal(imap.Count, outmap.Count);
	}

	[Fact]
	public void HandleAddedTwiceTest()
	{
		DwgHandleMap handles = new DwgHandleMap(2);
		handles.Add(7, 10);
		handles.Add(3, 20);
		handles.Add(7, 30);

		Assert.Equal(3, handles.Count);

		IReadOnlyList<ulong> duplicates = handles.Sort();

		Assert.Equal(new ulong[] { 7 }, duplicates);
		Assert.Equal(2, handles.Count);
		Assert.Equal(3uL, handles.GetHandle(0));
		Assert.Equal(20L, handles.GetOffset(0));
		Assert.Equal(7uL, handles.GetHandle(1));
		Assert.Equal(10L, handles.GetOffset(1));
		Assert.Empty(handles.Sort());
	}

	[Fact]
	public void HandleAddedTwiceKeepsTheFirstOffsetTest()
	{
		DwgHandleMap handles = new DwgHandleMap();
		handles.Add(5, 300);
		handles.Add(9, 100);
		handles.Add(5, 200);
		handles.Add(5, 400);
		handles.Add(9, 50);

		IReadOnlyList<ulong> duplicates = handles.Sort();

		Assert.Equal(new ulong[] { 5, 9 }, duplicates);
		Assert.Equal(2, handles.Count);
		Assert.Equal(200L, handles.GetOffset(0));
		Assert.Equal(50L, handles.GetOffset(1));

		MemoryStream stream = new MemoryStream();
		new DwgHandleWriter(ACadVersion.AC1032, stream, handles).Write();
		IDwgStreamReader sreader = DwgStreamReaderBase.GetStreamHandler(ACadVersion.AC1032, stream, resetPositon: true);
		var outmap = new DwgHandleReader(ACadVersion.AC1032, sreader).Read();
		Assert.Equal(2, outmap.Count);
		Assert.Equal(200L, outmap[5]);
		Assert.Equal(50L, outmap[9]);
	}

	[Fact]
	public void HandlesSortedTest()
	{
		DwgHandleMap handles = new DwgHandleMap();
		for (ulong handle = 1000; handle > 0; handle--)
		{
			handles.Add(handle, (long)handle * 3);
		}

		handles.Sort();

		for (int i = 0; i < handles.Count; i++)
		{
			Assert.Equal((ulong)(i + 1), handles.GetHandle(i));
			Assert.Equal((i + 1) * 3L, handles.GetOffset(i));
		}
	}

	private Dictionary<ulong, long> generateMap()
	{
		Dictionary<ulong, long> map = new Dictionary<ulong, long>();

		//Copy from the object writer test
		map.Add(9, 0);
		map.Add(14, 270);
		map.Add(2, 551);
		map.Add(18, 821);
		map.Add(5, 1099);
		map.Add(15, 1369);
		map.Add(16, 1657);
		map.Add(17, 1945);
		map.Add(4, 2239);
		map.Add(19, 2509);
		map.Add(7, 2819);
		map.Add(6, 3088);
		map.Add(1, 3357);
		map.Add(24, 3626);
		map.Add(22, 3926);
		map.Add(23, 4227);
		map.Add(27, 4499);
		map.Add(25, 4799);
		map.Add(26, 5100);

		return map;
	}
}
