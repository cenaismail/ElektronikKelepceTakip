using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Forms.Pages
{
    // Tüm ekle / düzenle / sil sayfalarının ortak atası: hem generic hem soyut.
    // Tablo, arama, butonlar ve hata yönetimi burada; her sayfa sadece kendine özgü kısımları yazar.
    public abstract class CrudPageBase<T> : PageBase where T : class, IEntity
    {
        private readonly DataGridView _grid = new();
        private readonly TextBox _txtSearch = new();
        private readonly Label _lblCount = new();
        private readonly Action? _onDataChanged;
        private List<T> _items = new();

        protected IRepository<T> Repository { get; }

        protected CrudPageBase(IRepository<T> repository, Action? onDataChanged)
        {
            Repository = repository;
            _onDataChanged = onDataChanged;

            // --- Araç çubuğu ---
            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(24, 10, 24, 6),
                BackColor = AppColors.PageBack,
                WrapContents = false
            };

            var btnAdd = Theme.CreateButton("+  Yeni", 100, primary: true);
            btnAdd.Click += (s, e) => AddNew();

            var btnEdit = Theme.CreateButton("Düzenle", 100, primary: false);
            btnEdit.Click += (s, e) => EditSelected();

            var btnDelete = Theme.CreateButton("Sil", 80, primary: false);
            btnDelete.ForeColor = Color.FromArgb(240, 149, 149);
            btnDelete.Click += (s, e) => DeleteSelected();

            Theme.StyleInput(_txtSearch);
            _txtSearch.Width = 260;
            _txtSearch.PlaceholderText = "Ara";
            _txtSearch.Margin = new Padding(10, 2, 10, 0);
            _txtSearch.TextChanged += (s, e) => ShowItems();

            _lblCount.AutoSize = true;
            _lblCount.ForeColor = AppColors.MutedText;
            _lblCount.Font = new Font("Segoe UI", 9.5f);
            _lblCount.Margin = new Padding(6, 7, 0, 0);

            toolbar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete, _txtSearch, _lblCount });

            // --- Tablo ---
            var gridHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 6, 24, 24), BackColor = AppColors.PageBack };
            Theme.StyleGrid(_grid);
            _grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                    EditSelected();
            };
            gridHolder.Controls.Add(_grid);

            Controls.Add(toolbar);
            Controls.Add(gridHolder);
            gridHolder.BringToFront();
        }

        // =====================================================================
        // Her sayfanın kendisinin yazması gerekenler (soyut metotlar)
        // =====================================================================
        protected abstract void DefineColumns(DataGridView grid);
        protected abstract object[] ToRow(T item);
        protected abstract bool Matches(T item, string search);
        protected abstract string Describe(T item);

        // Düzenleme penceresini aç: yeni kayıtta existing null gelir. İptal edilirse null döner.
        protected abstract T? ShowEditor(T? existing);

        // İsteğe bağlı olarak ezilebilenler (sanal metotlar)
        protected virtual void AfterSave(T entity) { }
        protected virtual string SaveConflictMessage => "Kayıt kaydedilemedi. Aynı bilgilerle başka bir kayıt olabilir.";
        protected virtual string DeleteConflictMessage => "Bu kayda bağlı başka kayıtlar olduğu için silinemiyor.";

        // =====================================================================
        // Ortak davranış
        // =====================================================================
        public override void OnPageShown()
        {
            // Sütunlar ilk açılışta tanımlanır (yapıcı metotta soyut metot çağırmak güvenli değildir)
            if (_grid.Columns.Count == 0)
            {
                DefineColumns(_grid);
                _grid.Columns[_grid.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }

            LoadData();
        }

        protected static void AddColumn(DataGridView grid, string header, int width)
        {
            int index = grid.Columns.Add($"Column{grid.Columns.Count}", header);
            grid.Columns[index].Width = width;
            grid.Columns[index].SortMode = DataGridViewColumnSortMode.NotSortable;
        }

        protected static bool Has(string? value, string search) =>
            value != null && value.Contains(search, StringComparison.CurrentCultureIgnoreCase);

        private void LoadData()
        {
            try
            {
                _items = Repository.GetAll();
                ShowItems();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kayıtlar yüklenemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowItems()
        {
            string search = _txtSearch.Text.Trim();
            var shown = _items.Where(item => search.Length == 0 || Matches(item, search)).ToList();

            _grid.Rows.Clear();
            foreach (var item in shown)
            {
                int row = _grid.Rows.Add(ToRow(item));
                _grid.Rows[row].Tag = item;   // Satırın arkasındaki nesne
            }

            _lblCount.Text = $"{shown.Count} kayıt";
        }

        private T? SelectedItem => _grid.CurrentRow?.Tag as T;

        private void AddNew()
        {
            var entity = ShowEditor(null);
            if (entity == null)
                return;

            Run(() =>
            {
                Repository.Add(entity);
                AfterSave(entity);
            }, SaveConflictMessage);
        }

        private void EditSelected()
        {
            if (SelectedItem is not T item)
            {
                MessageBox.Show("Önce listeden bir kayıt seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var edited = ShowEditor(item);
            if (edited == null)
            {
                LoadData();   // İptal edildi: yarım kalan değişiklikler ekrandan silinsin
                return;
            }

            Run(() =>
            {
                Repository.Update(edited);
                AfterSave(edited);
            }, SaveConflictMessage);
        }

        private void DeleteSelected()
        {
            if (SelectedItem is not T item)
            {
                MessageBox.Show("Önce listeden bir kayıt seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var answer = MessageBox.Show($"\"{Describe(item)}\" silinsin mi?\n\nBu işlem geri alınamaz.",
                "Silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
                return;

            Run(() => Repository.Delete(item.Id), DeleteConflictMessage);
        }

        // Kaydet ya da sil; hata olursa anlaşılır bir mesaj göster; sonra listeyi ve haritayı yenile
        private void Run(Action action, string conflictMessage)
        {
            try
            {
                action();
            }
            catch (DbUpdateException)
            {
                // Veritabanı kuralı ihlali: benzersiz alan ya da bağlı kayıtlar
                MessageBox.Show(conflictMessage, "İşlem yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"İşlem sırasında bir hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            LoadData();
            _onDataChanged?.Invoke();
        }
    }
}
