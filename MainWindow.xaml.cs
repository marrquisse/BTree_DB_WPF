using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace BTreeWPFApp
{
    public partial class MainWindow : Window
    {
        private BTree _bTree;
        private const string FILE_NAME = "database.json";

        public ObservableCollection<Record> RecordsView { get; set; }

        public MainWindow()
        {
            InitializeComponent();
            _bTree = new BTree();
            RecordsView = new ObservableCollection<Record>();
            dataGridRecords.ItemsSource = RecordsView;

            LoadDatabase();
            UpdateStatus("Програма готова до роботи.", false);
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput(out int key, out string data)) return;

            try
            {
                if (_bTree.Search(key) != null)
                {
                    ShowError($"Ключ {key} вже існує! Використовуйте інший ID.");
                    return;
                }

                _bTree.Insert(new Record { Key = key, Data = data });
                RefreshGrid();
                SaveDatabase();
                UpdateStatus($"Успішно додано запис: {key}", false);
                ClearFields();
            }
            catch (Exception ex)
            {
                ShowError($"Помилка додавання: {ex.Message}");
            }
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtKey.Text, out int key))
            {
                ShowError("Будь ласка, введіть коректний числовий Ключ для пошуку.");
                return;
            }

            var result = _bTree.Search(key);
            lblComparisonCount.Text = $"{_bTree.ComparisonCount}";

            if (result != null)
            {
                txtData.Text = result.Data;
                UpdateStatus($"Запис {key} знайдено!", false);

                var item = RecordsView.FirstOrDefault(r => r.Key == key);
                if (item != null)
                {
                    dataGridRecords.SelectedItem = item;
                    dataGridRecords.ScrollIntoView(item);
                }
            }
            else
            {
                UpdateStatus($"Запис з ключем {key} не знайдено.", true);
                txtData.Clear();
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput(out int key, out string data)) return;

            try
            {
                _bTree.Edit(key, data);
                RefreshGrid();
                SaveDatabase();
                UpdateStatus($"Запис {key} успішно оновлено.", false);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtKey.Text, out int key))
            {
                ShowError("Введіть Ключ запису, який треба видалити.");
                return;
            }

            if (_bTree.Search(key) == null)
            {
                ShowError($"Неможливо видалити: запис {key} не існує.");
                return;
            }

            if (MessageBox.Show($"Ви впевнені, що хочете видалити запис {key}?", "Підтвердження",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    _bTree.Delete(key);
                    RefreshGrid();
                    SaveDatabase();
                    UpdateStatus($"Запис {key} видалено.", false);
                    ClearFields();
                }
                catch (Exception ex)
                {
                    ShowError($"Помилка видалення: {ex.Message}");
                }
            }
        }

        private async void BtnGenerate_Click(object sender, RoutedEventArgs e)
        {
            btnGenerate.IsEnabled = false;
            UpdateStatus("Триває генерація 10,000 записів... Це може зайняти кілька секунд.", false);

            await Task.Run(() =>
            {
                Random rnd = new Random();
                int target = 10000;
                _bTree = new BTree();

                for (int i = 0; i < target; i++)
                {
                    int k;
                    do
                    {
                        k = rnd.Next(1, 1000000);
                    } while (_bTree.Search(k) != null);

                    _bTree.Insert(new Record { Key = k, Data = $"Random Data {Guid.NewGuid().ToString().Substring(0, 8)}" });
                }

                _bTree.SaveToFile(FILE_NAME);
            });

            RefreshGrid();
            UpdateStatus("Готово! Згенеровано 10,000 випадкових записів.", false);
            btnGenerate.IsEnabled = true;
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
            UpdateStatus("Поля очищено.", false);
        }

        private bool ValidateInput(out int key, out string data)
        {
            key = 0;
            data = string.Empty;

            if (!int.TryParse(txtKey.Text, out key))
            {
                ShowError("Ключ (ID) повинен бути цілим числом!");
                return false;
            }

            data = txtData.Text;
            if (string.IsNullOrWhiteSpace(data))
            {
                ShowError("Поле 'Дані' не може бути порожнім!");
                return false;
            }

            return true;
        }

        private void ClearFields()
        {
            txtKey.Clear();
            txtData.Clear();
            txtKey.Focus();
        }

        private void RefreshGrid()
        {
            RecordsView.Clear();
            var all = _bTree.GetAllRecords();

            foreach (var r in all.Take(100))
            {
                RecordsView.Add(r);
            }

            string suffix = all.Count > 100 ? " (показано перші 100)" : "";
        }

        private void SaveDatabase() => _bTree.SaveToFile(FILE_NAME);

        private void LoadDatabase()
        {
            _bTree.LoadFromFile(FILE_NAME);
            RefreshGrid();
        }

        private void UpdateStatus(string msg, bool isError)
        {
            lblStatus.Text = msg;
            lblStatus.Foreground = isError ? Brushes.Red : Brushes.White;
        }

        private void ShowError(string msg)
        {
            MessageBox.Show(msg, "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus("Помилка: " + msg, true);
        }
    }
}