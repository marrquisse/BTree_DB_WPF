using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BTreeWPFApp
{
    public class BTree
    {
        public BTreeNode Root { get; private set; }
        public long ComparisonCount { get; private set; }

        public BTree()
        {
            Root = new BTreeNode(true);
        }

        public Record? Search(int key)
        {
            ComparisonCount = 0;
            return SearchInternal(Root, key);
        }

        private Record? SearchInternal(BTreeNode node, int key)
        {
            int index;
            int found = node.BinarySearch(key, out index);

            if (node.Keys.Count > 0)
                ComparisonCount += (long)Math.Log(node.Keys.Count, 2) + 1;
            else
                ComparisonCount++;

            if (found != -1)
            {
                return node.Keys[found];
            }

            if (node.IsLeaf)
            {
                return null;
            }

            return SearchInternal(node.Children[index], key);
        }

        public void Insert(Record record)
        {
            BTreeNode r = Root;
            if (r.Keys.Count == 2 * BTreeNode.T - 1)
            {
                BTreeNode s = new BTreeNode(false);
                Root = s;
                s.Children.Add(r);
                SplitChild(s, 0, r);
                InsertNonFull(s, record);
            }
            else
            {
                InsertNonFull(r, record);
            }
        }

        private void InsertNonFull(BTreeNode node, Record record)
        {
            int i = node.Keys.Count - 1;

            if (node.IsLeaf)
            {
                while (i >= 0 && record.Key < node.Keys[i].Key)
                {
                    i--;
                }
                node.Keys.Insert(i + 1, record);
            }
            else
            {
                while (i >= 0 && record.Key < node.Keys[i].Key)
                {
                    i--;
                }
                i++;

                if (node.Children[i].Keys.Count == 2 * BTreeNode.T - 1)
                {
                    SplitChild(node, i, node.Children[i]);
                    if (record.Key > node.Keys[i].Key)
                    {
                        i++;
                    }
                }
                InsertNonFull(node.Children[i], record);
            }
        }

        private void SplitChild(BTreeNode parent, int childIndex, BTreeNode fullChild)
        {
            BTreeNode newChild = new BTreeNode(fullChild.IsLeaf);

            for (int j = 0; j < BTreeNode.T - 1; j++)
            {
                newChild.Keys.Add(fullChild.Keys[j + BTreeNode.T]);
            }

            if (!fullChild.IsLeaf)
            {
                for (int j = 0; j < BTreeNode.T; j++)
                {
                    newChild.Children.Add(fullChild.Children[j + BTreeNode.T]);
                }
            }

            Record median = fullChild.Keys[BTreeNode.T - 1];

            fullChild.Keys.RemoveRange(BTreeNode.T - 1, BTreeNode.T);

            if (!fullChild.IsLeaf)
            {
                fullChild.Children.RemoveRange(BTreeNode.T, BTreeNode.T);
            }

            parent.Children.Insert(childIndex + 1, newChild);

            parent.Keys.Insert(childIndex, median);
        }

        public void Delete(int key)
        {
            Record? r = Search(key);
            if (r == null) return;

            DeleteInternal(Root, key);

            if (Root.Keys.Count == 0 && !Root.IsLeaf)
            {
                if (Root.Children.Count > 0)
                    Root = Root.Children[0];
                else
                    Root = new BTreeNode(true);
            }
        }

        private void DeleteInternal(BTreeNode node, int key)
        {
            int idx;
            int foundIdx = node.BinarySearch(key, out idx);

            if (foundIdx != -1)
            {
                if (node.IsLeaf)
                {
                    node.Keys.RemoveAt(foundIdx);
                }
                else
                {
                    BTreeNode leftChild = node.Children[foundIdx];
                    BTreeNode rightChild = node.Children[foundIdx + 1];

                    if (leftChild.Keys.Count >= BTreeNode.T)
                    {
                        Record pred = GetPredecessor(leftChild);
                        node.Keys[foundIdx] = pred;
                        DeleteInternal(leftChild, pred.Key);
                    }
                    else if (rightChild.Keys.Count >= BTreeNode.T)
                    {
                        Record succ = GetSuccessor(rightChild);
                        node.Keys[foundIdx] = succ;
                        DeleteInternal(rightChild, succ.Key);
                    }
                    else
                    {
                        Merge(node, foundIdx);
                        DeleteInternal(leftChild, key);
                    }
                }
            }
            else
            {
                if (node.IsLeaf) return;

                bool isLastChild = (idx == node.Keys.Count);
                if (idx >= node.Children.Count) idx = node.Children.Count - 1;

                BTreeNode child = node.Children[idx];

                if (child.Keys.Count < BTreeNode.T)
                {
                    Fill(node, idx);
                    if (isLastChild && idx > node.Keys.Count)
                        idx--;
                }

                if (idx < node.Children.Count)
                    DeleteInternal(node.Children[idx], key);
            }
        }

        private Record GetPredecessor(BTreeNode node)
        {
            while (!node.IsLeaf)
                node = node.Children[node.Children.Count - 1];
            return node.Keys[node.Keys.Count - 1];
        }

        private Record GetSuccessor(BTreeNode node)
        {
            while (!node.IsLeaf)
                node = node.Children[0];
            return node.Keys[0];
        }

        private void Fill(BTreeNode node, int idx)
        {
            if (idx != 0 && node.Children[idx - 1].Keys.Count >= BTreeNode.T)
            {
                BorrowFromPrev(node, idx);
            }
            else if (idx != node.Keys.Count && node.Children[idx + 1].Keys.Count >= BTreeNode.T)
            {
                BorrowFromNext(node, idx);
            }
            else
            {
                if (idx != node.Keys.Count)
                    Merge(node, idx);
                else
                    Merge(node, idx - 1);
            }
        }

        private void BorrowFromPrev(BTreeNode node, int idx)
        {
            BTreeNode child = node.Children[idx];
            BTreeNode sibling = node.Children[idx - 1];

            child.Keys.Insert(0, node.Keys[idx - 1]);

            node.Keys[idx - 1] = sibling.Keys[sibling.Keys.Count - 1];
            sibling.Keys.RemoveAt(sibling.Keys.Count - 1);

            if (!child.IsLeaf)
            {
                child.Children.Insert(0, sibling.Children[sibling.Children.Count - 1]);
                sibling.Children.RemoveAt(sibling.Children.Count - 1);
            }
        }

        private void BorrowFromNext(BTreeNode node, int idx)
        {
            BTreeNode child = node.Children[idx];
            BTreeNode sibling = node.Children[idx + 1];

            child.Keys.Add(node.Keys[idx]);
            node.Keys[idx] = sibling.Keys[0];
            sibling.Keys.RemoveAt(0);

            if (!child.IsLeaf)
            {
                child.Children.Add(sibling.Children[0]);
                sibling.Children.RemoveAt(0);
            }
        }

        private void Merge(BTreeNode node, int idx)
        {
            BTreeNode child = node.Children[idx];
            BTreeNode sibling = node.Children[idx + 1];

            child.Keys.Add(node.Keys[idx]);
            child.Keys.AddRange(sibling.Keys);
            if (!child.IsLeaf)
                child.Children.AddRange(sibling.Children);

            node.Keys.RemoveAt(idx);
            node.Children.RemoveAt(idx + 1);
        }

        public void Edit(int key, string newData)
        {
            Record? r = Search(key);
            if (r != null)
            {
                r.Data = newData;
            }
            else
            {
                throw new Exception("Запис не знайдено.");
            }
        }

        public List<Record> GetAllRecords()
        {
            List<Record> list = new List<Record>();
            Traverse(Root, list);
            return list;
        }

        private void Traverse(BTreeNode node, List<Record> list)
        {
            if (node == null) return;
            int i;
            for (i = 0; i < node.Keys.Count; i++)
            {
                if (!node.IsLeaf) Traverse(node.Children[i], list);
                list.Add(node.Keys[i]);
            }
            if (!node.IsLeaf && i < node.Children.Count) Traverse(node.Children[i], list);
        }

        public void SaveToFile(string path)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(GetAllRecords(), options);
            File.WriteAllText(path, json);
        }

        public void LoadFromFile(string path)
        {
            if (!File.Exists(path)) return;
            string json = File.ReadAllText(path);
            try
            {
                var records = JsonSerializer.Deserialize<List<Record>>(json);
                Root = new BTreeNode(true);
                if (records != null)
                {
                    foreach (var r in records)
                    {
                        Insert(r);
                    }
                }
            }
            catch { }
        }
    }
}