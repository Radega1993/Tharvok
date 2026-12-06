using System;
using System.Text;

namespace Umbral.Application.Catalog
{
    public static class WavProbe
    {
        public static bool IsPcmMono48k16(byte[] data, out string error)
        {
            error = null;
            if (data == null || data.Length < 44)
            {
                error = "WAV is shorter than a header.";
                return false;
            }

            if (ReadFourCc(data, 0) != "RIFF" || ReadFourCc(data, 8) != "WAVE")
            {
                error = "Not a RIFF WAVE file.";
                return false;
            }

            int cursor = 12;
            bool foundFormat = false;
            int channels = 0;
            int rate = 0;
            int bits = 0;
            int format = 0;
            while (cursor + 8 <= data.Length)
            {
                string id = ReadFourCc(data, cursor);
                int size = BitConverter.ToInt32(data, cursor + 4);
                if (size < 0 || cursor + 8 + size > data.Length)
                {
                    error = "WAV chunk '" + id + "' is truncated.";
                    return false;
                }

                int body = cursor + 8;
                if (id == "fmt ")
                {
                    if (size < 16)
                    {
                        error = "WAV fmt chunk is too small.";
                        return false;
                    }

                    format = BitConverter.ToInt16(data, body);
                    channels = BitConverter.ToInt16(data, body + 2);
                    rate = BitConverter.ToInt32(data, body + 4);
                    bits = BitConverter.ToInt16(data, body + 14);
                    foundFormat = true;
                }

                cursor = body + size + (size & 1);
                if (id == "data" && foundFormat)
                    break;
            }

            if (!foundFormat)
            {
                error = "WAV fmt chunk is missing.";
                return false;
            }

            if (format != 1 || channels != 1 || rate != 48000 || bits != 16)
            {
                error = "Expected PCM mono 48000 Hz 16-bit, got format " + format +
                        " channels " + channels + " rate " + rate + " bits " + bits + ".";
                return false;
            }

            return true;
        }

        static string ReadFourCc(byte[] data, int offset)
        {
            return Encoding.ASCII.GetString(data, offset, 4);
        }
    }
}
