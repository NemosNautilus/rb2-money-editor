using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace RB2MoneyEditor2025
{
    internal sealed class Character
    {
        internal int NameOffset, NameSize, MoneyOffset, OriginalMoney;
        internal string OriginalName, Name, Amount;
        internal readonly List<int> RosterNames = new List<int>();
        internal static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        internal bool Valid
        {
            get
            {
                int value;
                if (!int.TryParse(Amount, NumberStyles.None, CultureInfo.InvariantCulture, out value)) return false;
                if (Name == OriginalName) return true;
                if (string.IsNullOrWhiteSpace(Name) || Name.Any(char.IsControl)) return false;
                try { return Utf8.GetByteCount(Name) == NameSize; }
                catch (EncoderFallbackException) { return false; }
            }
        }
        internal bool Changed => Name != OriginalName || Amount != OriginalMoney.ToString();
        internal void Reset()
        {
            Name = OriginalName;
            Amount = OriginalMoney.ToString();
        }

        private static int Length(byte[] data, int offset, int limit)
        {
            if (offset < 0 || offset > data.Length - 4) return -1;
            int size = BitConverter.ToInt32(data, offset);
            return size >= 0 && size <= limit && size <= data.Length - offset - 4 ? size : -1;
        }

        // Each gap precedes a length-prefixed string. The last 18 groups
        // have three strings apiece, with a shorter first gap in group zero.
        private static IEnumerable<int> Gaps()
        {
            foreach (int n in new[] {31,14,4,14,22,22,22,22,22,22}) yield return n;
            for (int i = 0; i < 18; i++)
            {
                yield return i == 0 ? 14 : 30;
                yield return 4;
                yield return 14;
            }
        }

        private static Character TryRead(byte[] data, int start)
        {
            int size = Length(data, start + 4, 256);
            if (size <= 0) return null;
            int pos = start + 8 + size;
            if (pos > data.Length - 31 || BitConverter.ToInt32(data, pos) != 1) return null;
            string name;
            try { name = Utf8.GetString(data, start + 8, size); }
            catch (DecoderFallbackException) { return null; }
            if (name.Any(char.IsControl)) return null;
            foreach (int gap in Gaps())
            {
                pos += gap;
                int len = Length(data, pos, 4096);
                if (len < 0) return null;
                pos += 4 + len;
            }
            pos += 16;
            // The home city follows the balance and a second integer.
            if (Length(data, pos + 8, 256) < 0) return null;
            var c = new Character { NameOffset = start + 8, NameSize = size, OriginalName = name,
                MoneyOffset = pos, OriginalMoney = BitConverter.ToInt32(data, pos) };
            c.Reset();
            return c;
        }

        internal static List<Character> Parse(byte[] data, out string band)
        {
            if (data.Length < 16) throw new InvalidDataException("Truncated save.");
            int count = BitConverter.ToInt32(data, 4);
            if (count < 1 || count > data.Length / 1000)
                throw new InvalidDataException("No characters or unsupported save format.");
            int marker = BitConverter.ToInt32(data, 8);
            var result = new List<Character>();
            for (int i = 8; i <= data.Length - 8; i++)
            {
                if (BitConverter.ToInt32(data, i) != marker) continue;
                var c = TryRead(data, i);
                if (c == null) continue;
                if (result.Count == 0 && i != 8) break;
                result.Add(c);
                i = c.MoneyOffset + 3;
            }
            if (result.Count != count)
                throw new InvalidDataException("Expected " + count + " characters, verified " + result.Count + ". Editing disabled.");

            band = "";
            // Roster entries store the same 16-byte ID immediately before
            // the length and name. Never replace an unrelated matching string.
            string bytes = Encoding.GetEncoding(28591).GetString(data);
            foreach (var c in result)
            {
                string id = bytes.Substring(c.NameOffset + c.NameSize + 4, 16);
                if (id.All(x => x == 0)) continue;
                string entry = id + bytes.Substring(c.NameOffset - 4, 4 + c.NameSize);
                int at = result.Last().MoneyOffset;
                while ((at = bytes.IndexOf(entry, at, StringComparison.Ordinal)) >= 0)
                {
                    c.RosterNames.Add(at + 20);
                    // First member follows the band name, member count and two flags.
                    if (band.Length == 0 && BitConverter.ToInt32(data, at - 12) > 0 &&
                        BitConverter.ToInt32(data, at - 8) == 2 && BitConverter.ToInt32(data, at - 4) == 1)
                    {
                        for (int n = 1; n <= 256; n++)
                        {
                            if (Length(data, at - 16 - n, 256) != n) continue;
                            try
                            {
                                string title = Utf8.GetString(data, at - 12 - n, n);
                                if (!title.Any(char.IsControl)) { band = title; break; }
                            }
                            catch (DecoderFallbackException) { }
                        }
                    }
                    at += entry.Length;
                }
            }
            if (band.Length == 0)
            {
                int at = bytes.IndexOf("\u0001\0\0\0\u0031\0\0\0", StringComparison.Ordinal);
                if (at >= 0 && Length(data, at + 8, 256) > 0)
                    band = Encoding.UTF8.GetString(data, at + 12, BitConverter.ToInt32(data, at + 8));
            }
            return result;
        }

        internal void Apply(byte[] data)
        {
            if (!Valid) throw new InvalidDataException("Invalid edit for " + OriginalName);
            BitConverter.GetBytes(int.Parse(Amount, CultureInfo.InvariantCulture)).CopyTo(data, MoneyOffset);
            if (Name == OriginalName) return;
            byte[] replacement = Utf8.GetBytes(Name);
            replacement.CopyTo(data, NameOffset);
            foreach (int at in RosterNames) replacement.CopyTo(data, at);
        }
    }

}
