

using CommunityToolkit.Mvvm.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Clustering.WPF.ViewModel
{
    internal abstract class Spatial2DViewModelBase : ViewModelBase
    {
        protected double _offsetX = 0;
        protected double _offsetY = 0;

        protected double _dragStartX;
        protected double _dragStartY;

        protected int _baseDiameter = 30;

        protected double _zoomFactor = 1;

        public Matrix WorldToCanvas => new Matrix(_zoomFactor, 0, 0, _zoomFactor,
            -_offsetX * _zoomFactor, -_offsetY * _zoomFactor);

        public ICommand? CanvasClickedCommand { get; protected set; }
        public ICommand? MouseMoveCommand { get; protected set; }
        public ICommand? CanvasReleasedCommand { get; protected set; }
        public ICommand? ZoomCommand { get; protected set; }

        protected virtual void OnCanvasClickedDrag(MouseButtonEventArgs? m)
        {
            if (m is null || m.Source is not Canvas) return;

            MouseMoveCommand = new RelayCommand<MouseEventArgs>(OnMouseDrag);
            OnPropertyChanged(nameof(MouseMoveCommand));

            _dragStartX = m.GetPosition((IInputElement)m.Source).X;
            _dragStartY = m.GetPosition((IInputElement)m.Source).Y;
        }

        protected void OnMouseDrag(MouseEventArgs? m)
        {
            if (m is null || m.Source is not Canvas) return;

            var currentLocation = m.GetPosition((IInputElement)m.Source);

            double offsetIncrementX = currentLocation.X - _dragStartX;
            double offsetIncrementY = currentLocation.Y - _dragStartY;
            _offsetX -= offsetIncrementX;
            _offsetY -= offsetIncrementY;
            OnPropertyChanged(nameof(WorldToCanvas));
            ScalePoints();
            _dragStartX = currentLocation.X;
            _dragStartY = currentLocation.Y;
        }

        protected void OnDragReleased()
        {
            MouseMoveCommand = null;
            OnPropertyChanged(nameof(MouseMoveCommand));
        }

        protected void OnCanvasScrolling(MouseWheelEventArgs? m)
        {
            if (m?.OriginalSource is not Visual source) return;

            // The wheel event can originate on a shape inside the canvas.
            DependencyObject? element = source;
            while (element != null && element is not Canvas)
            {
                element = VisualTreeHelper.GetParent(element);
            }
            if (element is not Canvas canvas) return;

            double nextZoom = Math.Clamp(Math.Round(_zoomFactor + 0.1 * Math.Sign(m.Delta), 1), 0.1, 3.0);
            if (nextZoom == _zoomFactor) return;

            // Keep offset + canvasCenter / zoom constant in each dimension.
            double inverseZoomChange = 1 / _zoomFactor - 1 / nextZoom;
            _offsetX += canvas.ActualWidth / 2 * inverseZoomChange;
            _offsetY += canvas.ActualHeight / 2 * inverseZoomChange;
            _zoomFactor = nextZoom;
            OnPropertyChanged(nameof(WorldToCanvas));
            ScalePoints();
        }

        protected abstract void ScalePoints();
    }
}
