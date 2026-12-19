using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.IO.DWG;
using ACadSharp.IO.DWG.DwgStreamWriters;
using CSMath;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace ACadSharp.Tests.IO.DWG;

public class DwgWriterSectionPagesTests
{
	public static readonly TheoryData<ACadVersion> Versions = new TheoryData<ACadVersion>
	{
		ACadVersion.AC1014,
		ACadVersion.AC1015,
		ACadVersion.AC1018,
		ACadVersion.AC1024,
		ACadVersion.AC1027,
		ACadVersion.AC1032,
	};

	public static readonly TheoryData<int, int> SectionSizes = new TheoryData<int, int>
	{
		//Bytes with data, zeros after them
		{ 0, 0 },
		{ 100, 0 },
		{ 0x7400, 0 },
		{ 0x7400, 500 },
		{ 0x7400 * 3, 0 },
		{ (0x7400 * 3) + 1, 0 },
		{ (0x7400 * 2) + 777, 40000 },
		{ 0, 0x7400 + 5 },
	};

	[Theory]
	[MemberData(nameof(Versions))]
	public void ObjectsOverManyPagesTest(ACadVersion version)
	{
		//The objects section of 4,000 lines takes several pages of 0x7400 bytes
		CadDocument doc = new CadDocument(version);
		Random random = new Random(11);
		Dictionary<ulong, (XYZ Start, XYZ End)> expected = new Dictionary<ulong, (XYZ Start, XYZ End)>();
		for (int i = 0; i < 4000; i++)
		{
			Line line = new Line
			{
				StartPoint = new XYZ(random.NextDouble() * 1000, random.NextDouble() * 1000, 0),
				EndPoint = new XYZ(random.NextDouble() * 1000, random.NextDouble() * 1000, i % 2),
			};
			doc.Entities.Add(line);
			expected.Add(line.Handle, (line.StartPoint, line.EndPoint));
		}

		MemoryStream written = new MemoryStream();
		DwgWriter writer = new DwgWriter(written, doc);
		writer.Configuration.CloseStream = false;
		writer.Write();

		MemoryStream stream = new MemoryStream(written.ToArray());
		CadDocument read;
		using (DwgReader reader = new DwgReader(stream))
		{
			read = reader.Read();
		}

		List<Line> lines = read.Entities.OfType<Line>().ToList();
		Assert.Equal(expected.Count, lines.Count);
		foreach (Line line in lines)
		{
			Assert.True(expected.TryGetValue(line.Handle, out var points));
			Assert.Equal(points.Start, line.StartPoint);
			Assert.Equal(points.End, line.EndPoint);
		}
	}

	[Theory]
	[MemberData(nameof(SectionSizes))]
	public void SectionWrittenWhileOpenEqualsSectionAddedTest(int data, int zeros)
	{
		Random random = new Random(data + zeros);
		byte[] content = new byte[data + zeros];
		for (int i = 0; i < data; i++)
		{
			//Runs of equal bytes and bytes without order, so pages compress to different sizes
			content[i] = (i / 300) % 2 == 0 ? (byte)(1 + (i / 300)) : (byte)random.Next(1, 256);
		}

		foreach (bool compressed in new[] { true, false })
		{
			MemoryStream added = new MemoryStream();
			DwgFileHeaderWriterAC18 addWriter = new DwgFileHeaderWriterAC18(added, Encoding.ASCII, new CadDocument());
			MemoryStream section = new MemoryStream();
			section.Write(content, 0, content.Length);
			addWriter.AddSection(DwgSectionDefinition.AcDbObjects, section, compressed);
			addWriter.AddSection(DwgSectionDefinition.Handles, section, compressed);

			MemoryStream opened = new MemoryStream();
			DwgFileHeaderWriterAC18 openWriter = new DwgFileHeaderWriterAC18(opened, Encoding.ASCII, new CadDocument());
			using (Stream target = openWriter.OpenSection(DwgSectionDefinition.AcDbObjects, compressed))
			{
				//One byte at a time, then in pieces that do not match the page size
				int position = 0;
				while (position < content.Length)
				{
					if (position % 3 == 0)
					{
						target.WriteByte(content[position]);
						position++;
					}
					else
					{
						int count = Math.Min(content.Length - position, 1 + ((position * 7) % 50000));
						target.Write(content, position, count);
						position += count;
					}

					Assert.Equal(position, target.Position);
				}
			}

			openWriter.AddSection(DwgSectionDefinition.Handles, section, compressed);

			Assert.Equal(added.ToArray(), opened.ToArray());

			var addedDescriptor = addWriter.FileHeader.GetDescriptor(DwgSectionDefinition.AcDbObjects);
			var openedDescriptor = openWriter.FileHeader.GetDescriptor(DwgSectionDefinition.AcDbObjects);
			Assert.Equal(addedDescriptor.CompressedSize, openedDescriptor.CompressedSize);
			Assert.Equal(addedDescriptor.DecompressedSize, openedDescriptor.DecompressedSize);
			Assert.Equal(addedDescriptor.CompressedCode, openedDescriptor.CompressedCode);
			Assert.Equal(addedDescriptor.PageCount, openedDescriptor.PageCount);
			Assert.Equal(addedDescriptor.LocalSections.Count, openedDescriptor.LocalSections.Count);
		}
	}

	[Fact]
	public void OlderFileHeadersTakeTheSectionFromMemoryTest()
	{
		MemoryStream stream = new MemoryStream();
		DwgFileHeaderWriterAC15 writer = new DwgFileHeaderWriterAC15(stream, Encoding.ASCII, new CadDocument(ACadVersion.AC1015));

		Assert.Null(writer.OpenSection(DwgSectionDefinition.AcDbObjects, true));
	}
}
