
using Clustering.Model;
using Clustering.WPF.ViewModel.Navigation;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace Clustering.WPF.ViewModel
{
    public class SetupImageViewModel : ViewModelBase
    {
        private MainModel _mainModel;
        private ImageHandler _imageHandler => _mainModel.ImageHandler;
        private INavigationService _progressNavigationService;

        private bool _isImageLoaded;
        public bool IsRunnable => _mainModel.IsRunnable && _isImageLoaded;

        public BitmapSource? Image
        {
            get => _imageHandler.ImageSource;
        }

        public ICommand LoadImageCommand { get; }
        public ICommand RunCommand { get; }

        public SetupImageViewModel(MainModel model, INavigationService progressNavigationService)
        {
            _mainModel = model;
            _progressNavigationService = progressNavigationService;

            _imageHandler.InitialImageLoaded += OnInitialImageLoaded;

            LoadImageCommand = new RelayCommand(OpenImageDialog);
            RunCommand = new RelayCommand(RunClustering);

            _isImageLoaded = _mainModel.ImageHandler.ImageSource is not null;
        }

        private void OpenImageDialog()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select a PNG image",
                Filter = "PNG Files (*.png)|*.png",
                Multiselect = false
            };

            if (dialog.ShowDialog() == true)
            {
                _mainModel.LoadImage(dialog.FileName);
                _isImageLoaded = true;
                OnPropertyChanged(nameof(IsRunnable));
                _mainModel.ClearResults();
            }
        }

        private void OnInitialImageLoaded(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(Image));
        }

        private void RunClustering()
        {
            _ = _mainModel.RunClustering();
            _progressNavigationService.Navigate();
        }

        public override void Dispose()
        {
            _imageHandler.InitialImageLoaded -= OnInitialImageLoaded;
        }
    }
}
