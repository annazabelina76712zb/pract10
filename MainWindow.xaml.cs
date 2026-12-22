using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ComputerCatalog.Data;
using ComputerCatalog.Models;
using ComputerCatalog.Patterns.Builder;
using ComputerCatalog.Services;
using Microsoft.Win32;

namespace ComputerCatalog;

public partial class MainWindow : Window
{
    private enum StatusKind
    {
        Info,
        Success,
        Error,
    }

    private readonly PcConfigDirector _director;
    private readonly CatalogService _service;

    // Справочники для выпадающих списков. При загрузке каталога из файла
    // в них при необходимости добавляются комплектующие, отсутствующие в справочнике.
    private readonly ObservableCollection<HardwareComponent> _processorOptions = new(HardwareOptions.Processors);
    private readonly ObservableCollection<HardwareComponent> _ramOptions = new(HardwareOptions.Rams);
    private readonly ObservableCollection<HardwareComponent> _storageOptions = new(HardwareOptions.Storages);
    private readonly ObservableCollection<HardwareComponent> _graphicsOptions = new(HardwareOptions.GraphicsCards);

    private PcConfiguration? _editing;
    private bool _formReady;

    public MainWindow()
    {
        InitializeComponent();

        // Окно не должно выходить за пределы рабочей области экрана.
        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(Width, workArea.Width);
        Height = Math.Min(Height, workArea.Height);

        _director = new PcConfigDirector(new PcConfigurationBuilder());
        _service = new CatalogService(_director);
        _service.Configurations.CollectionChanged += Configurations_CollectionChanged;
        ConfigsListView.ItemsSource = _service.Configurations;
    }

    // ─────────────────────────── Загрузка окна ───────────────────────────

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _formReady = false;

        ProcessorCombo.ItemsSource = _processorOptions;
        RamCombo.ItemsSource = _ramOptions;
        StorageCombo.ItemsSource = _storageOptions;
        GraphicsCombo.ItemsSource = _graphicsOptions;

        _formReady = true;

