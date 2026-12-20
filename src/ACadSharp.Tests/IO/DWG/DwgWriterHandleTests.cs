using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using CSMath;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.IO.DWG;

public class DwgWriterHandleTests
{
	public static readonly TheoryData<ACadVersion> Versions = new TheoryData<ACadVersion>
	{
		ACadVersion.AC1015,
		ACadVersion.AC1018,
		ACadVersion.AC1032,
	};

	[Theory]
	[MemberData(nameof(Versions))]
	public void HandleWrittenTwiceIsReportedTest(ACadVersion version)
	{
		CadDocument doc = documentWithAHandleTwice(version, 0);

		List<NotificationEventArgs> notifications = new List<NotificationEventArgs>();
		MemoryStream stream = new MemoryStream();
		DwgWriter writer = new DwgWriter(stream, doc);
		writer.Configuration.CloseStream = false;
		writer.OnNotification += (sender, e) => notifications.Add(e);

		writer.Write();

		ulong handle = doc.Layers["first"].Handle;
		Assert.Contains(notifications, n => n.NotificationType == NotificationType.Warning
			&& n.Message.Contains(handle.ToString("X")));
		Assert.True(stream.Length > 0);
	}

	[Theory]
	[MemberData(nameof(Versions))]
	public void WriteThatThrowsLeavesNoPartOfTheFileTest(ACadVersion version)
	{
		//Enough lines for an objects section of several pages
		CadDocument doc = documentWithAHandleTwice(version, 4000);

		byte[] prefix = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
		MemoryStream stream = new MemoryStream();
		stream.Write(prefix, 0, prefix.Length);

		DwgWriter writer = new DwgWriter(stream, doc);
		writer.Configuration.CloseStream = false;
		writer.OnNotification += (sender, e) =>
		{
			if (e.NotificationType == NotificationType.Warning)
			{
				throw new InvalidOperationException(e.Message);
			}
		};

		Assert.Throws<InvalidOperationException>(() => writer.Write());

		Assert.Equal(prefix, stream.ToArray());
		Assert.Equal(prefix.Length, stream.Position);
	}

	[Fact]
	public void StreamOfAFailedWriteTakesTheNextWriteTest()
	{
		MemoryStream stream = new MemoryStream();
		DwgWriter failing = new DwgWriter(stream, documentWithAHandleTwice(ACadVersion.AC1032, 10));
		failing.Configuration.CloseStream = false;
		failing.OnNotification += (sender, e) => throw new InvalidOperationException(e.Message);
		Assert.Throws<InvalidOperationException>(() => failing.Write());
		Assert.Equal(0, stream.Length);

		CadDocument doc = new CadDocument(ACadVersion.AC1032);
		doc.Entities.Add(new Line(new XYZ(0, 0, 0), new XYZ(5, 5, 0)));
		DwgWriter writer = new DwgWriter(stream, doc);
		writer.Configuration.CloseStream = false;
		writer.Write();

		CadDocument read = DwgReader.Read(new MemoryStream(stream.ToArray()));
		Assert.Single(read.Entities.OfType<Line>());
	}

	private static CadDocument documentWithAHandleTwice(ACadVersion version, int lines)
	{
		CadDocument doc = new CadDocument(version);
		for (int i = 0; i < lines; i++)
		{
			doc.Entities.Add(new Line(new XYZ(i, 0, 0), new XYZ(i, 10, 0)));
		}

		Layer first = new Layer("first");
		Layer second = new Layer("second");
		doc.Layers.Add(first);
		doc.Layers.Add(second);
		second.Handle = first.Handle;
		return doc;
	}
}
