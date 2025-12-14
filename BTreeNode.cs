using System;
using System.Collections.Generic;

namespace BTreeWPFApp
{
    public class BTreeNode
    {
        public const int T = 25;

        public List<Record> Keys { get; set; }
        public List<BTreeNode> Children { get; set; }
        public bool IsLeaf { get; set; }

        public BTreeNode(bool isLeaf)
        {
            IsLeaf = isLeaf;
            Keys = new List<Record>();
            Children = new List<BTreeNode>();
        }

        public int BinarySearch(int key, out int index)
        {
            int left = 0;
            int right = Keys.Count - 1;

            while (left <= right)
            {
                int mid = left + (right - left) / 2;

                if (Keys[mid].Key == key)
                {
                    index = mid;
                    return mid;
                }

                if (Keys[mid].Key < key)
                {
                    left = mid + 1;
                }
                else
                {
                    right = mid - 1;
                }
            }

            index = left;
            return -1;
        }
    }
}