using BazarServer.Application.Common;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BazarServer.Application.Tests
{
	[TestClass()]
	public class ImageHelperTests
	{
		[TestMethod()]
		public void PngRealBase64Test()
		{
			// real 1x1 png
			var data = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
			var size = ImageHelper.TryGetSize(data);
			size.Should().NotBeNull();
			size!.Value.width.Should().Be(1);
			size.Value.height.Should().Be(1);
		}

		[TestMethod()]
		public void PngHeaderTest()
		{
			var data = new byte[24];
			new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(data, 0);
			data[8] = 0; data[9] = 0; data[10] = 0; data[11] = 13;
			data[12] = (byte)'I'; data[13] = (byte)'H'; data[14] = (byte)'D'; data[15] = (byte)'R';
			data[16] = 0; data[17] = 0; data[18] = 0; data[19] = 100;
			data[20] = 0; data[21] = 0; data[22] = 0; data[23] = 80;
			var size = ImageHelper.TryGetSize(data);
			size.Should().NotBeNull();
			size!.Value.width.Should().Be(100);
			size.Value.height.Should().Be(80);
		}

		[TestMethod()]
		public void JpegSizeTest()
		{
			// SOI + SOF0 (height=2, width=3)
			var data = new byte[] { 0xFF, 0xD8, 0xFF, 0xC0, 0x00, 0x11, 0x08, 0x00, 0x02, 0x00, 0x03, 0x00, 0x00, 0x00, 0x00 };
			var size = ImageHelper.TryGetSize(data);
			size.Should().NotBeNull();
			size!.Value.width.Should().Be(3);
			size.Value.height.Should().Be(2);
		}

		[TestMethod()]
		public void GifSizeTest()
		{
			var data = new byte[] { (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a', 0x40, 0x01, 0x40, 0x01, 0, 0 };
			var size = ImageHelper.TryGetSize(data);
			size.Should().NotBeNull();
			size!.Value.width.Should().Be(320);
			size.Value.height.Should().Be(320);
		}

		[TestMethod()]
		public void WebpVp8xSizeTest()
		{
			var data = new byte[30];
			new byte[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' }.CopyTo(data, 0);
			new byte[] { (byte)'W', (byte)'E', (byte)'B', (byte)'P' }.CopyTo(data, 8);
			new byte[] { (byte)'V', (byte)'P', (byte)'8', (byte)'X' }.CopyTo(data, 12);
			// width-1 = 99, height-1 = 99 -> 100x100
			data[24] = 99; data[25] = 0; data[26] = 0;
			data[27] = 99; data[28] = 0; data[29] = 0;
			var size = ImageHelper.TryGetSize(data);
			size.Should().NotBeNull();
			size!.Value.width.Should().Be(100);
			size.Value.height.Should().Be(100);
		}

		[TestMethod()]
		public void BmpSizeTest()
		{
			var data = new byte[30];
			data[0] = (byte)'B';
			data[1] = (byte)'M';
			// width = 32, height = 32
			data[18] = 32;
			data[22] = 32;
			var size = ImageHelper.TryGetSize(data);
			size.Should().NotBeNull();
			size!.Value.width.Should().Be(32);
			size.Value.height.Should().Be(32);
		}

		[TestMethod()]
		public void UnsupportedDataTest()
		{
			ImageHelper.TryGetSize(Array.Empty<byte>()).Should().BeNull();
			ImageHelper.TryGetSize(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 }).Should().BeNull();
		}
	}
}
