using System.Text;

namespace Hl7.Core
{
    /// <summary>Converts between char columns (Core) and byte columns (Scintilla) on one line.</summary>
    public static class ByteOffsets
    {
        public static int ToByteColumn(string line, int charColumn, Encoding enc)
        {
            if (charColumn <= 0) return 0;
            if (charColumn > line.Length) charColumn = line.Length;
            return enc.GetByteCount(line.Substring(0, charColumn));
        }

        /// <summary>The largest char column whose byte column is at most byteColumn.</summary>
        public static int ToCharColumn(string line, int byteColumn, Encoding enc)
        {
            int bytes = 0;
            for (int i = 0; i < line.Length; i++)
            {
                int width = char.IsHighSurrogate(line[i]) && i + 1 < line.Length
                    ? enc.GetByteCount(line.Substring(i, 2))
                    : enc.GetByteCount(line.Substring(i, 1));
                if (bytes + width > byteColumn)
                    return i;
                bytes += width;
                if (width > 0 && char.IsHighSurrogate(line[i]) && i + 1 < line.Length)
                    i++;
            }
            return line.Length;
        }
    }
}
