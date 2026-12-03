using Clustering.Model;
using Clustering.WPF.ViewModel.Navigation;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;

namespace Clustering.WPF.ViewModel
{
    internal class ProgressViewModel : ViewModelBase
    {
        private readonly MainModel _mainModel;
        private readonly INavigationService _resultsNavigationService;

        private int _currentStep = 1;
        public string StepText => $"Current step: {_currentStep}";
        public bool IsFinished { get; private set; }

        public ICommand FinishCommand { get; }
        public ICommand NavigateToResultsCommand { get; }

        public ProgressViewModel(MainModel model, INavigationService resultsNavigationService)
        {
            _mainModel = model;
            _mainModel.StepFinished += OnStepFinished;

            if (_mainModel.NewResultsAvailable)
            {
                OnClusteringFinished(_mainModel, EventArgs.Empty);
            }
            else
            {
                _mainModel.ClusteringFinished += OnClusteringFinished;
            }

            FinishCommand = new RelayCommand(() => _mainModel.StopClustering());

            _resultsNavigationService = resultsNavigationService;
            NavigateToResultsCommand = new RelayCommand(() => _resultsNavigationService.Navigate());
        }

        private void OnStepFinished(object? sender, int finishedStep)
        {
            _currentStep = finishedStep;
            OnPropertyChanged(nameof(StepText));
        }
        private void OnClusteringFinished(object? sender, EventArgs e)
        {
            IsFinished = true;
            OnPropertyChanged(nameof(IsFinished));
        }

        public override void Dispose()
        {
            _mainModel.StepFinished -= OnStepFinished;
            _mainModel.ClusteringFinished -= OnClusteringFinished;
        }
    }
}
