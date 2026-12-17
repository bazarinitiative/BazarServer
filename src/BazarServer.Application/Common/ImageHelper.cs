namespace BazarServer.Application.Common
{
	/// <summary>
	/// Lightweight image size reader (PNG / JPEG / GIF / WebP / BMP).
	/// Only reads image headers, never decodes pixel data.
	/// </summary>
	public static class ImageHelper
	{
		/// <summary>
		/// return (width, height) of image, or null if the data is not a supported image.
		/// </summary>
		public static (int width, int height)? TryGetSize(byte[] data)
		{
			if (data == null || data.Length < 10)
			{
				return null;
			}

			var size = GetPngSize(data) ?? GetGifSize(data) ?? GetJpegSize(data) ?? GetWebpSize(data) ?? GetBmpSize(data);
			if (size == null)
			{
				return null;
			}
			if (size.Value.width <= 0 || size.Value.height <= 0)
			{
				return null;
			}
			return size;
		}

		static (int width, int height)? GetPngSize(byte[] data)
		{
			// 8 bytes signature + 4 bytes chunk length + 4 bytes "IHDR" + 4 bytes width + 4 bytes height
			if (data.Length < 24)
			{
				return null;
			}
			if (data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4E || data[3] != 0x47
				|| data[4] != 0x0D || data[5] != 0x0A || data[6] != 0x1A || data[7] != 0x0A)
			{
				return null;
			}
			if (data[12] != 'I' || data[13] != 'H' || data[14] != 'D' || data[15] != 'R')
			{
				return null;
			}
			return (ReadInt32BE(data, 16), ReadInt32BE(data, 20));
		}

		static (int width, int height)? GetGifSize(byte[] data)
		{
			if (data.Length < 10)
			{
				return null;
			}
			if (data[0] != 'G' || data[1] != 'I' || data[2] != 'F' || data[3] != '8' || (data[4] != '7' && data[4] != '9') || data[5] != 'a')
			{
				return null;
			}
			return (ReadUInt16LE(data, 6), ReadUInt16LE(data, 8));
		}

		static (int width, int height)? GetBmpSize(byte[] data)
		{
			// 14 bytes file header + width at 18 + height at 22 (negative height means top-down bitmap)
			if (data.Length < 26)
			{
				return null;
			}
			if (data[0] != 'B' || data[1] != 'M')
			{
				return null;
			}
			var w = ReadInt32LE(data, 18);
			var h = Math.Abs(ReadInt32LE(data, 22));
			return (w, h);
		}

		static (int width, int height)? GetJpegSize(byte[] data)
		{
			if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8)
			{
				return null;
			}
			int pos = 2;
			while (pos + 1 < data.Length)
			{
				if (data[pos] != 0xFF)
				{
					pos++;
					continue;
				}
				// skip fill 0xFF bytes
				while (pos < data.Length && data[pos] == 0xFF)
				{
					pos++;
				}
				if (pos >= data.Length)
				{
					return null;
				}
				byte marker = data[pos];
				pos++;
				// standalone markers without payload
				if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD9))
				{
					continue;
				}
				// start of scan: no more headers
				if (marker == 0xDA)
				{
					return null;
				}
				if (pos + 1 >= data.Length)
				{
					return null;
				}
				int segLen = (data[pos] << 8) | data[pos + 1];
				if (segLen < 2)
				{
					return null;
				}
				bool isSof = (marker >= 0xC0 && marker <= 0xC3) || (marker >= 0xC5 && marker <= 0xC7)
					|| (marker >= 0xC9 && marker <= 0xCB) || (marker >= 0xCD && marker <= 0xCF);
				if (isSof)
				{
					// segment: length(2) + precision(1) + height(2) + width(2)
					if (pos + 7 > data.Length)
					{
						return null;
					}
					int height = (data[pos + 3] << 8) | data[pos + 4];
					int width = (data[pos + 5] << 8) | data[pos + 6];
					return (width, height);
				}
				pos += segLen;
			}
			return null;
		}

		static (int width, int height)? GetWebpSize(byte[] data)
		{
			if (data.Length < 30)
			{
				return null;
			}
			if (data[0] != 'R' || data[1] != 'I' || data[2] != 'F' || data[3] != 'F')
			{
				return null;
			}
			if (data[8] != 'W' || data[9] != 'E' || data[10] != 'B' || data[11] != 'P')
			{
				return null;
			}
			// VP8X (extended)
			if (data[12] == 'V' && data[13] == 'P' && data[14] == '8' && data[15] == 'X')
			{
				int w = 1 + (data[24] | (data[25] << 8) | (data[26] << 16));
				int h = 1 + (data[27] | (data[28] << 8) | (data[29] << 16));
				return (w, h);
			}
			// VP8L (lossless)
			if (data[12] == 'V' && data[13] == 'P' && data[14] == '8' && data[15] == 'L')
			{
				if (data[20] != 0x2F)
				{
					return null;
				}
				uint bits = (uint)(data[21] | (data[22] << 8) | (data[23] << 16) | (data[24] << 24));
				int w = (int)(bits & 0x3FFF) + 1;
				int h = (int)((bits >> 14) & 0x3FFF) + 1;
				return (w, h);
			}
			// VP8 (lossy): frame tag(3) + start code 0x9D 0x01 0x2A + width(2) + height(2)
			if (data[12] == 'V' && data[13] == 'P' && data[14] == '8' && data[15] == ' ')
			{
				if (data[23] != 0x9D || data[24] != 0x01 || data[25] != 0x2A)
				{
					return null;
				}
				int w = (data[26] | (data[27] << 8)) & 0x3FFF;
				int h = (data[28] | (data[29] << 8)) & 0x3FFF;
				return (w, h);
			}
			return null;
		}

		static int ReadInt32BE(byte[] data, int offset)
		{
			return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
		}

		static int ReadInt32LE(byte[] data, int offset)
		{
			return data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24);
		}

		static int ReadUInt16LE(byte[] data, int offset)
		{
			return data[offset] | (data[offset + 1] << 8);
		}
	}
}
