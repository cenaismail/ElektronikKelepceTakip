using System.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Forms.Pages
{
    // Tüm ekle / düzenle / sil sayfalarının ortak atası: hem generic hem soyut.
    // Tablo (DevExpress GridControl), arama, gruplama, butonlar ve hata yönetimi burada;
    // her sayfa sadece kendi sütunlarını ve düzenleme penceresini yazar.
    public abstract class CrudPageBase<T> : PageBase where T : class, IEntity
    {
        // Bir sütunun tanımı: başlık, nesneden değeri okuyan fonksiyon, genişlik, veri türü ve görünüm biçimi.
        // Değer türü doğru verilirse (sayı, tarih) sıralama da doğru çalışır.
        protected record GridColumnDef(string Caption, Func<T, object?> Value, int Width = 150,
            Type? Type = null, string? Format = null);

        private const string ItemField = "__Item";   // Satırın arkasındaki nesnenin tutulduğu gizli sütun

        private readonly GridControl _grid = new();
        private readonly GridView _view = new();
        private readonly LabelControl _lblSummary = new();
        private readonly Action? _onDataChanged;
        private readonly DataTable _table = new();
        private List<GridColumnDef> _columns = new();
        private List<T> _items = new();

        protected IRepository<T> Repository { get; }
        protected GridView View => _view;

        protected CrudPageBase(IRepository<T> repository, Action? onDataChanged)
        {
            Repository = repository;
            _onDataChanged = onDataChanged;

            // --- Araç çubuğu ---
            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(24, 12, 24, 6),
                BackColor = AppColors.PageBack,
                WrapContents = false
            };

            var btnAdd = DxTheme.Button(NewButtonText, IconFactory.Add, primary: true);
            btnAdd.Click += (s, e) => AddNew();

            var btnEdit = DxTheme.Button("Düzenle", IconFactory.Edit);
            btnEdit.Click += (s, e) => EditSelected();

            var btnDelete = DxTheme.Button("Sil", IconFactory.Delete, danger: true);
            btnDelete.Click += (s, e) => DeleteSelected();

            var btnExcel = DxTheme.Button("Excel'e aktar", IconFactory.Download);
            btnExcel.Click += (s, e) => DxTheme.ExportToExcel(_grid, ExportFileName);

            toolbar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete, btnExcel });

            // --- Tablo ---
            var gridHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 6, 24, 0), BackColor = AppColors.PageBack };
            DxTheme.SetupGrid(_grid, _view);
            _grid.DataSource = _table;
            gridHolder.Controls.Add(_grid);

            // Çift tıklayınca düzenle (grup başlığına değil, sadece satıra)
            _view.DoubleClick += (s, e) =>
            {
                var hit = _view.CalcHitInfo(_grid.PointToClient(Control.MousePosition));
                if (hit.InRow && !_view.IsGroupRow(hit.RowHandle))
                    EditSelected();
            };
            _view.RowCellStyle += (s, e) =>
            {
                if (_view.GetRow(e.RowHandle) is DataRowView row && row[ItemField] is T item)
                {
                    var color = CellColor(item, e.Column.AbsoluteIndex);
                    if (color.HasValue)
                        e.Appearance.ForeColor = color.Value;
                }
            };
            // Arama ya da filtre değişince alt bilgi satırı güncellensin
            // Görünen satır sayısı değişince (yükleme, arama, filtre) alt bilgi satırı güncellensin
            _view.RowCountChanged += (s, e) => UpdateSummary();

            // --- Alt bilgi ---
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(26, 10, 24, 0), BackColor = AppColors.PageBack };
            _lblSummary.Dock = DockStyle.Fill;
            _lblSummary.Appearance.ForeColor = AppColors.MutedText;
            _lblSummary.Appearance.Font = new Font("Segoe UI", 9.5f);
            footer.Controls.Add(_lblSummary);

            Controls.Add(toolbar);
            Controls.Add(footer);
            Controls.Add(gridHolder);
            gridHolder.BringToFront();
        }

        // =====================================================================
        // Her sayfanın kendisinin yazması gerekenler (soyut)
        // =====================================================================
        protected abstract IEnumerable<GridColumnDef> DefineColumns();
        protected abstract string Describe(T item);

        // Düzenleme penceresini aç: yeni kayıtta existing null gelir. İptal edilirse null döner.
        protected abstract T? ShowEditor(T? existing);

        // =====================================================================
        // İsteğe bağlı olarak ezilebilenler (sanal)
        // =====================================================================
        protected virtual string NewButtonText => "Yeni";
        protected virtual string ExportFileName => Title.ToLowerInvariant().Replace(' ', '_');
        protected virtual void AfterSave(T entity) { }
        protected virtual string SaveConflictMessage => "Kayıt kaydedilemedi. Aynı bilgilerle başka bir kayıt olabilir.";
        protected virtual string DeleteConflictMessage => "Bu kayda bağlı başka kayıtlar olduğu için silinemiyor.";

        // Belirli bir hücrenin yazı rengi (örneğin "Süresi doldu" kırmızı). null: varsayılan renk.
        protected virtual Color? CellColor(T item, int columnIndex) => null;

        // Sütunlar oluşturulduktan sonra ek ayar (örneğin pil sütununu çubuk olarak göstermek)
        protected virtual void CustomizeColumns(GridView view) { }

        // Alt bilgi satırı: görünen kayıtlara göre özet
        protected virtual string Summary(IReadOnlyList<T> visibleItems) => $"{visibleItems.Count} kayıt";

        // =====================================================================
        // Ortak davranış
        // =====================================================================
        public override void OnPageShown()
        {
            // Sütunlar ilk açılışta tanımlanır (yapıcı metotta soyut metot çağırmak güvenli değildir)
            if (_columns.Count == 0)
                BuildColumns();

            LoadData();
        }

        private void BuildColumns()
        {
            _columns = DefineColumns().ToList();

            for (int i = 0; i < _columns.Count; i++)
                _table.Columns.Add($"c{i}", _columns[i].Type ?? typeof(string));
            _table.Columns.Add(ItemField, typeof(object));

            _view.Columns.Clear();
            for (int i = 0; i < _columns.Count; i++)
            {
                var def = _columns[i];
                var column = new GridColumn
                {
                    Caption = def.Caption,
                    FieldName = $"c{i}",
                    Visible = true,
                    VisibleIndex = i,
                    Width = def.Width
                };
                if (def.Format != null)
                {
                    column.DisplayFormat.FormatType = def.Type == typeof(DateTime)
                        ? DevExpress.Utils.FormatType.DateTime
                        : DevExpress.Utils.FormatType.Numeric;
                    column.DisplayFormat.FormatString = def.Format;
                }
                _view.Columns.Add(column);
            }

            // Gizli nesne sütunu: aramaya ve dışa aktarmaya girmez
            _view.Columns.Add(new GridColumn { FieldName = ItemField, Visible = false, OptionsColumn = { ShowInCustomizationForm = false } });
            _view.OptionsView.ColumnAutoWidth = true;

            CustomizeColumns(_view);
        }

        protected GridColumn ColumnAt(int index) => _view.Columns[$"c{index}"];

        private void LoadData()
        {
            try
            {
                int? selectedId = SelectedItem?.Id;
                _items = Repository.GetAll();

                _grid.BeginUpdate();
                _table.Rows.Clear();
                foreach (var item in _items)
                {
                    var values = _columns.Select(c => c.Value(item) ?? DBNull.Value).ToList();
                    values.Add(item);
                    _table.Rows.Add(values.ToArray());
                }
                _grid.EndUpdate();

                // Yenilemeden önce seçili olan kayıt tekrar seçilsin
                if (selectedId != null)
                {
                    for (int handle = 0; handle < _view.DataRowCount; handle++)
                        if (ItemAt(handle)?.Id == selectedId)
                        {
                            _view.FocusedRowHandle = handle;
                            break;
                        }
                }

                UpdateSummary();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Kayıtlar yüklenemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private T? ItemAt(int rowHandle) =>
            _view.GetRow(rowHandle) is DataRowView row ? row[ItemField] as T : null;

        private T? SelectedItem =>
            _view.IsGroupRow(_view.FocusedRowHandle) ? null : ItemAt(_view.FocusedRowHandle);

        private void UpdateSummary()
        {
            // Arama ve filtre sonrası görünen satırlar
            var visible = new List<T>();
            for (int i = 0; i < _view.DataRowCount; i++)
                if (ItemAt(i) is T item)
                    visible.Add(item);

            _lblSummary.Text = Summary(visible);
        }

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
                XtraMessageBox.Show("Önce listeden bir kayıt seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                XtraMessageBox.Show("Önce listeden bir kayıt seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var answer = XtraMessageBox.Show($"\"{Describe(item)}\" silinsin mi?\n\nBu işlem geri alınamaz.",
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
                XtraMessageBox.Show(conflictMessage, "İşlem yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"İşlem sırasında bir hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            LoadData();
            _onDataChanged?.Invoke();
        }
    }
}
