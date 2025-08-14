
using Microsoft.Win32;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;


namespace WpfAppMergePdf
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        VMMain vm;
        public MainWindow()
        {
            InitializeComponent();
            DataContext = vm = new();
        }
        // Щоб дозволити перетягування
        private void FilesList_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effects = DragDropEffects.Copy;
            else
                e.Effects = DragDropEffects.None;

            e.Handled = true;
        }

        // Коли файли скинули
        private void FilesList_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);

                foreach (var file in files)
                    if (System.IO.Path.GetExtension(file).ToLower() == ".pdf")
                        vm.Items.Add(file);
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }
    public class VMMain : INotifyPropertyChanged
    {
        public ObservableCollection<string> Items { get; private set; } = new();

        string _Item = string.Empty;
        public string Item { get => _Item; set { if (_Item != value) { _Item = value; OnPropertyChanged(); CommandManager.InvalidateRequerySuggested(); } } }
        string _Status = string.Empty;
        public string Status { get => _Status; set { if (_Status != value) { _Status = value; OnPropertyChanged(); } } }


        public event PropertyChangedEventHandler? PropertyChanged;

        public BCommand BCAdd { get; private set; }
        public BCommand BCMinus { get; private set; }
        public BCommand BCClear { get; private set; }
        public BCommand BCProceed { get; private set; }
        public VMMain()
        {
            BCAdd = new((o) => Add());
            BCMinus = new((o) => { Items.Remove(Item); CommandManager.InvalidateRequerySuggested(); }, (o) => !string.IsNullOrEmpty(Item) && Items.Contains(Item));
            BCClear = new((o) => { Items.Clear(); CommandManager.InvalidateRequerySuggested(); }, (o) => Items.Count > 0);
            BCProceed = new((o) => Proceed(), (o) => Items.Count > 1);
            CommandManager.InvalidateRequerySuggested();
        }
        void Proceed()
        {
            if (Items.Count < 2) return;
           
            var diag = new SaveFileDialog()
            {
                Filter = "PDF файли (*.pdf)|*.pdf",
                FileName = "united.pdf",
                DefaultExt = "pdf",
                Title = "Вкажіть вихідний файл PDF"
            };

            if (diag.ShowDialog() == true)
            {
                Status = "Початок обьєднання";
                Task.Run(() =>
                {
                    try
                    {
                        string dest = EnsureUniqueFileName(diag.FileName);

                        using (PdfDocument outputDocument = new PdfDocument())
                        {
                            foreach (var file in Items)
                            {
                                try
                                {
                                    Status = $"додаю {file}";
                                    int i = 1;
                                    if (File.Exists(file))
                                        using (PdfDocument inputDocument = PdfReader.Open(file, PdfDocumentOpenMode.Import))
                                        {
                                            foreach (PdfPage page in inputDocument.Pages)
                                            {
                                                outputDocument.AddPage(page);
                                                Status = $"Сторінка {i} {file}";
                                                i++;
                                            }
                                        }
                                }
                                catch
                                {
                                    Status = $"Помилка додавання {file}";
                                }
                            }
                            Status = $"Збереження {dest}";
                            outputDocument.Save(dest);
                        }
                        Status = $"Об'єднано в файл {dest}";
                        if (File.Exists(dest))
                        {
                            var psi = new ProcessStartInfo
                            {
                                FileName = dest,
                                UseShellExecute = true // важливо для відкриття через асоціацію файлів
                            };
                            Process.Start(psi);
                        }
                    }
                    catch (Exception ex)
                    {
                        Status = $"Сталося Помилка {ex.Message}";
                    }
                });
            }
        }

        string EnsureUniqueFileName(string filePath)
        {
            string directory = Path.GetDirectoryName(filePath)!;
            string filename = Path.GetFileNameWithoutExtension(filePath);
            string extension = Path.GetExtension(filePath);

            string newPath = filePath;
            int index = 1;

            while (File.Exists(newPath))
            {
                newPath = Path.Combine(directory, $"{filename} ({index}){extension}");
                index++;
            }

            return newPath;
        }


        void Add()
        {
            var diag = new OpenFileDialog()
            {
                Filter = "PDF файли (*.pdf)|*.pdf",
                Multiselect = true,
                Title = "Виберіть PDF файли"
            };
            if (diag.ShowDialog() == true)
                foreach (var file in diag.FileNames)
                {
                    Items.Add(file);
                    Status = $"додано {file}";
                }
            CommandManager.InvalidateRequerySuggested();
        }
        public void OnPropertyChanged([CallerMemberName] string propertyName = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public class BCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Func<object?, bool>? _canExecute;

        public BCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

        public void Execute(object? parameter) => _execute(parameter);

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
    }
}