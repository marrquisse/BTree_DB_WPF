using System;

namespace BTreeWPFApp
{
    public class Record : IComparable<Record>
    {
        public int Key { get; set; }
        public string Data { get; set; }

        public int CompareTo(Record other)
        {
            if (other == null) return 1;
            return Key.CompareTo(other.Key);
        }

        public override string ToString()
        {
            return $"[{Key}] {Data}";
        }
    }
}