        ResetFormFields();
        _service.SeedDemoData();
        UpdateCatalogState();
        UpdateCommandState();
        SetStatus("Готово.", StatusKind.Info);
    }

    // ─────────────────────────── Форма ───────────────────────────

    private void Component_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_formReady)
        {
            return;
        }

        UpdatePricePreview();
    }

    private void UpdatePricePreview()
    {
        decimal total = 0;

        foreach (var combo in new[] { ProcessorCombo, RamCombo, StorageCombo, GraphicsCombo })
        {
            if (combo.SelectedItem is HardwareComponent component)
            {
                total += component.Price;
            }
        }

        PriceText.Text = $"{total:N0} ₽";
    }

    private void SetDefaultSelections()
    {
        ProcessorCombo.SelectedIndex = Math.Min(1, ProcessorCombo.Items.Count - 1);
        RamCombo.SelectedIndex = Math.Min(1, RamCombo.Items.Count - 1);
        StorageCombo.SelectedIndex = Math.Min(1, StorageCombo.Items.Count - 1);
        GraphicsCombo.SelectedIndex = 0;
    }

    private void ResetFormFields()
    {
        _formReady = false;
        NameTextBox.Text = string.Empty;
        SetDefaultSelections();
        _formReady = true;
        UpdatePricePreview();
    }

    private void LoadForm(PcConfiguration configuration)
    {
        NameTextBox.Text = configuration.Name;
        SelectComponent(ProcessorCombo, _processorOptions, configuration.Processor);
        SelectComponent(RamCombo, _ramOptions, configuration.Ram);
        SelectComponent(StorageCombo, _storageOptions, configuration.Storage);
        SelectComponent(GraphicsCombo, _graphicsOptions, configuration.GraphicsCard);
        UpdatePricePreview();
    }

    private static void SelectComponent(
        ComboBox combo,
        ObservableCollection<HardwareComponent> options,
        HardwareComponent component)
    {
        var match = options.FirstOrDefault(option =>
            string.Equals(option.Name, component.Name, StringComparison.OrdinalIgnoreCase) &&
            option.Price == component.Price);

        if (match is null)
        {
            // Комплектующее загружено из файла и отсутствует в стандартном справочнике.
            match = component.Clone();
            options.Add(match);
        }

        combo.SelectedItem = match;
    }

    private bool TryReadForm(
        out string name,
        out HardwareComponent processor,
        out HardwareComponent ram,
        out HardwareComponent storage,
        out HardwareComponent graphicsCard)
    {
        name = string.Empty;
        processor = null!;
        ram = null!;
        storage = null!;
        graphicsCard = null!;

        try
        {
            name = PcConfiguration.NormalizeName(NameTextBox.Text);
        }
        catch (ArgumentException ex)
        {
            ShowInputError(ex.Message, NameTextBox);
            return false;
        }

        if (ProcessorCombo.SelectedItem is not HardwareComponent selectedProcessor)
        {
            ShowInputError("Не выбран процессор.", ProcessorCombo);
            return false;
        }

        if (RamCombo.SelectedItem is not HardwareComponent selectedRam)
        {
            ShowInputError("Не выбрана оперативная память.", RamCombo);
            return false;
        }

        if (StorageCombo.SelectedItem is not HardwareComponent selectedStorage)
        {
            ShowInputError("Не выбран накопитель.", StorageCombo);
            return false;
        }

        if (GraphicsCombo.SelectedItem is not HardwareComponent selectedGraphicsCard)
        {
            ShowInputError("Не выбрана видеокарта.", GraphicsCombo);
            return false;
        }

        processor = selectedProcessor;
        ram = selectedRam;
        storage = selectedStorage;
        graphicsCard = selectedGraphicsCard;
        return true;
    }

    private void ShowInputError(string message, Control focusControl)
    {
        SetStatus("Ошибка ввода: " + message, StatusKind.Error);
        focusControl.Focus();

        if (focusControl is TextBox textBox)
        {
            textBox.SelectAll();
        }
    }

    // ─────────────────────────── Каталог ───────────────────────────

    private void Configurations_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateCatalogState();
        UpdateCommandState();
    }

    private void ConfigsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateCommandState();
    }

    private void UpdateCatalogState()
    {
        var count = _service.Configurations.Count;
        CountText.Text = $"Конфигураций: {count}";
        EmptyHint.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateCommandState()
    {
        var hasSelection = ConfigsListView.SelectedItem is PcConfiguration;
        var isEditing = _editing is not null;

        BtnAdd.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
        BtnSaveEdit.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
        BtnClear.Content = isEditing ? "Отменить редактирование" : "Очистить форму";

        BtnDuplicate.IsEnabled = hasSelection && !isEditing;
        BtnEdit.IsEnabled = hasSelection && !isEditing;
        BtnDelete.IsEnabled = hasSelection && !isEditing;

        ModeText.Text = isEditing
            ? $"Редактирование: {_editing!.Name}"
            : "Новая конфигурация";
        ModeText.FontWeight = isEditing ? FontWeights.Bold : FontWeights.Normal;
    }

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadForm(out var name, out var processor, out var ram, out var storage, out var graphicsCard))
        {
            return;
        }

        try
        {
            // Builder: Director пошагово собирает новую конфигурацию.
            var configuration = _service.Add(name, processor, ram, storage, graphicsCard);

            ConfigsListView.SelectedItem = configuration;
            ConfigsListView.ScrollIntoView(configuration);
            ResetFormFields();
            UpdateCommandState();

            SetStatus($"Конфигурация «{configuration.Name}» добавлена в каталог.", StatusKind.Success);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            SetStatus("Ошибка: " + ex.Message, StatusKind.Error);
        }
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        if (ConfigsListView.SelectedItem is not PcConfiguration selected)
        {
            SetStatus("Ошибка: выберите конфигурацию для редактирования.", StatusKind.Error);
            return;
        }

        BeginEditing(selected);
        SetStatus($"Редактирование «{selected.Name}».", StatusKind.Info);
    }

    private void BeginEditing(PcConfiguration configuration)
    {
        _editing = configuration;
        LoadForm(configuration);
        UpdateCommandState();
        NameTextBox.Focus();
        NameTextBox.SelectAll();
    }

    private void BtnSaveEdit_Click(object sender, RoutedEventArgs e)
    {
        if (_editing is null)
        {
            return;
        }

        if (!TryReadForm(out var name, out var processor, out var ram, out var storage, out var graphicsCard))
        {
            return;
        }

        try
        {
            var target = _editing;

            // Builder: новые характеристики собираются в новый объект и применяются к редактируемой конфигурации.
            _service.Update(target, name, processor, ram, storage, graphicsCard);

            _editing = null;
            ConfigsListView.Items.Refresh();
            ConfigsListView.SelectedItem = target;
            ConfigsListView.ScrollIntoView(target);
            ResetFormFields();
            UpdateCommandState();

            SetStatus($"Изменения сохранены: «{target.Name}».", StatusKind.Success);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            SetStatus("Ошибка: " + ex.Message, StatusKind.Error);
        }
    }

    private void BtnDuplicate_Click(object sender, RoutedEventArgs e)
    {
        if (ConfigsListView.SelectedItem is not PcConfiguration source)
        {
            SetStatus("Ошибка: выберите конфигурацию для дублирования.", StatusKind.Error);
            return;
        }

        try
        {
            // Prototype: source.Clone() создаёт независимую копию.
            var copy = _service.Duplicate(source);

            ConfigsListView.SelectedItem = copy;
            ConfigsListView.ScrollIntoView(copy);

            // Сразу открываем копию для редактирования.
            BeginEditing(copy);

            SetStatus($"Создана копия «{copy.Name}».", StatusKind.Success);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            SetStatus("Ошибка: " + ex.Message, StatusKind.Error);
        }
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (ConfigsListView.SelectedItem is not PcConfiguration selected)
        {
            SetStatus("Ошибка: выберите конфигурацию для удаления.", StatusKind.Error);
            return;
        }

        var answer = MessageBox.Show(
            this,
            $"Удалить конфигурацию «{selected.Name}» из каталога?",
            "Удаление конфигурации",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);

        if (answer != MessageBoxResult.Yes)
        {
            SetStatus("Удаление отменено.", StatusKind.Info);
            return;
        }

        if (_service.Remove(selected))
        {
            UpdateCommandState();
            SetStatus($"Конфигурация «{selected.Name}» удалена из каталога.", StatusKind.Info);
        }
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        if (_editing is not null)
        {
            _editing = null;
            ResetFormFields();
            UpdateCommandState();
            SetStatus("Редактирование отменено.", StatusKind.Info);
            return;
        }

        ResetFormFields();
        SetStatus("Форма очищена.", StatusKind.Info);
    }

    // ─────────────────────────── Файловые операции ───────────────────────────

    private void BtnSaveCatalog_Click(object sender, RoutedEventArgs e)
    {
        if (_editing is not null)
        {
            SetStatus("Ошибка: сначала сохраните изменения или отмените редактирование.", StatusKind.Error);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Сохранить каталог конфигураций",
            Filter = "JSON-файл каталога (*.json)|*.json",
            DefaultExt = ".json",
            AddExtension = true,
            FileName = "computer-catalog.json",
            OverwritePrompt = true,
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            _service.SaveToFile(dialog.FileName);
            SetStatus($"Каталог сохранён: {dialog.FileName}", StatusKind.Success);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            MessageBox.Show(
                this,
                "Не удалось сохранить каталог.\n\n" + ex.Message,
                "Ошибка сохранения",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            SetStatus("Ошибка сохранения: " + ex.Message, StatusKind.Error);
        }
    }

    private void BtnLoadCatalog_Click(object sender, RoutedEventArgs e)
    {
        if (_editing is not null)
        {
            SetStatus("Ошибка: сначала сохраните изменения или отмените редактирование.", StatusKind.Error);
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Загрузить каталог конфигураций",
            Filter = "JSON-файл каталога (*.json)|*.json|Все файлы (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        if (_service.Configurations.Count > 0)
        {
            var answer = MessageBox.Show(
                this,
                "Текущий каталог будет заменён содержимым выбранного файла. Продолжить?",
                "Загрузка каталога",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No);

            if (answer != MessageBoxResult.Yes)
            {
                SetStatus("Загрузка отменена.", StatusKind.Info);
                return;
            }
        }

        try
        {
            _service.LoadFromFile(dialog.FileName);

            _editing = null;
            ResetFormFields();
            ConfigsListView.SelectedItem = null;
            UpdateCommandState();

            SetStatus($"Каталог загружен: {dialog.FileName}. Конфигураций: {_service.Configurations.Count}.", StatusKind.Success);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException or ArgumentException)
        {
            MessageBox.Show(
                this,
                "Не удалось загрузить каталог.\n\n" + ex.Message,
                "Ошибка загрузки",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            SetStatus("Ошибка загрузки: " + ex.Message, StatusKind.Error);
        }
    }

    // ─────────────────────────── Статусная строка ───────────────────────────

    private void SetStatus(string message, StatusKind kind)
    {
        StatusText.Text = message;
        StatusText.Foreground = kind == StatusKind.Error ? Brushes.Firebrick : Brushes.Black;
    }
}
